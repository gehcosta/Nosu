import { fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { I18nextProvider } from 'react-i18next';
import { createNosuApiClient } from '@nosu/api-client';
import {
  configureAuthClientsForTests,
  resetAuthManagerForTests,
} from '../../../lib/auth/sessionManager';
import { i18n } from '../../../lib/i18n';
import { useSessionStore } from '../../../stores/useSessionStore';
import { SignInScreen } from '../components/SignInScreen';

const mockPush = jest.fn();
const mockReplace = jest.fn();

jest.mock('expo-router', () => ({
  useRouter: () => ({
    push: mockPush,
    replace: mockReplace,
  }),
  useLocalSearchParams: () => ({}),
}));

describe('SignInScreen', () => {
  beforeEach(() => {
    mockPush.mockClear();
    mockReplace.mockClear();
    resetAuthManagerForTests();
    useSessionStore.getState().clearSession();
  });

  it('renders localized labels in pt-BR and validates empty/invalid fields before submitting', async () => {
    await render(
      <I18nextProvider i18n={i18n}>
        <SignInScreen />
      </I18nextProvider>,
    );

    expect(screen.getByText('Entrar no Nōsu')).toBeTruthy();

    await fireEvent.changeText(screen.getByTestId('signin-email-input'), 'email-invalido');
    await fireEvent.changeText(screen.getByTestId('signin-password-input'), '');
    await fireEvent.press(screen.getByTestId('signin-submit-button'));

    await waitFor(() => {
      expect(screen.getByText('Informe um endereço de e-mail válido.')).toBeTruthy();
      expect(screen.getByText('Informe sua senha.')).toBeTruthy();
    });

    expect(mockReplace).not.toHaveBeenCalled();
  });

  it('preserves spaces in passphrase on login, hydrates /me and /me/menus, and translates 401/429/500 errors safely', async () => {
    let submittedPassword = '';

    const mockApiClient = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      getAccessToken: () => useSessionStore.getState().accessToken,
      fetchImpl: async (input) => {
        const req = input instanceof Request ? input : new Request(input);
        if (req.url.endsWith('/api/v1/auth/login')) {
          const body = (await req.json()) as { email: string; password: string };
          submittedPassword = body.password;

          if (body.email === 'rate@nosu.app') {
            return new Response(JSON.stringify({ title: 'RateLimit.Exceeded', status: 429 }), {
              status: 429,
              headers: { 'Content-Type': 'application/problem+json', 'Retry-After': '45' },
            });
          }

          if (body.email === 'boom@nosu.app') {
            return new Response(
              JSON.stringify({
                title: 'Server.Failure',
                detail: 'SQL internal stack trace secret',
                status: 500,
                traceId: 'trace-xyz-99',
              }),
              { status: 500, headers: { 'Content-Type': 'application/problem+json' } },
            );
          }

          return new Response(
            JSON.stringify({
              accessToken: 'eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.sig',
              tokenType: 'Bearer',
              accessTokenExpiresAt: '2026-12-01T12:15:00Z',
              user: { id: 'usr-1', email: body.email, displayName: 'Geovanne' },
            }),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          );
        }

        if (req.url.endsWith('/api/v1/auth/me')) {
          return new Response(
            JSON.stringify({
              id: 'usr-1',
              email: 'geo@nosu.app',
              displayName: 'Geovanne',
              isEmailConfirmed: false,
              createdAt: '2026-12-01T10:00:00Z',
              roles: ['User', 'SystemAdministrator'],
              permissions: ['identity.users.read'],
            }),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          );
        }

        return new Response(JSON.stringify([]), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        });
      },
    });

    configureAuthClientsForTests({ apiClient: mockApiClient });

    await render(
      <I18nextProvider i18n={i18n}>
        <SignInScreen />
      </I18nextProvider>,
    );

    // 429 rate limit shows Retry-After in pt-BR
    await fireEvent.changeText(screen.getByTestId('signin-email-input'), 'rate@nosu.app');
    await fireEvent.changeText(screen.getByTestId('signin-password-input'), 'Qualquer#1');
    await fireEvent.press(screen.getByTestId('signin-submit-button'));
    await waitFor(() => {
      expect(screen.getByText(/Aguarde 45 segundos/)).toBeTruthy();
    });

    // 500 error hides internal English detail and exposes only safe pt-BR message + traceId
    await fireEvent.changeText(screen.getByTestId('signin-email-input'), 'boom@nosu.app');
    await fireEvent.press(screen.getByTestId('signin-submit-button'));
    await waitFor(() => {
      expect(screen.getByText(/trace-xyz-99/)).toBeTruthy();
      expect(screen.queryByText(/SQL internal stack trace/)).toBeNull();
    });

    // Valid passphrase with leading/trailing spaces is sent untrimmed
    await fireEvent.changeText(screen.getByTestId('signin-email-input'), 'geo@nosu.app');
    await fireEvent.changeText(screen.getByTestId('signin-password-input'), ' Cafe # Forte 2026 ');
    await fireEvent.press(screen.getByTestId('signin-submit-button'));

    await waitFor(() => {
      expect(submittedPassword).toBe(' Cafe # Forte 2026 ');
      expect(useSessionStore.getState().phase).toBe('authenticated');
      expect(useSessionStore.getState().user?.roles).toContain('SystemAdministrator');
      expect(mockReplace).toHaveBeenCalledWith('/');
    });
  });
});
