import { createNosuApiClient, type LoginResponse, type NosuApiClient } from '@nosu/api-client';
import { queryClient } from '../queryClient';
import { useSessionStore } from '../../stores/useSessionStore';
import {
  broadcastSessionCleared,
  runWithRefreshLock,
  subscribeSessionCleared,
} from './sessionChannel';

export const apiBaseUrl = (process.env.EXPO_PUBLIC_API_URL ?? '').trim().replace(/\/+$/, '');

let inFlightRefreshPromise: Promise<string | null> | null = null;
let bootstrapPromise: Promise<boolean> | null = null;

/**
 * Cliente dedicado para POST /api/v1/auth/refresh sem interceptor de 401,
 * eliminando qualquer possibilidade de recursão infinita.
 */
let refreshClient: NosuApiClient = createNosuApiClient({
  baseUrl: apiBaseUrl,
  credentials: 'include',
});

let mainClient: NosuApiClient | null = null;

export function getApiClient(): NosuApiClient {
  if (!mainClient) {
    mainClient = createNosuApiClient({
      baseUrl: apiBaseUrl,
      credentials: 'include',
      getAccessToken: () => useSessionStore.getState().accessToken,
      onUnauthorizedRefresh: () => refreshSessionSingleFlight('interceptor'),
      onUnauthorizedPermanent: () => {
        teardownSession('session_expired', { broadcast: true });
      },
    });
  }

  return mainClient;
}

/**
 * Permite injetar clientes mockados em testes unitários/de tela sem monkey-patching global.
 */
export function configureAuthClientsForTests(clients: {
  apiClient: NosuApiClient;
  refreshApiClient?: NosuApiClient;
}): void {
  mainClient = clients.apiClient;
  if (clients.refreshApiClient) {
    refreshClient = clients.refreshApiClient;
  }
  inFlightRefreshPromise = null;
  bootstrapPromise = null;
}

export function resetAuthManagerForTests(): void {
  inFlightRefreshPromise = null;
  bootstrapPromise = null;
  mainClient = null;
  refreshClient = createNosuApiClient({
    baseUrl: apiBaseUrl,
    credentials: 'include',
  });
}

export function teardownSession(_reason: string, options?: { broadcast?: boolean }): void {
  useSessionStore.getState().clearSession();
  queryClient.clear();

  if (options?.broadcast !== false) {
    broadcastSessionCleared();
  }
}

export async function refreshSessionSingleFlight(
  source: 'boot' | 'interceptor' | 'manual',
): Promise<string | null> {
  if (inFlightRefreshPromise) {
    return inFlightRefreshPromise;
  }

  inFlightRefreshPromise = runWithRefreshLock(async () => {
    try {
      const { data, response } = await refreshClient.POST('/api/v1/auth/refresh');
      if (!response.ok || !data?.accessToken) {
        return null;
      }

      const store = useSessionStore.getState();
      store.setTokens({
        accessToken: data.accessToken,
        accessTokenExpiresAt: data.accessTokenExpiresAt,
      });
      store.recordEvent({
        type: 'session.refreshed',
        status: 'success',
        detail: `source=${source}; expiresAt=${data.accessTokenExpiresAt}`,
      });

      return data.accessToken;
    } catch {
      return null;
    }
  }).finally(() => {
    inFlightRefreshPromise = null;
  });

  return inFlightRefreshPromise;
}

export async function hydrateIdentity(source: 'boot' | 'login' | 'manual'): Promise<boolean> {
  const client = getApiClient();

  try {
    const [meResult, menusResult] = await Promise.all([
      client.GET('/api/v1/auth/me'),
      client.GET('/api/v1/auth/me/menus'),
    ]);

    if (!meResult.response.ok || !meResult.data || !menusResult.response.ok || !menusResult.data) {
      if (meResult.response.status === 401 || menusResult.response.status === 401) {
        teardownSession('identity_unauthorized', { broadcast: false });
      }
      return false;
    }

    const store = useSessionStore.getState();
    store.setIdentity({
      user: meResult.data,
      menus: menusResult.data,
    });
    store.recordEvent({
      type: 'identity.hydrated',
      status: 'success',
      detail: `source=${source}; roles=${meResult.data.roles.join(',')}; permissions=${meResult.data.permissions.length}; menus=${menusResult.data.length}`,
    });

    return true;
  } catch {
    return false;
  }
}

export async function bootstrapSession(): Promise<boolean> {
  if (bootstrapPromise) {
    return bootstrapPromise;
  }

  bootstrapPromise = (async () => {
    const store = useSessionStore.getState();
    if (store.phase !== 'authenticated') {
      store.setPhase('initializing');
    }

    const token = await refreshSessionSingleFlight('boot');
    if (!token) {
      teardownSession('boot_unauthenticated', { broadcast: false });
      return false;
    }

    const hydrated = await hydrateIdentity('boot');
    if (!hydrated) {
      teardownSession('boot_hydration_failed', { broadcast: false });
      return false;
    }

    return true;
  })().finally(() => {
    bootstrapPromise = null;
  });

  return bootstrapPromise;
}

export async function completeLoginSession(loginData: LoginResponse): Promise<boolean> {
  // Garante isolamento pós-acesso antes de hidratar uma nova conta na mesma aba.
  queryClient.clear();

  const store = useSessionStore.getState();
  store.setTokens({
    accessToken: loginData.accessToken,
    accessTokenExpiresAt: loginData.accessTokenExpiresAt,
  });
  store.recordEvent({
    type: 'auth.login',
    status: 'success',
    detail: `userId=${loginData.user.id}; expiresAt=${loginData.accessTokenExpiresAt}`,
  });

  const hydrated = await hydrateIdentity('login');
  if (!hydrated) {
    teardownSession('login_hydration_failed', { broadcast: false });
    return false;
  }

  return true;
}

export async function logoutSession(): Promise<void> {
  const client = getApiClient();
  try {
    await client.POST('/api/v1/auth/logout');
  } catch {
    // Mesmo em falha de rede, o expurgo local e entre abas é obrigatório (RN-AUTH-09).
  } finally {
    teardownSession('user_logout', { broadcast: true });
  }
}

export function attachCrossTabSessionListener(): () => void {
  return subscribeSessionCleared(() => {
    teardownSession('cross_tab_logout', { broadcast: false });
  });
}
