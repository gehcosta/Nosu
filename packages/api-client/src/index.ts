import createClient, { type Client, type Middleware } from 'openapi-fetch';
import type { components, paths } from './schema.gen.js';

export type { components, paths };
export type SystemStatusResponse = components['schemas']['SystemStatusResponse'];
export type RegisterRequest = components['schemas']['RegisterRequest'];
export type RegisterResponse = components['schemas']['RegisterResponse'];
export type LoginRequest = components['schemas']['LoginRequest'];
export type LoginResponse = components['schemas']['LoginResponse'];
export type LoginUserResponse = components['schemas']['LoginUserResponse'];
export type RefreshResponse = components['schemas']['RefreshResponse'];
export type ChangePasswordRequest = components['schemas']['ChangePasswordRequest'];
export type ForgotPasswordRequest = components['schemas']['ForgotPasswordRequest'];
export type ResetPasswordRequest = components['schemas']['ResetPasswordRequest'];
export type CurrentUserResponse = components['schemas']['CurrentUserResponse'];
export type MenuItemResponse = components['schemas']['MenuItemResponse'];

export type ProblemDetailsResponse = {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
};

export type NosuApiClient = Client<paths>;

export const NOSU_CLIENT_HEADER = 'X-Nosu-Client';
export const NOSU_WEB_CLIENT_VALUE = 'web';

const PUBLIC_AUTH_PATHS = new Set([
  '/api/v1/auth/login',
  '/api/v1/auth/register',
  '/api/v1/auth/refresh',
  '/api/v1/auth/logout',
  '/api/v1/auth/forgot-password',
  '/api/v1/auth/reset-password',
]);

function isPublicAuthPath(url: string): boolean {
  try {
    const pathname = new URL(url, 'http://localhost').pathname.replace(/\/+$/, '');
    return PUBLIC_AUTH_PATHS.has(pathname);
  } catch {
    return false;
  }
}

export type NosuCredentialsMode = 'include' | 'omit' | 'same-origin';

export type NosuApiClientOptions = {
  baseUrl: string;
  getAccessToken?: () => string | null;
  onUnauthorizedRefresh?: () => Promise<string | null>;
  onUnauthorizedPermanent?: () => void;
  credentials?: NosuCredentialsMode;
  clientHeaderValue?: string | null;
  fetchImpl?: typeof globalThis.fetch;
};

export function createNosuApiClient(options: NosuApiClientOptions): NosuApiClient {
  const credentials = options.credentials ?? 'include';
  const clientHeaderValue =
    options.clientHeaderValue === undefined ? NOSU_WEB_CLIENT_VALUE : options.clientHeaderValue;

  const client = createClient<paths>({
    baseUrl: options.baseUrl,
    credentials,
    fetch: options.fetchImpl,
  });

  const clonedRequests = new WeakMap<Request, Request>();
  const retriedRequests = new WeakSet<Request>();

  const authMiddleware: Middleware = {
    async onRequest({ request }) {
      if (clientHeaderValue && !request.headers.has(NOSU_CLIENT_HEADER)) {
        request.headers.set(NOSU_CLIENT_HEADER, clientHeaderValue);
      }

      if (options.getAccessToken && !request.headers.has('Authorization')) {
        const token = options.getAccessToken();
        if (token) {
          request.headers.set('Authorization', `Bearer ${token}`);
        }
      }

      if (
        options.onUnauthorizedRefresh &&
        !retriedRequests.has(request) &&
        !isPublicAuthPath(request.url)
      ) {
        try {
          clonedRequests.set(request, request.clone());
        } catch {
          // Non-cloneable request bodies fall back to returning the original 401.
        }
      }

      return request;
    },

    async onResponse({ request, response }) {
      if (
        response.status !== 401 ||
        !options.onUnauthorizedRefresh ||
        retriedRequests.has(request) ||
        isPublicAuthPath(request.url)
      ) {
        return response;
      }

      const nextToken = await options.onUnauthorizedRefresh();
      if (!nextToken) {
        options.onUnauthorizedPermanent?.();
        return response;
      }

      const originalClone = clonedRequests.get(request);
      if (!originalClone) {
        return response;
      }

      const retryHeaders = new Headers(originalClone.headers);
      retryHeaders.set('Authorization', `Bearer ${nextToken}`);
      if (clientHeaderValue && !retryHeaders.has(NOSU_CLIENT_HEADER)) {
        retryHeaders.set(NOSU_CLIENT_HEADER, clientHeaderValue);
      }

      const retryRequest = new Request(originalClone, {
        headers: retryHeaders,
        credentials,
      });
      retriedRequests.add(retryRequest);

      const fetchFn = options.fetchImpl ?? globalThis.fetch;
      return fetchFn(retryRequest);
    },
  };

  client.use(authMiddleware);

  return client;
}
