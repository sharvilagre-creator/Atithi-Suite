import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { BehaviorSubject, throwError } from 'rxjs';
import { catchError, filter, switchMap, take } from 'rxjs/operators';
import { AuthService } from '../auth/auth.service';
import { Router } from '@angular/router';

const isRefreshing$ = new BehaviorSubject<boolean>(false);
const SKIP_REFRESH_URLS = [
  '/api/auth/login',
  '/api/auth/register',
  '/api/auth/refresh',
  '/api/v1/auth/staff/login',
  '/api/v1/auth/staff/refresh',
  '/api/v1/auth/staff/logout',
  '/api/v1/auth/staff/forgot-password',
  '/api/v1/auth/staff/reset-password',
  '/api/v1/customer/auth/request-otp',
  '/api/v1/customer/auth/verify-otp',
  '/api/v1/customer/auth/refresh',
  '/api/v1/customer/auth/logout',
];

export const refreshInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((err: unknown) => {
      if (
        !(err instanceof HttpErrorResponse) ||
        err.status !== 401 ||
        SKIP_REFRESH_URLS.some(url => req.url.includes(url))
      ) {
        return throwError(() => err);
      }

      if (isRefreshing$.getValue()) {
        return isRefreshing$.pipe(
          filter(v => !v),
          take(1),
          switchMap(() => {
            const token = auth.accessToken();
            return next(
              token
                ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
                : req
            );
          })
        );
      }

      isRefreshing$.next(true);

      return auth.refresh().pipe(
        switchMap(() => {
          isRefreshing$.next(false);
          const token = auth.accessToken();
          return next(
            token
              ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
              : req
          );
        }),
        catchError(refreshErr => {
          isRefreshing$.next(false);
          auth.clearSession();
          const loginRoute = router.url.startsWith('/admin') || router.url.startsWith('/owner')
            ? '/auth/admin-login'
            : '/auth/login';
          router.navigate([loginRoute], {
            queryParams: { returnUrl: router.url, sessionExpired: '1' },
          });
          return throwError(() => refreshErr);
        })
      );
    })
  );
};
