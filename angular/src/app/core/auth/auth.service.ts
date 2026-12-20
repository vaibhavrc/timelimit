import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthResponseDto,
  CurrentUserDto,
  LoginRequestDto,
  RefreshTokenRequestDto,
  RegisterRequestDto,
} from './auth.models';

const ACCESS_TOKEN_KEY = 'timelimit.auth.accessToken';
const EXPIRES_AT_KEY = 'timelimit.auth.expiresAtUtc';
const REFRESH_TOKEN_KEY = 'timelimit.auth.refreshToken';
const REMEMBER_ME_KEY = 'timelimit.auth.rememberMe';
const USER_KEY = 'timelimit.auth.user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly baseUrl = `${environment.apiBaseUrl}/api/auth`;

  private readonly _user = signal<CurrentUserDto | null>(null);
  private readonly _rememberMe = signal<boolean>(false);
  private readonly _isLoading = signal<boolean>(false);

  readonly user = this._user.asReadonly();
  readonly rememberMe = this._rememberMe.asReadonly();
  readonly isLoading = this._isLoading.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== null && this.getAccessToken() !== null);

  constructor() {
    this.restoreSession();
  }

  register(payload: RegisterRequestDto): Observable<AuthResponseDto> {
    this._isLoading.set(true);
    return this.http.post<AuthResponseDto>(`${this.baseUrl}/register`, payload).pipe(
      tap((response) => this.persistSession(response)),
      finalize(() => this._isLoading.set(false))
    );
  }

  login(payload: LoginRequestDto): Observable<AuthResponseDto> {
    this._isLoading.set(true);
    return this.http.post<AuthResponseDto>(`${this.baseUrl}/login`, payload).pipe(
      tap((response) => this.persistSession(response)),
      finalize(() => this._isLoading.set(false))
    );
  }

  refresh(): Observable<AuthResponseDto> {
    const refreshToken = this.getRefreshToken();
    const payload: RefreshTokenRequestDto = { refreshToken: refreshToken ?? '' };

    return this.http.post<AuthResponseDto>(`${this.baseUrl}/refresh`, payload).pipe(
      tap((response) => this.persistSession(response))
    );
  }

  logout(): Observable<void> {
    const refreshToken = this.getRefreshToken();
    return this.http.post<void>(`${this.baseUrl}/logout`, { refreshToken }).pipe(
      catchError(() => of(undefined)),
      tap(() => {
        this.clearSession();
        void this.router.navigate(['/auth/login']);
      })
    );
  }

  loadCurrentUser(): Observable<CurrentUserDto> {
    return this.http.get<CurrentUserDto>(`${this.baseUrl}/me`).pipe(
      tap((user) => {
        this._user.set(user);
        const storage = this.getActiveStorage();
        storage.setItem(USER_KEY, JSON.stringify(user));
      })
    );
  }

  getAccessToken(): string | null {
    return localStorage.getItem(ACCESS_TOKEN_KEY) ?? sessionStorage.getItem(ACCESS_TOKEN_KEY);
  }

  getRefreshToken(): string | null {
    return localStorage.getItem(REFRESH_TOKEN_KEY);
  }

  clearSession(): void {
    this.removeKeys(localStorage);
    this.removeKeys(sessionStorage);
    this._user.set(null);
    this._rememberMe.set(false);
  }

  private persistSession(response: AuthResponseDto): void {
    this.removeKeys(localStorage);
    this.removeKeys(sessionStorage);

    const storage = response.rememberMe ? localStorage : sessionStorage;
    storage.setItem(ACCESS_TOKEN_KEY, response.accessToken);
    storage.setItem(EXPIRES_AT_KEY, response.expiresAtUtc);
    storage.setItem(REMEMBER_ME_KEY, String(response.rememberMe));
    storage.setItem(USER_KEY, JSON.stringify(response.user));

    if (response.rememberMe && response.refreshToken) {
      localStorage.setItem(REFRESH_TOKEN_KEY, response.refreshToken);
    }

    this._user.set(response.user);
    this._rememberMe.set(response.rememberMe);
  }

  private restoreSession(): void {
    const storage = localStorage.getItem(ACCESS_TOKEN_KEY)
      ? localStorage
      : sessionStorage.getItem(ACCESS_TOKEN_KEY)
        ? sessionStorage
        : null;

    if (!storage) {
      return;
    }

    const userJson = storage.getItem(USER_KEY);
    if (userJson) {
      try {
        this._user.set(JSON.parse(userJson) as CurrentUserDto);
        this._rememberMe.set(storage.getItem(REMEMBER_ME_KEY) === 'true');
      } catch {
        this.clearSession();
      }
    }
  }

  private getActiveStorage(): Storage {
    return this._rememberMe() ? localStorage : sessionStorage;
  }

  private removeKeys(storage: Storage): void {
    storage.removeItem(ACCESS_TOKEN_KEY);
    storage.removeItem(EXPIRES_AT_KEY);
    storage.removeItem(REFRESH_TOKEN_KEY);
    storage.removeItem(REMEMBER_ME_KEY);
    storage.removeItem(USER_KEY);
  }
}
