import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { BehaviorSubject, Observable, finalize, map, shareReplay, tap, timeout } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { AuthResponse, LoginRequest, RegisterRequest, User } from '../models/auth';

const AUTH_REQUEST_TIMEOUT_MS = 30_000;

function normalizeUser(value: unknown): User | null {
  if (typeof value !== 'object' || value === null) {
    return null;
  }

  const user = value as Record<string, unknown>;
  const userId = user['userId'];
  const fullName = user['fullName'];
  const email = user['email'];
  const phoneNumber = user['phoneNumber'];
  const role = user['role'];
  if (
    typeof userId !== 'number' ||
    typeof fullName !== 'string' ||
    typeof email !== 'string' ||
    typeof role !== 'string' ||
    (phoneNumber !== undefined && phoneNumber !== null && typeof phoneNumber !== 'string')
  ) {
    return null;
  }

  return {
    userId,
    fullName,
    email,
    phoneNumber: typeof phoneNumber === 'string' ? phoneNumber : undefined,
    role,
  };
}

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly tokenKey = 'ecommerce.auth.token';
  private readonly expiryKey = 'ecommerce.auth.expiresAt';
  private readonly userKey = 'ecommerce.auth.user';
  private readonly currentUserSubject = new BehaviorSubject<User | null>(this.readStoredUser());
  private currentUserRequest: Observable<User> | null = null;
  private currentUserRequestId = 0;
  private sessionGeneration = 0;

  readonly currentUser$ = this.currentUserSubject.asObservable();

  register(request: RegisterRequest): Observable<void> {
    return this.http
      .post<void>(`${API_BASE_URL}/auth/register`, request)
      .pipe(timeout({ first: AUTH_REQUEST_TIMEOUT_MS }));
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_BASE_URL}/auth/login`, request)
      .pipe(
        timeout({ first: AUTH_REQUEST_TIMEOUT_MS }),
        tap((response) => this.storeAuthentication(response)),
      );
  }

  getCurrentUser(): Observable<User> {
    if (this.currentUserRequest) {
      return this.currentUserRequest;
    }

    const requestGeneration = this.sessionGeneration;
    const requestId = ++this.currentUserRequestId;
    const request = this.http.get<User>(`${API_BASE_URL}/auth/me`).pipe(
      timeout({ first: AUTH_REQUEST_TIMEOUT_MS }),
      map((response) => {
        const user = normalizeUser(response);
        if (!user) {
          throw new Error('The user response from the server is invalid.');
        }
        return user;
      }),
      tap((user) => {
        if (requestGeneration === this.sessionGeneration) {
          this.storeUser(user);
        }
      }),
      finalize(() => {
        if (this.currentUserRequestId === requestId) {
          this.currentUserRequest = null;
        }
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.currentUserRequest = request;
    return request;
  }

  logout(): void {
    this.sessionGeneration++;
    this.currentUserRequestId++;
    this.currentUserRequest = null;
    this.clearStoredAuthentication();
    this.currentUserSubject.next(null);
  }

  getToken(): string | null {
    const token = sessionStorage.getItem(this.tokenKey);
    if (!token) {
      if (
        this.currentUserSubject.value !== null ||
        sessionStorage.getItem(this.expiryKey) ||
        sessionStorage.getItem(this.userKey)
      ) {
        this.logout();
      }
      return null;
    }

    const expiresAt = sessionStorage.getItem(this.expiryKey);
    const expiryTime = expiresAt ? Date.parse(expiresAt) : Number.NaN;
    if (!Number.isFinite(expiryTime) || expiryTime <= Date.now()) {
      this.logout();
      return null;
    }

    return token;
  }

  isAuthenticated(): boolean {
    return this.getToken() !== null;
  }

  getUserRole(): string | null {
    if (!this.isAuthenticated()) {
      return null;
    }
    return this.currentUserSubject.value?.role ?? null;
  }

  private storeAuthentication(response: AuthResponse): void {
    const expiryTime = Date.parse(response.expiresAt);
    const user = normalizeUser(response.user);
    if (
      !response.token ||
      !Number.isFinite(expiryTime) ||
      expiryTime <= Date.now() ||
      !user
    ) {
      throw new Error('The authentication response from the server is invalid.');
    }

    this.sessionGeneration++;
    this.currentUserRequestId++;
    this.currentUserRequest = null;
    sessionStorage.setItem(this.tokenKey, response.token);
    sessionStorage.setItem(this.expiryKey, response.expiresAt);
    this.storeUser(user);
  }

  private storeUser(user: User): void {
    sessionStorage.setItem(this.userKey, JSON.stringify(user));
    this.currentUserSubject.next(user);
  }

  private readStoredUser(): User | null {
    const token = sessionStorage.getItem(this.tokenKey);
    const expiresAt = sessionStorage.getItem(this.expiryKey);
    const expiryTime = expiresAt ? Date.parse(expiresAt) : Number.NaN;
    if (!token || !Number.isFinite(expiryTime) || expiryTime <= Date.now()) {
      this.clearStoredAuthentication();
      return null;
    }

    const storedUser = sessionStorage.getItem(this.userKey);
    if (!storedUser) {
      return null;
    }

    let user: unknown;
    try {
      user = JSON.parse(storedUser);
    } catch {
      sessionStorage.removeItem(this.userKey);
      return null;
    }

    const normalizedUser = normalizeUser(user);
    if (!normalizedUser) {
      sessionStorage.removeItem(this.userKey);
      return null;
    }
    return normalizedUser;
  }

  private clearStoredAuthentication(): void {
    sessionStorage.removeItem(this.tokenKey);
    sessionStorage.removeItem(this.expiryKey);
    sessionStorage.removeItem(this.userKey);
  }
}
