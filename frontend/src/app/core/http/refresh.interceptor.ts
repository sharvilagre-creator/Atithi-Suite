import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { BehaviorSubject, throwError } from 'rxjs';
import { catchError, filter, switchMap, take } from 'rxjs/operators';
import { AuthService } from '../auth/auth.service';
import { Router } from '@angular/router';

const isRefreshing$ = new BehaviorSubject<boolean>(false);

export const refreshInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((err: unknown) => {
      if (
        !(err instanceof HttpErrorResponse) ||
        err.status !== 401 ||
        req.url.includes('/api/auth/refresh')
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
          auth.currentUser.set(null);
          router.navigate(['/auth/login'], {
            queryParams: { returnUrl: router.url },
          });
          return throwError(() => refreshErr);
        })
      );
    })
  );
};
