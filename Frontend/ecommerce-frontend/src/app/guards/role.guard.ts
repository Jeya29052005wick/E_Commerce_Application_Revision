import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth';

export const roleGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url },
    });
  }

  const requiredRole = route.data['role'];
  const userRole = authService.getUserRole();
  if (
    typeof requiredRole === 'string' &&
    userRole?.toLowerCase() === requiredRole.toLowerCase()
  ) {
    return true;
  }

  return router.createUrlTree(['/profile']);
};
