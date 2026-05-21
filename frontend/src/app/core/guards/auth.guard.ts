import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isAuthenticated()) return true;

  const loginRoute = state.url.startsWith('/admin') || state.url.startsWith('/owner')
    ? '/auth/admin-login'
    : '/auth/login';

  return router.createUrlTree([loginRoute], {
    queryParams: { returnUrl: state.url },
  });
};

