import { TestBed } from '@angular/core/testing';
import { authResponse, user } from '../../../testing/fixtures';
import { AuthStore, SESSION_STORAGE_KEY, isExpired } from './auth.store';

describe('AuthStore', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => vi.useRealTimers());

  const create = () => TestBed.inject(AuthStore);

  it('starts anonymous', () => {
    const store = create();
    expect(store.isAuthenticated()).toBe(false);
    expect(store.user()).toBeNull();
    expect(store.validToken()).toBeNull();
  });

  it('signs in, persists and signs out', () => {
    const store = create();
    store.signIn(authResponse());
    expect(store.isAuthenticated()).toBe(true);
    expect(store.token()).toBe('token-123');
    expect(store.validToken()).toBe('token-123');
    expect(JSON.parse(localStorage.getItem(SESSION_STORAGE_KEY) ?? '{}').accessToken).toBe(
      'token-123',
    );

    store.signOut();
    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('restores a valid session from storage', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(authResponse()));
    expect(create().user()?.displayName).toBe(user.displayName);
  });

  it('discards expired or corrupted sessions on startup', () => {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(authResponse(-1000)));
    expect(create().isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();

    TestBed.resetTestingModule();
    localStorage.setItem(SESSION_STORAGE_KEY, '{not json');
    expect(create().isAuthenticated()).toBe(false);
  });

  it('ignores an already expired login response', () => {
    const store = create();
    store.signIn(authResponse(-5000));
    expect(store.isAuthenticated()).toBe(false);
  });

  it('updates the user', () => {
    const store = create();
    store.updateUser({ ...user, displayName: 'Ignorado' });
    expect(store.user()).toBeNull();
    store.signIn(authResponse());
    store.updateUser({ ...user, displayName: 'Ana 2' });
    expect(store.user()?.displayName).toBe('Ana 2');
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toContain('Ana 2');
  });

  it('expires the session on a timer and notifies listeners', () => {
    vi.useFakeTimers();
    const store = create();
    const listener = vi.fn();
    store.onExpired(listener);
    store.signIn(authResponse(60_000));
    vi.advanceTimersByTime(55_000);
    expect(store.isAuthenticated()).toBe(false);
    expect(listener).toHaveBeenCalledOnce();
  });

  it('validToken() drops a session that expired without the timer', () => {
    vi.useFakeTimers();
    const store = create();
    const listener = vi.fn();
    store.onExpired(listener);
    store.signIn(authResponse(60_000));
    vi.setSystemTime(Date.now() + 120_000);
    expect(store.validToken()).toBeNull();
    expect(listener).toHaveBeenCalled();
  });

  it('isExpired applies a safety margin and rejects invalid dates', () => {
    const now = Date.parse('2026-12-16T12:00:00Z');
    expect(isExpired({ expiresAt: '2026-12-16T12:00:05Z' }, now)).toBe(true);
    expect(isExpired({ expiresAt: '2026-12-16T13:00:00Z' }, now)).toBe(false);
    expect(isExpired({ expiresAt: 'nope' }, now)).toBe(true);
  });
});
