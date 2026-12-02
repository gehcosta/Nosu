import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { createNosuApiClient, NOSU_CLIENT_HEADER, NOSU_WEB_CLIENT_VALUE } from './index.js';

describe('createNosuApiClient', () => {
  it('calls /api/v1/status and injects in-memory bearer token, CSRF header and include credentials', async () => {
    let capturedAuthHeader: string | null = null;
    let capturedClientHeader: string | null = null;
    let capturedCredentials: string | undefined;
    let capturedUrl = '';

    const fakeFetch: typeof globalThis.fetch = async (input) => {
      const req = input instanceof Request ? input : new Request(input);
      capturedUrl = req.url;
      capturedAuthHeader = req.headers.get('Authorization');
      capturedClientHeader = req.headers.get(NOSU_CLIENT_HEADER);
      capturedCredentials = req.credentials;

      return new Response(
        JSON.stringify({
          status: 'ok',
          version: 'v1',
          timestampUtc: '2026-11-28T18:00:00Z',
        }),
        {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        },
      );
    };

    const client = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      getAccessToken: () => 'memory-jwt-token',
      fetchImpl: fakeFetch,
    });

    const { data, error } = await client.GET('/api/v1/status');

    assert.equal(error, undefined);
    assert.equal(data?.status, 'ok');
    assert.equal(data?.version, 'v1');
    assert.equal(capturedUrl, 'http://localhost:5189/api/v1/status');
    assert.equal(capturedAuthHeader, 'Bearer memory-jwt-token');
    assert.equal(capturedClientHeader, NOSU_WEB_CLIENT_VALUE);
    assert.equal(capturedCredentials, 'include');
  });

  it('refreshes once on 401 for authenticated POST routes preserving JSON body', async () => {
    let currentToken = 'expired-jwt';
    let refreshCalls = 0;
    const seenBodies: string[] = [];
    const seenAuthHeaders: Array<string | null> = [];

    const fakeFetch: typeof globalThis.fetch = async (input) => {
      const req = input instanceof Request ? input : new Request(input);
      const auth = req.headers.get('Authorization');
      seenAuthHeaders.push(auth);
      seenBodies.push(await req.text());

      if (auth === 'Bearer expired-jwt') {
        return new Response(JSON.stringify({ title: 'Identity.Auth.Unauthorized', status: 401 }), {
          status: 401,
          headers: { 'Content-Type': 'application/problem+json' },
        });
      }

      return new Response(null, { status: 204 });
    };

    const client = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      getAccessToken: () => currentToken,
      onUnauthorizedRefresh: async () => {
        refreshCalls += 1;
        currentToken = 'fresh-jwt';
        return currentToken;
      },
      fetchImpl: fakeFetch,
    });

    const { response } = await client.POST('/api/v1/auth/change-password', {
      body: {
        currentPassword: 'Old#Password1',
        newPassword: 'New#Password2',
      },
    });

    assert.equal(response.status, 204);
    assert.equal(refreshCalls, 1);
    assert.deepEqual(seenAuthHeaders, ['Bearer expired-jwt', 'Bearer fresh-jwt']);
    assert.equal(seenBodies[0], seenBodies[1]);
  });

  it('never triggers auto-refresh on public auth endpoints and calls onUnauthorizedPermanent when refresh fails', async () => {
    let refreshCalls = 0;
    let permanentCalls = 0;

    const fakeFetch: typeof globalThis.fetch = async () =>
      new Response(JSON.stringify({ title: 'Identity.Auth.InvalidCredentials', status: 401 }), {
        status: 401,
        headers: { 'Content-Type': 'application/problem+json' },
      });

    const client = createNosuApiClient({
      baseUrl: 'http://localhost:5189',
      getAccessToken: () => 'expired-jwt',
      onUnauthorizedRefresh: async () => {
        refreshCalls += 1;
        return null;
      },
      onUnauthorizedPermanent: () => {
        permanentCalls += 1;
      },
      fetchImpl: fakeFetch,
    });

    // Public auth login 401 -> zero refresh attempts
    const loginRes = await client.POST('/api/v1/auth/login', {
      body: { email: 'a@nosu.test', password: 'wrong' },
    });
    assert.equal(loginRes.response.status, 401);
    assert.equal(refreshCalls, 0);
    assert.equal(permanentCalls, 0);

    // Authenticated /me 401 with failed refresh -> 1 refresh attempt + permanent handler
    const meRes = await client.GET('/api/v1/auth/me');
    assert.equal(meRes.response.status, 401);
    assert.equal(refreshCalls, 1);
    assert.equal(permanentCalls, 1);
  });
});
