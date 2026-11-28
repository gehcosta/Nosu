import createClient, { type Client, type Middleware } from 'openapi-fetch';
import type { components, paths } from './schema.gen.js';

export type { components, paths };
export type SystemStatusResponse = components['schemas']['SystemStatusResponse'];
export type NosuApiClient = Client<paths>;

export type NosuApiClientOptions = {
  baseUrl: string;
  getAccessToken?: () => string | null;
  fetchImpl?: typeof globalThis.fetch;
};

export function createNosuApiClient(options: NosuApiClientOptions): NosuApiClient {
  const client = createClient<paths>({
    baseUrl: options.baseUrl,
    fetch: options.fetchImpl,
  });

  if (options.getAccessToken) {
    const getAccessToken = options.getAccessToken;
    const authMiddleware: Middleware = {
      async onRequest({ request }) {
        const token = getAccessToken();
        if (token) {
          request.headers.set('Authorization', `Bearer ${token}`);
        }
        return request;
      },
    };
    client.use(authMiddleware);
  }

  return client;
}
