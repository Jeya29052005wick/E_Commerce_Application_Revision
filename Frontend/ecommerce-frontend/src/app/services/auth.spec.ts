import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import { AuthResponse, User } from '../models/auth';
import { AuthService } from './auth';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  const user: User = {
    userId: 7,
    fullName: 'Alex Customer',
    email: 'alex@example.com',
    phoneNumber: '555-0101',
    role: 'Customer',
  };
  const response: AuthResponse = {
    token: 'test-jwt-token',
    tokenType: 'Bearer',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    user,
  };

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('registers with the public registration endpoint without assigning a role', () => {
    const requestBody = {
      fullName: 'Alex Customer',
      email: 'alex@example.com',
      password: 'StrongPass1!',
      confirmPassword: 'StrongPass1!',
    };

    service.register(requestBody).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/auth/register`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(requestBody);
    expect(Object.prototype.hasOwnProperty.call(request.request.body, 'role')).toBe(false);
    request.flush(null);
  });

  it('stores the login token and authenticated user for the session', () => {
    service.login({ email: user.email, password: 'StrongPass1!' }).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/auth/login`);
    expect(request.request.method).toBe('POST');
    request.flush(response);

    expect(service.getToken()).toBe(response.token);
    expect(service.isAuthenticated()).toBe(true);
    expect(service.getUserRole()).toBe('Customer');
    expect(sessionStorage.getItem('ecommerce.auth.user')).toBe(JSON.stringify(user));
  });

  it('fetches and stores the current user while sharing an in-flight request', () => {
    const receivedUsers: User[] = [];
    service.getCurrentUser().subscribe((currentUser) => receivedUsers.push(currentUser));
    service.getCurrentUser().subscribe((currentUser) => receivedUsers.push(currentUser));

    const request = httpMock.expectOne(`${API_BASE_URL}/auth/me`);
    expect(request.request.method).toBe('GET');
    request.flush(user);

    expect(receivedUsers).toEqual([user, user]);
    expect(sessionStorage.getItem('ecommerce.auth.user')).toBe(JSON.stringify(user));
  });

  it('clears expired authentication data when reading the token', () => {
    sessionStorage.setItem('ecommerce.auth.token', 'expired-token');
    sessionStorage.setItem('ecommerce.auth.expiresAt', new Date(Date.now() - 60_000).toISOString());
    sessionStorage.setItem('ecommerce.auth.user', JSON.stringify(user));

    expect(service.getToken()).toBeNull();
    expect(service.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem('ecommerce.auth.user')).toBeNull();
  });

  it('clears all session authentication data on logout', () => {
    sessionStorage.setItem('ecommerce.auth.token', response.token);
    sessionStorage.setItem('ecommerce.auth.expiresAt', response.expiresAt);
    sessionStorage.setItem('ecommerce.auth.user', JSON.stringify(user));

    service.logout();

    expect(service.getToken()).toBeNull();
    expect(sessionStorage.getItem('ecommerce.auth.token')).toBeNull();
    expect(sessionStorage.getItem('ecommerce.auth.expiresAt')).toBeNull();
    expect(sessionStorage.getItem('ecommerce.auth.user')).toBeNull();
  });
});
