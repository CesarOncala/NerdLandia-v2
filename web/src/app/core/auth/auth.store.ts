import { Injectable, computed, inject, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import type { AuthResponse, User } from '../models/api.models';

export interface Session {
  accessToken: string;
  expiresAt: string;
  user: User;
}

export const SESSION_STORAGE_KEY = 'nl.session';
/** Small safety margin so we never send a token that expires mid-request. */
const EXPIRY_SKEW_MS = 10_000;

/**
 * Holds the signed-in session in a signal and mirrors it to localStorage.
 * The session is dropped automatically when the JWT expires.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly storage = inject(DOCUMENT).defaultView?.localStorage ?? null;
  private readonly session = signal<Session | null>(null);
  private expiryTimer: ReturnType<typeof setTimeout> | null = null;
  private readonly expiredListeners: (() => void)[] = [];

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.accessToken ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  constructor() {
    this.restore();
  }

  /** Stores the response of login/register. */
  signIn(response: AuthResponse): void {
    const session: Session = {
      accessToken: response.accessToken,
      expiresAt: response.expiresAt,
      user: response.user,
    };
    if (isExpired(session)) {
      this.clear();
      return;
    }
    this.session.set(session);
    this.persist(session);
    this.scheduleExpiry(session);
  }

  updateUser(user: User): void {
    const current = this.session();
    if (!current) return;
    const next = { ...current, user };
    this.session.set(next);
    this.persist(next);
  }

  signOut(): void {
    this.clear();
  }

  /** Returns the token only if it is still valid; clears the session otherwise. */
  validToken(): string | null {
    const current = this.session();
    if (!current) return null;
    if (isExpired(current)) {
      this.expire();
      return null;
    }
    return current.accessToken;
  }

  /** Registers a callback for when the session expires on its own. */
  onExpired(listener: () => void): void {
    this.expiredListeners.push(listener);
  }

  private expire(): void {
    if (!this.session()) return;
    this.clear();
    this.expiredListeners.forEach((listener) => listener());
  }

  private restore(): void {
    const raw = this.readStorage();
    if (!raw) return;
    try {
      const parsed = JSON.parse(raw) as Partial<Session>;
      if (!parsed.accessToken || !parsed.expiresAt || !parsed.user) throw new Error('invalid');
      const session = parsed as Session;
      if (isExpired(session)) throw new Error('expired');
      this.session.set(session);
      this.scheduleExpiry(session);
    } catch {
      this.removeStorage();
    }
  }

  private scheduleExpiry(session: Session): void {
    this.cancelTimer();
    const ms = Date.parse(session.expiresAt) - Date.now() - EXPIRY_SKEW_MS;
    // setTimeout overflows above ~24.8 days; validToken() still guards those cases.
    if (ms > 0 && ms < 2_147_000_000) {
      this.expiryTimer = setTimeout(() => this.expire(), ms);
    }
  }

  private clear(): void {
    this.cancelTimer();
    this.session.set(null);
    this.removeStorage();
  }

  private cancelTimer(): void {
    if (this.expiryTimer) clearTimeout(this.expiryTimer);
    this.expiryTimer = null;
  }

  private persist(session: Session): void {
    try {
      this.storage?.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    } catch {
      // Storage full or blocked (private mode): the session still works in memory.
    }
  }

  private readStorage(): string | null {
    try {
      return this.storage?.getItem(SESSION_STORAGE_KEY) ?? null;
    } catch {
      return null;
    }
  }

  private removeStorage(): void {
    try {
      this.storage?.removeItem(SESSION_STORAGE_KEY);
    } catch {
      // ignore
    }
  }
}

export function isExpired(session: Pick<Session, 'expiresAt'>, now = Date.now()): boolean {
  const expiresAt = Date.parse(session.expiresAt);
  return Number.isNaN(expiresAt) || expiresAt - EXPIRY_SKEW_MS <= now;
}
