import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const portalGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const user = auth.user();

  if (!user) {
    return router.createUrlTree(['/login']);
  }

  if (route.paramMap.get('role') !== user.role) {
    return router.createUrlTree(['/portal', user.role, 'dashboard']);
  }

  return true;
};
