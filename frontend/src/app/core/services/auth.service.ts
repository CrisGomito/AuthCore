import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { catchError, map, Observable, of, switchMap, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthUser,
  LoginRequest,
  ProtectedDashboardResponse,
  RegisterRequest,
} from '../models/auth.models';

export const USERNAME_STORAGE_KEY = 'auth_username';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  private readonly _user = signal<AuthUser | null>(null);
  private readonly _storedUsername = signal<string | null>(this.readStoredUsername());
  private readonly _sessionChecked = signal(false);
  private readonly _csrfReady = signal(false);

  readonly user = this._user.asReadonly();
  readonly storedUsername = this._storedUsername.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== null);
  readonly displayName = computed(
    () => this._user()?.fullName ?? this._storedUsername() ?? '',
  );

  ensureCsrfToken(): Observable<boolean> {
    if (this._csrfReady()) {
      return of(true);
    }
    return this.http.get<{ csrfToken: string }>(`${this.baseUrl}/auth/csrf-token`).pipe(
      tap(() => this._csrfReady.set(true)),
      map(() => true),
      catchError(() => of(false)),
    );
  }

  login(payload: LoginRequest): Observable<AuthUser> {
    return this.ensureCsrfToken().pipe(
      switchMap(() => this.http.post<AuthUser>(`${this.baseUrl}/auth/login`, payload)),
      tap((user) => this.persistAuthenticatedUser(user)),
    );
  }

  register(payload: RegisterRequest): Observable<AuthUser> {
    return this.ensureCsrfToken().pipe(
      switchMap(() => this.http.post<AuthUser>(`${this.baseUrl}/auth/register`, payload)),
      tap((user) => this.persistAuthenticatedUser(user)),
    );
  }

  validateSession(forceRefresh = false): Observable<boolean> {
    if (this._sessionChecked() && !forceRefresh && this._user() !== null) {
      return of(true);
    }

    return this.http.get<AuthUser>(`${this.baseUrl}/auth/me`).pipe(
      tap((user) => {
        this.persistAuthenticatedUser(user);
        this._sessionChecked.set(true);
      }),
      map(() => true),
      catchError(() => {
        this.clearLocalSession();
        this._sessionChecked.set(true);
        return of(false);
      }),
    );
  }

  logout(): Observable<void> {
    return this.ensureCsrfToken().pipe(
      switchMap(() => this.http.post<void>(`${this.baseUrl}/auth/logout`, {})),
      catchError(() => of(undefined)),
      tap(() => this.clearLocalSession()),
    );
  }

  getProtectedDashboard(): Observable<ProtectedDashboardResponse> {
    return this.http.get<ProtectedDashboardResponse>(`${this.baseUrl}/protected/dashboard`);
  }

  getAdminResource(): Observable<{ message: string; verifiedRole: string }> {
    return this.http.get<{ message: string; verifiedRole: string }>(
      `${this.baseUrl}/protected/admin`,
    );
  }

  simulateSessionExpiry(): Observable<{ message: string }> {
    return this.ensureCsrfToken().pipe(
      switchMap(() =>
        this.http.post<{ message: string }>(`${this.baseUrl}/auth/simulate-expiry`, {}),
      ),
    );
  }

  clearLocalSession(): void {
    this._user.set(null);
    this._storedUsername.set(null);
    if (typeof localStorage !== 'undefined') {
      localStorage.removeItem(USERNAME_STORAGE_KEY);
    }
  }

  private persistAuthenticatedUser(user: AuthUser): void {
    this._user.set(user);
    this._storedUsername.set(user.fullName);
    if (typeof localStorage !== 'undefined') {
      // Únicamente almacenamos el nombre de usuario en localStorage; jamás el token de sesión.
      localStorage.setItem(USERNAME_STORAGE_KEY, user.fullName);
    }
  }

  private readStoredUsername(): string | null {
    if (typeof localStorage === 'undefined') {
      return null;
    }
    return localStorage.getItem(USERNAME_STORAGE_KEY);
  }
}
