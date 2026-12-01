import { createNosuApiClient } from '@nosu/api-client';
import { queryClient } from '../../queryClient';
import { useSessionStore } from '../../../stores/useSessionStore';
import {
  attachCrossTabSessionListener,
  completeLoginSession,
  configureAuthClientsForTests,
  logoutSession,
  refreshSessionSingleFlight,
  resetAuthManagerForTests,
} from '../sessionManager';
import { inspectClientStorageHygiene } from '../storageHygiene';

describe('sessionSecurity (single-flight, cross-tab locks, post-access isolation & storage hygiene)', () => {
  beforeEach(() => {
    resetAuthManagerForTests();
    useSessionStore.getState().clearSession();
    queryClient.clear();
  });

  afterEach(() => {
    resetAuthManagerForTests();
    jest.restoreAllMocks();
  });

  it('deduplicates 3 simultaneous 401 responses into a single /auth/refresh call using Web Locks', async () => {
    let refreshCount = 0;
    let lockNameRequested = '';
    const originalLocks = (navigator as unknown as { locks?: unknown }).locks;

    Object.defineProperty(navigator, 'locks', {
      configurable: true,
      value: {
        request: async <T>(name: string, callback: () => Promise<T>): Promise<T> => {
          lockNameRequested = name;
          return callback();
        },
      },
    });

    try {
      const refreshClient = createNosuApiClient({
        baseUrl: 'http://localhost:5189',
        fetchImpl: async () => {
          refreshCount += 1;
          await new Promise((resolve) => setTimeout(resolve, 25));
          return new Response(
            JSON.stringify({
              accessToken: 'rotated-memory-jwt',
              tokenType: 'Bearer',
              accessTokenExpiresAt: '2026-12-01T12:15:00Z',
            }),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          );
        },
      });

      const apiClient = createNosuApiClient({
        baseUrl: 'http://localhost:5189',
        getAccessToken: () => useSessionStore.getState().accessToken,
        onUnauthorizedRefresh: () => refreshSessionSingleFlight('interceptor'),
        fetchImpl: async (input) => {
          const req = input instanceof Request ? input : new Request(input);
          if (req.headers.get('Authorization') !== 'Bearer rotated-memory-jwt') {
            return new Response(
              JSON.stringify({ title: 'Identity.Auth.Unauthorized', status: 401 }),
              {
                status: 401,
                headers: { 'Content-Type': 'application/problem+json' },
              },
            );
          }

          return new Response(
            JSON.stringify({
              id: '01950000-0000-7000-8000-000000000001',
              email: 'admin@nosu.app',
              displayName: 'Admin',
              isEmailConfirmed: false,
              createdAt: '2026-12-01T10:00:00Z',
              roles: ['User', 'SystemAdministrator'],
              permissions: ['identity.users.read'],
            }),
            { status: 200, headers: { 'Content-Type': 'application/json' } },
          );
        },
      });

      configureAuthClientsForTests({ apiClient, refreshApiClient: refreshClient });
      useSessionStore.getState().setTokens({
        accessToken: 'stale-jwt',
        accessTokenExpiresAt: '2026-12-01T11:00:00Z',
      });

      const results = await Promise.all([
        apiClient.GET('/api/v1/auth/me'),
        apiClient.GET('/api/v1/auth/me'),
        apiClient.GET('/api/v1/auth/me'),
      ]);

      expect(refreshCount).toBe(1);
      expect(lockNameRequested).toBe('nosu:auth:refresh');
      for (const res of results) {
        expect(res.response.status).toBe(200);
        expect(res.data?.email).toBe('admin@nosu.app');
      }
    } finally {
      Object.defineProperty(navigator, 'locks', {
        configurable: true,
        value: originalLocks,
      });
    }
  });

  it('purges store, QueryClient cache and notifies sibling tabs without transmitting tokens even when offline', async () => {
    const postedMessages: unknown[] = [];
    const listeners: ((event: MessageEvent) => void)[] = [];
    const originalBroadcastChannel = globalThis.BroadcastChannel;

    class MockBroadcastChannel {
      onmessage: ((event: MessageEvent) => void) | null = null;
      constructor(_name: string) {
        listeners.push((evt) => this.onmessage?.(evt));
      }
      postMessage(data: unknown) {
        postedMessages.push(data);
        for (const fn of listeners) {
          fn({ data } as MessageEvent);
        }
      }
      close() {}
    }

    (globalThis as unknown as { BroadcastChannel: unknown }).BroadcastChannel =
      MockBroadcastChannel;

    try {
      const apiClient = createNosuApiClient({
        baseUrl: 'http://localhost:5189',
        getAccessToken: () => useSessionStore.getState().accessToken,
        fetchImpl: async (input) => {
          const req = input instanceof Request ? input : new Request(input);
          if (req.url.endsWith('/api/v1/auth/logout')) {
            throw new Error('Network offline');
          }
          if (req.url.endsWith('/api/v1/auth/me')) {
            return new Response(
              JSON.stringify({
                id: 'user-a',
                email: 'a@nosu.app',
                displayName: 'User A',
                isEmailConfirmed: false,
                createdAt: '2026-12-01T10:00:00Z',
                roles: ['User'],
                permissions: ['chores.access'],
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

      configureAuthClientsForTests({ apiClient });
      const unsubscribe = attachCrossTabSessionListener();

      await completeLoginSession({
        accessToken: 'secret-jwt-user-a',
        tokenType: 'Bearer',
        accessTokenExpiresAt: '2026-12-01T12:15:00Z',
        user: { id: 'user-a', email: 'a@nosu.app', displayName: 'User A' },
      });
      queryClient.setQueryData(['household', 'private'], { secret: 'user-a-data' });

      expect(useSessionStore.getState().phase).toBe('authenticated');
      expect(queryClient.getQueryCache().getAll().length).toBeGreaterThan(0);

      // Logout fails over network -> MUST still wipe memory + QueryClient + notify other tabs!
      await logoutSession();

      expect(useSessionStore.getState().phase).toBe('unauthenticated');
      expect(useSessionStore.getState().accessToken).toBeNull();
      expect(useSessionStore.getState().user).toBeNull();
      expect(useSessionStore.getState().sessionEvents).toHaveLength(0);
      expect(queryClient.getQueryCache().getAll()).toHaveLength(0);

      // Cross-tab message MUST NOT carry any token or email
      expect(postedMessages.length).toBeGreaterThan(0);
      const serialized = JSON.stringify(postedMessages);
      expect(serialized).not.toContain('secret-jwt-user-a');
      expect(serialized).not.toContain('a@nosu.app');
      expect(serialized).toContain('SESSION_CLEARED');

      unsubscribe();
    } finally {
      (globalThis as unknown as { BroadcastChannel: unknown }).BroadcastChannel =
        originalBroadcastChannel;
    }
  });

  it('inspectClientStorageHygiene reports clean when browser storages have no tokens', () => {
    const report = inspectClientStorageHygiene(true);
    expect(report.inMemoryTokenPresent).toBe(true);
    expect(report.localStorageClean).toBe(true);
    expect(report.sessionStorageClean).toBe(true);
    expect(report.documentCookieClean).toBe(true);
    expect(report.findings).toEqual([]);
  });
});
