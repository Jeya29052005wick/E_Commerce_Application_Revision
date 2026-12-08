import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { AuthService } from '../services/auth';

const apiBaseUrl = API_BASE_URL.replace(/\/+$/, '');

function isApiRequest(url: string): boolean {
  return (
    url === apiBaseUrl ||
    url.startsWith(`${apiBaseUrl}/`) ||
    url.startsWith(`${apiBaseUrl}?`)
  );
}

function isPublicAuthRequest(url: string): boolean {
  const queryIndex = url.indexOf('?');
  const requestPath = queryIndex < 0 ? url : url.slice(0, queryIndex);
  return (
    requestPath === `${apiBaseUrl}/auth/login` ||
    requestPath === `${apiBaseUrl}/auth/register`
  );
}

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const isApi = isApiRequest(request.url);
  const token = isApi && !isPublicAuthRequest(request.url) ? authService.getToken() : null;
  const authenticatedRequest =
    token && !request.headers.has('Authorization')
      ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : request;

  return next(authenticatedRequest).pipe(
    catchError((error: unknown) => {
      if (isApi && error instanceof HttpErrorResponse && error.status === 401) {
        authService.logout();
        const currentPath = router.url.split('?')[0];
        if (currentPath !== '/login' && currentPath !== '/register') {
          void router.navigate(['/login'], {
            queryParams: { returnUrl: router.url },
          });
        }
      }
      return throwError(() => error);
    }),
  );
};
