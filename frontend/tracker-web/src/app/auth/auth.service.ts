import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { map, Observable, tap } from 'rxjs';

export type UserRole = 'Admin' | 'Maintainer' | 'Reporter';

export interface AuthSession {
  token: string;
  expiresAtUtc: string;
  userId: string;
  tenantId: string;
  email: string;
  role: UserRole;
}

export interface LoginRequest {
  tenantId: string;
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  userId: string;
  tenantId: string;
  email: string;
  role: UserRole;
}

const SESSION_STORAGE_KEY = 'tracker_auth_session';

/**
 * Holds the active user session in Angular signals (backed by sessionStorage so
 * refreshing a tab preserves the demo login without persisting across closed sessions).
 *
 * Client-side role and tenantId values are strictly for UI labels and hiding actions
 * a role cannot use — real tenant isolation and RBAC are enforced by the C# API.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly _session = signal<AuthSession | null>(this.loadSession());

  readonly session = this._session.asReadonly();
  readonly token = computed(() => this._session()?.token ?? null);
  readonly userId = computed(() => this._session()?.userId ?? null);
  readonly tenantId = computed(() => this._session()?.tenantId ?? null);
  readonly email = computed(() => this._session()?.email ?? null);
  readonly role = computed(() => this._session()?.role ?? null);
  readonly isAuthenticated = computed(() => this._session() !== null);
  readonly isAdmin = computed(() => this._session()?.role === 'Admin');
  readonly canUpdateIssueStatus = computed(() => {
    const role = this._session()?.role;
    return role === 'Admin' || role === 'Maintainer';
  });

  login(request: LoginRequest): Observable<AuthSession> {
    return this.http.post<LoginResponse>('/api/auth/login', request).pipe(
      map((res) => ({
        token: res.accessToken,
        expiresAtUtc: res.expiresAtUtc,
        userId: res.userId,
        tenantId: res.tenantId,
        email: res.email,
        role: res.role,
      })),
      tap((session) => this.setSession(session))
    );
  }

  logout(): void {
    this._session.set(null);
    if (typeof sessionStorage !== 'undefined') {
      try {
        sessionStorage.removeItem(SESSION_STORAGE_KEY);
      } catch {
        // Ignore storage errors in restricted browsing modes.
      }
    }
  }

  private setSession(session: AuthSession): void {
    this._session.set(session);
    if (typeof sessionStorage !== 'undefined') {
      try {
        sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
      } catch {
        // Ignore storage errors in restricted browsing modes.
      }
    }
  }

  private loadSession(): AuthSession | null {
    if (typeof sessionStorage === 'undefined') {
      return null;
    }

    try {
      const raw = sessionStorage.getItem(SESSION_STORAGE_KEY);
      if (!raw) {
        return null;
      }

      const parsed = JSON.parse(raw) as Partial<AuthSession>;
      if (
        !parsed.token ||
        !parsed.userId ||
        !parsed.tenantId ||
        !parsed.email ||
        !parsed.role ||
        !parsed.expiresAtUtc
      ) {
        sessionStorage.removeItem(SESSION_STORAGE_KEY);
        return null;
      }

      const expiresMs = Date.parse(parsed.expiresAtUtc);
      if (Number.isNaN(expiresMs) || expiresMs <= Date.now()) {
        sessionStorage.removeItem(SESSION_STORAGE_KEY);
        return null;
      }

      return parsed as AuthSession;
    } catch {
      return null;
    }
  }
}
