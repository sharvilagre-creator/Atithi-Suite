import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

export const roleGuard = (requiredRole: 'Owner' | 'Admin'): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    const router = inject(Router);

    if (auth.currentUser()?.role === requiredRole) return true;

    return router.createUrlTree(['/']);
  };
