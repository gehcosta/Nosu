import { fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { I18nextProvider } from 'react-i18next';
import { createNosuApiClient } from '@nosu/api-client';
import {
  configureAuthClientsForTests,
  resetAuthManagerForTests,
} from '../../../lib/auth/sessionManager';
import { i18n } from '../../../lib/i18n';
import { useSessionStore } from '../../../stores/useSessionStore';
import { ForgotPasswordScreen } from '../components/ForgotPasswordScreen';
import { ResetPasswordScreen } from '../components/ResetPasswordScreen';
import { SessionDiagnosticsScreen } from '../components/SessionDiagnosticsScreen';
import { SignUpScreen } from '../components/SignUpScreen';

const mockPush = jest.fn();
const mockReplace = jest.fn();
const mockSetParams = jest.fn();
let mockSearchParams: Record<string, string | undefined> = {};

jest.mock('expo-router', () => ({
  useRouter: () => ({
    push: mockPush,
    replace: mockReplace,
    setParams: mockSetParams,
  }),
  useLocalSearchParams: () => mockSearchParams,
}));

describe('Auth flows, security hygiene & SessionDiagnosticsScreen', () => {
  beforeEach(() => {
    mockPush.mockClear();
    mockReplace.mockClear();
    mockSetParams.mockClear();
    mockSearchParams = {};
    resetAuthManagerForTests();
    useSessionStore.getState().clearSession();
  });

  it('SignUpScreen enforces RN-AUTH-02, preserves spaces, translates 409/TooCommon and redirects without password', async () => {
    let capturedRegisterBody: { displayName: string; email: string; password: string } | null =
      null;

    const apiClient = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      fetchImpl: async (input) => {
        const req = input instanceof Request ? input : new Request(input);
        const body = (await req.json()) as { displayName: string; email: string; password: string };
        capturedRegisterBody = body;

        if (body.email === 'duplicado@nosu.app') {
          return new Response(
            JSON.stringify({ title: 'Identity.User.EmailAlreadyInUse', status: 409 }),
            { status: 409, headers: { 'Content-Type': 'application/problem+json' } },
          );
        }

        if (body.password === 'Password@123') {
          return new Response(
            JSON.stringify({
              title: 'Validation.Error',
              status: 400,
              errors: { 'Identity.Password.TooCommon': ['Common'] },
            }),
            { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
          );
        }

        return new Response(
          JSON.stringify({ id: 'usr-new', email: body.email, displayName: body.displayName }),
          { status: 201, headers: { 'Content-Type': 'application/json' } },
        );
      },
    });

    configureAuthClientsForTests({ apiClient });

    await render(
      <I18nextProvider i18n={i18n}>
        <SignUpScreen />
      </I18nextProvider>,
    );

    // 409 duplicate email -> pt-BR message
    await fireEvent.changeText(screen.getByTestId('signup-name-input'), 'Ana');
    await fireEvent.changeText(screen.getByTestId('signup-email-input'), 'duplicado@nosu.app');
    await fireEvent.changeText(screen.getByTestId('signup-password-input'), ' Casa # Forte 2026 ');
    await fireEvent.press(screen.getByTestId('signup-submit-button'));
    await waitFor(() => {
      expect(screen.getByText('Este e-mail já está em uso por outra conta.')).toBeTruthy();
    });

    // Common password rejected by server -> pt-BR message
    await fireEvent.changeText(screen.getByTestId('signup-email-input'), 'nova@nosu.app');
    await fireEvent.changeText(screen.getByTestId('signup-password-input'), 'Password@123');
    await fireEvent.press(screen.getByTestId('signup-submit-button'));
    await waitFor(() => {
      expect(
        screen.getByText('Esta senha é muito comum. Escolha uma combinação mais forte.'),
      ).toBeTruthy();
    });

    // Strong passphrase with spaces succeeds and redirects without password in params
    await fireEvent.changeText(screen.getByTestId('signup-password-input'), ' Minha Casa # 2026 ');
    await fireEvent.press(screen.getByTestId('signup-submit-button'));
    await waitFor(() => {
      expect(capturedRegisterBody?.password).toBe(' Minha Casa # 2026 ');
      expect(mockReplace).toHaveBeenCalledWith({
        pathname: '/sign-in',
        params: { email: 'nova@nosu.app', notice: 'registered' },
      });
    });
  });

  it('ForgotPasswordScreen and ResetPasswordScreen scrub token from URL and complete recovery', async () => {
    let submittedResetToken = '';
    const apiClient = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      fetchImpl: async (input) => {
        const req = input instanceof Request ? input : new Request(input);
        if (req.url.endsWith('/api/v1/auth/forgot-password')) {
          return new Response(null, { status: 202 });
        }
        if (req.url.endsWith('/api/v1/auth/reset-password')) {
          const body = (await req.json()) as { token: string; newPassword: string };
          submittedResetToken = body.token;
          return new Response(null, { status: 204 });
        }
        return new Response(null, { status: 404 });
      },
    });
    configureAuthClientsForTests({ apiClient });

    // 1. ForgotPassword shows uniform neutral notice (RN-AUTH-06)
    const forgotView = await render(
      <I18nextProvider i18n={i18n}>
        <ForgotPasswordScreen />
      </I18nextProvider>,
    );
    await fireEvent.changeText(screen.getByTestId('forgot-email-input'), 'anyone@nosu.app');
    await fireEvent.press(screen.getByTestId('forgot-submit-button'));
    await waitFor(() => {
      expect(screen.getByTestId('forgot-success-banner')).toBeTruthy();
    });
    await forgotView.unmount();

    // 2. ResetPassword reads token, scrubs URL params, and submits reset
    mockSearchParams = { token: 'opaque-reset-token-abc' };
    await render(
      <I18nextProvider i18n={i18n}>
        <ResetPasswordScreen />
      </I18nextProvider>,
    );

    await waitFor(() => {
      expect(mockSetParams).toHaveBeenCalledWith({ token: undefined });
    });

    await fireEvent.changeText(screen.getByTestId('reset-password-input'), ' Nova # Senha 2027 ');
    await fireEvent.changeText(
      screen.getByTestId('reset-confirm-password-input'),
      ' Nova # Senha 2027 ',
    );
    await fireEvent.press(screen.getByTestId('reset-submit-button'));

    await waitFor(() => {
      expect(submittedResetToken).toBe('opaque-reset-token-abc');
      expect(mockReplace).toHaveBeenCalledWith({
        pathname: '/sign-in',
        params: { notice: 'password-reset' },
      });
    });
  });

  it('SessionDiagnosticsScreen shows SystemAdministrator privileges, refreshes expiry, escapes XSS, and NEVER exposes raw JWT', async () => {
    const rawJwt = 'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjMifQ.SUPER_SECRET_SIG';
    const consoleSpy = jest.spyOn(console, 'log').mockImplementation(() => {});
    let promoted = false;

    const refreshClient = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      fetchImpl: async () =>
        new Response(
          JSON.stringify({
            accessToken: 'eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjMifQ.ROTATED_SECRET_SIG',
            tokenType: 'Bearer',
            accessTokenExpiresAt: '2026-12-01T13:30:00Z',
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } },
        ),
    });

    const apiClient = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      getAccessToken: () => useSessionStore.getState().accessToken,
      fetchImpl: async (input) => {
        const req = input instanceof Request ? input : new Request(input);
        if (req.url.endsWith('/api/v1/auth/me')) {
          return new Response(
            JSON.stringify({
              id: '01950000-0000-7000-8000-000000000001',
              email: 'admin@nosu.app',
              displayName: '<script>alert("xss")</script>',
              isEmailConfirmed: false,
              createdAt: '2026-12-01T10:00:00Z',
              roles: promoted ? ['User', 'SystemAdministrator'] : ['User'],
              permissions: promoted
                ? ['chores.access', 'identity.users.read', 'identity.roles.manage']
                : ['chores.access'],
            }),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          );
        }

        if (req.url.endsWith('/api/v1/auth/me/menus')) {
          const menus = promoted
            ? [
                {
                  code: 'admin',
                  labelKey: 'menu.admin',
                  route: null,
                  icon: 'shield',
                  placement: 'Settings',
                  children: [
                    {
                      code: 'admin.users',
                      labelKey: 'menu.admin.users',
                      route: '/admin/users',
                      icon: 'users',
                      placement: 'Settings',
                      children: [],
                    },
                  ],
                },
              ]
            : [];
          return new Response(JSON.stringify(menus), {
            status: 200,
            headers: { 'Content-Type': 'application/json' },
          });
        }

        return new Response(null, { status: 204 });
      },
    });

    configureAuthClientsForTests({ apiClient, refreshApiClient: refreshClient });

    useSessionStore.getState().setSession({
      accessToken: rawJwt,
      accessTokenExpiresAt: '2026-12-01T12:15:00Z',
      user: {
        id: '01950000-0000-7000-8000-000000000001',
        email: 'admin@nosu.app',
        displayName: '<script>alert("xss")</script>',
        isEmailConfirmed: false,
        createdAt: '2026-12-01T10:00:00Z',
        roles: ['User'],
        permissions: ['chores.access'],
      },
      menus: [],
    });

    const rendered = await render(
      <I18nextProvider i18n={i18n}>
        <SessionDiagnosticsScreen />
      </I18nextProvider>,
    );

    // Displays sanitized XSS string safely as plain text and NEVER exposes raw JWT anywhere
    expect(await screen.findByText('<script>alert("xss")</script>')).toBeTruthy();
    expect(JSON.stringify(rendered.toJSON())).not.toContain(rawJwt);
    expect(JSON.stringify(rendered.toJSON())).not.toContain('SUPER_SECRET_SIG');
    expect(consoleSpy).not.toHaveBeenCalled();

    // Manual refresh updates accessTokenExpiresAt and appends diagnostic event
    await fireEvent.press(screen.getByTestId('diagnostics-refresh-button'));
    await waitFor(() => {
      expect(screen.getByTestId('diagnostics-expires-utc-value').props.children).toBe(
        '2026-12-01T13:30:00Z',
      );
      expect(JSON.stringify(rendered.toJSON())).not.toContain('ROTATED_SECRET_SIG');
    });

    // Live privilege elevation (User -> SystemAdministrator) reflected on revalidate without re-login!
    promoted = true;
    await fireEvent.press(screen.getByTestId('diagnostics-revalidate-button'));
    await waitFor(() => {
      expect(screen.getByText('Administrador de nível máximo (SystemAdministrator)')).toBeTruthy();
      expect(screen.getByText('identity.roles.manage')).toBeTruthy();
      expect(screen.getByText(/Administração \(admin\)/)).toBeTruthy();
    });

    // Logout from diagnostic screen wipes memory and redirects to /sign-in
    await fireEvent.press(screen.getByTestId('diagnostics-logout-button'));
    await waitFor(() => {
      expect(useSessionStore.getState().phase).toBe('unauthenticated');
      expect(useSessionStore.getState().accessToken).toBeNull();
      expect(mockReplace).toHaveBeenCalledWith('/sign-in');
    });

    await rendered.unmount();
    consoleSpy.mockRestore();
  });
});
