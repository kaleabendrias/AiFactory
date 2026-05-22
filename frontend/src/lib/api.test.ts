import { describe, it, expect, beforeEach, vi } from 'vitest';
import { api, ApiError, newIdempotencyKey } from './api';
import { clearSession, getSession, setSession } from './auth';

function makeSession(overrides: Partial<Parameters<typeof setSession>[0]> = {}) {
  setSession({
    accessToken: 'xyz',
    expiresAtUtc: new Date(Date.now() + 60_000).toISOString(),
    username: 'admin',
    roles: ['Admin'],
    ...overrides
  });
}

describe('api client', () => {
  beforeEach(() => {
    clearSession();
    vi.restoreAllMocks();
  });

  it('attaches bearer token from session', async () => {
    makeSession();
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(new Response('{}', { status: 200, headers: { 'content-type': 'application/json' } }));

    await api.get('/api/orchestration/apps/123');

    const init = fetchSpy.mock.calls[0]?.[1] as RequestInit;
    expect((init.headers as Record<string, string>).Authorization).toBe('Bearer xyz');
  });

  it('throws ApiError on non-2xx', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response('boom', { status: 500 }));
    await expect(api.get('/api/x')).rejects.toBeInstanceOf(ApiError);
  });

  it('forwards Idempotency-Key header on POST', async () => {
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(new Response('{}', { status: 200, headers: { 'content-type': 'application/json' } }));

    await api.post('/api/foo', { a: 1 }, 'my-key');

    const init = fetchSpy.mock.calls[0]?.[1] as RequestInit;
    expect((init.headers as Record<string, string>)['Idempotency-Key']).toBe('my-key');
  });

  it('clears session on 401', async () => {
    makeSession();
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response('nope', { status: 401 }));

    await expect(api.get('/api/me')).rejects.toBeInstanceOf(ApiError);
    expect(getSession()).toBeNull();
  });

  it('does not attach Authorization without a session', async () => {
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(new Response('{}', { status: 200, headers: { 'content-type': 'application/json' } }));

    await api.get('/api/identity/login');
    const init = fetchSpy.mock.calls[0]?.[1] as RequestInit;
    expect((init.headers as Record<string, string>).Authorization).toBeUndefined();
  });

  it('newIdempotencyKey is unique per call', () => {
    const a = newIdempotencyKey('test');
    const b = newIdempotencyKey('test');
    expect(a).not.toBe(b);
    expect(a.startsWith('test-')).toBe(true);
  });
});
