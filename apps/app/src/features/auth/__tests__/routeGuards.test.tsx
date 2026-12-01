import { render, screen } from '@testing-library/react-native';
import { I18nextProvider } from 'react-i18next';
import AuthenticatedAppLayout from '../../../../app/(app)/_layout';
import AuthLayout from '../../../../app/(auth)/_layout';
import { i18n } from '../../../lib/i18n';
import { useSessionStore } from '../../../stores/useSessionStore';

const mockRedirects: string[] = [];
let mockSlotMountCount = 0;

jest.mock('expo-router', () => ({
  Redirect: ({ href }: { href: string }) => {
    mockRedirects.push(href);
    return null;
  },
  Slot: () => {
    mockSlotMountCount += 1;
    return null;
  },
}));

describe('Expo Router auth guards (zero flash)', () => {
  beforeEach(() => {
    mockRedirects.length = 0;
    mockSlotMountCount = 0;
    useSessionStore.getState().clearSession();
  });

  it('shows neutral AuthLoadingScreen and never mounts protected content while initializing', async () => {
    useSessionStore.getState().setPhase('initializing');

    await render(
      <I18nextProvider i18n={i18n}>
        <AuthenticatedAppLayout />
      </I18nextProvider>,
    );

    expect(screen.getByTestId('auth-loading-screen')).toBeTruthy();
    expect(mockSlotMountCount).toBe(0);
    expect(mockRedirects).toEqual([]);
  });

  it('redirects unauthenticated visitors from (app) to /sign-in without mounting slot', async () => {
    useSessionStore.getState().setPhase('unauthenticated');

    await render(
      <I18nextProvider i18n={i18n}>
        <AuthenticatedAppLayout />
      </I18nextProvider>,
    );

    expect(mockSlotMountCount).toBe(0);
    expect(mockRedirects).toEqual(['/sign-in']);
  });

  it('mounts protected slot only when authenticated', async () => {
    useSessionStore.getState().setSession({
      accessToken: 'jwt-in-memory',
      accessTokenExpiresAt: '2026-12-01T12:15:00Z',
      user: { id: 'u1', email: 'admin@nosu.app', displayName: 'Admin', roles: ['User'] },
    });

    await render(
      <I18nextProvider i18n={i18n}>
        <AuthenticatedAppLayout />
      </I18nextProvider>,
    );

    expect(mockSlotMountCount).toBe(1);
    expect(mockRedirects).toEqual([]);
  });

  it('redirects authenticated users from (auth) directly to / (white diagnostic screen)', async () => {
    useSessionStore.getState().setSession({
      accessToken: 'jwt-in-memory',
      accessTokenExpiresAt: '2026-12-01T12:15:00Z',
      user: { id: 'u1', email: 'admin@nosu.app', displayName: 'Admin', roles: ['User'] },
    });

    await render(
      <I18nextProvider i18n={i18n}>
        <AuthLayout />
      </I18nextProvider>,
    );

    expect(mockRedirects).toEqual(['/']);
  });
});
