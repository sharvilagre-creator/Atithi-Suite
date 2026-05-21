import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

export const permissionGuard = (permissions: string | readonly string[]): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    const router = inject(Router);

    if (auth.hasAnyPermission(permissions)) return true;

    return router.createUrlTree([auth.defaultAuthenticatedUrl()]);
  };
