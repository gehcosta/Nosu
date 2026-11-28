import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { createNosuApiClient } from './index.js';

describe('createNosuApiClient', () => {
  it('calls /api/v1/status and injects in-memory bearer token when present', async () => {
    let capturedAuthHeader: string | null = null;
    let capturedUrl = '';

    const fakeFetch: typeof globalThis.fetch = async (input) => {
      const req = input instanceof Request ? input : new Request(input);
      capturedUrl = req.url;
      capturedAuthHeader = req.headers.get('Authorization');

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
      baseUrl: 'http://localhost:5000',
      getAccessToken: () => 'memory-jwt-token',
      fetchImpl: fakeFetch,
    });

    const { data, error } = await client.GET('/api/v1/status');

    assert.equal(error, undefined);
    assert.equal(data?.status, 'ok');
    assert.equal(data?.version, 'v1');
    assert.equal(capturedUrl, 'http://localhost:5000/api/v1/status');
    assert.equal(capturedAuthHeader, 'Bearer memory-jwt-token');
  });
});
