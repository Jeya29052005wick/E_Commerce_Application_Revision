import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { API_BASE_URL } from '../config/api.config';
import { User } from '../models/auth';
import { AuthService } from '../services/auth';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let authService: AuthService;
  const router = {
    url: '/profile',
    navigate: vi.fn().mockResolvedValue(true),
  };
  const user: User = {
    userId: 7,
    fullName: 'Alex Customer',
    email: 'alex@example.com',
    role: 'Customer',
  };

  beforeEach(() => {
    sessionStorage.clear();
    router.navigate.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: Router, useValue: router },
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    authService = TestBed.inject(AuthService);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('attaches the session token to API requests', () => {
    storeSession();

    http.get(`${API_BASE_URL}/products`).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer interceptor-token');
    request.flush([]);
  });

  it('preserves an existing Authorization header', () => {
    storeSession();

    http
      .get(`${API_BASE_URL}/products`, {
        headers: { Authorization: 'Bearer supplied-token' },
      })
      .subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer supplied-token');
    request.flush([]);
  });

  it('does not attach a token when no authenticated session exists', () => {
    http.get(`${API_BASE_URL}/products`).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });

  it('does not attach a saved token to login and registration requests', () => {
    storeSession();

    http.post(`${API_BASE_URL}/auth/login`, {}).subscribe();
    http.post(`${API_BASE_URL}/auth/register`, {}).subscribe();

    const loginRequest = httpMock.expectOne(`${API_BASE_URL}/auth/login`);
    const registrationRequest = httpMock.expectOne(`${API_BASE_URL}/auth/register`);
    expect(loginRequest.request.headers.has('Authorization')).toBe(false);
    expect(registrationRequest.request.headers.has('Authorization')).toBe(false);
    loginRequest.flush({});
    registrationRequest.flush({});
  });

  it('does not send the session token to non-API URLs', () => {
    storeSession();

    http.get('https://example.test/public-data').subscribe();

    const request = httpMock.expectOne('https://example.test/public-data');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });

  it('clears the session and redirects after a 401 response', () => {
    storeSession();

    http.get(`${API_BASE_URL}/profile-data`).subscribe({ error: () => undefined });

    const request = httpMock.expectOne(`${API_BASE_URL}/profile-data`);
    request.flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(authService.isAuthenticated()).toBe(false);
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { returnUrl: '/profile' },
    });
  });

  function storeSession(): void {
    sessionStorage.setItem('ecommerce.auth.token', 'interceptor-token');
    sessionStorage.setItem(
      'ecommerce.auth.expiresAt',
      new Date(Date.now() + 60_000).toISOString(),
    );
    sessionStorage.setItem('ecommerce.auth.user', JSON.stringify(user));
  }
});
