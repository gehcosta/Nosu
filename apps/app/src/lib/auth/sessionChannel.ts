const AUTH_CHANNEL_NAME = 'nosu:auth';
const REFRESH_LOCK_NAME = 'nosu:auth:refresh';

export type AuthCrossTabMessage = {
  type: 'SESSION_CLEARED';
  at: string;
};

type NavigatorWithLocks = Navigator & {
  locks?: {
    request: <T>(name: string, callback: () => Promise<T>) => Promise<T>;
  };
};

/**
 * Serializa chamadas de refresh entre abas do mesmo navegador via Web Locks API,
 * sem jamais compartilhar access tokens ou refresh tokens entre abas (RN-AUTH-04).
 */
export async function runWithRefreshLock<T>(operation: () => Promise<T>): Promise<T> {
  const nav = typeof navigator !== 'undefined' ? (navigator as NavigatorWithLocks) : undefined;
  if (nav?.locks && typeof nav.locks.request === 'function') {
    return nav.locks.request(REFRESH_LOCK_NAME, operation);
  }

  return operation();
}

/**
 * Emite um sinal sem segredos para desconectar imediatamente outras abas abertas
 * no mesmo navegador (RN-AUTH-09).
 */
export function broadcastSessionCleared(): void {
  if (typeof BroadcastChannel === 'undefined') {
    return;
  }

  try {
    const channel = new BroadcastChannel(AUTH_CHANNEL_NAME);
    const message: AuthCrossTabMessage = {
      type: 'SESSION_CLEARED',
      at: new Date().toISOString(),
    };
    channel.postMessage(message);
    channel.close();
  } catch {
    // Ambientes sem suporte completo a BroadcastChannel ignoram silenciosamente.
  }
}

export function subscribeSessionCleared(onCleared: () => void): () => void {
  if (typeof BroadcastChannel === 'undefined') {
    return () => {};
  }

  try {
    const channel = new BroadcastChannel(AUTH_CHANNEL_NAME);
    channel.onmessage = (event: MessageEvent<AuthCrossTabMessage>) => {
      if (event.data?.type === 'SESSION_CLEARED') {
        onCleared();
      }
    };

    return () => {
      channel.close();
    };
  } catch {
    return () => {};
  }
}
