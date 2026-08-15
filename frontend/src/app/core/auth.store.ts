import { Injectable, computed, signal } from '@angular/core';
import { LoginResponse, Role } from './api.types';

const STORAGE_KEY = 'md.session';

export interface Session {
  token: string;
  email: string;
  role: string;
  expiresAt: string;
}

/**
 * Holds the signed-in session.
 *
 * The role is used only to decide what to render. The API enforces it on every
 * request regardless — LoginResponse.Role is documented server-side as "a
 * convenience for the UI, not a security boundary", and this class treats it
 * that way: a Viewer who forces an admin control still gets a 403, and the UI
 * shows it.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly _session = signal<Session | null>(restore());

  readonly session = this._session.asReadonly();

  readonly isSignedIn = computed(() => this._session() !== null);

  readonly email = computed(() => this._session()?.email ?? null);

  readonly role = computed<Role | null>(() => (this._session()?.role as Role) ?? null);

  /** Admin may create, distribute, and change status. Viewer is read-only. */
  readonly isAdmin = computed(() => this._session()?.role === 'Admin');

  signIn(response: LoginResponse): void {
    const session: Session = {
      token: response.token,
      email: response.email,
      role: response.role,
      expiresAt: response.expiresAt,
    };

    this._session.set(session);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }

  signOut(): void {
    this._session.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  token(): string | null {
    return this._session()?.token ?? null;
  }
}

/**
 * Reads a stored session, discarding one whose token has already expired.
 * Without the expiry check the app would boot looking signed in and then fail
 * every write with a 401, which reads as a bug rather than an expired session.
 */
function restore(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);

    if (!raw) {
      return null;
    }

    const session = JSON.parse(raw) as Session;

    if (!session.token || new Date(session.expiresAt).getTime() <= Date.now()) {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }

    return session;
  } catch {
    localStorage.removeItem(STORAGE_KEY);
    return null;
  }
}
