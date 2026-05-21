import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

const SKIP_URLS = [
  '/api/auth/login',
  '/api/auth/register',
  '/api/auth/refresh',
  '/api/v1/auth/staff/login',
  '/api/v1/auth/staff/refresh',
  '/api/v1/auth/staff/forgot-password',
  '/api/v1/auth/staff/reset-password',
  '/api/v1/customer/auth/request-otp',
  '/api/v1/customer/auth/verify-otp',
  '/api/v1/customer/auth/refresh',
];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).accessToken();

  if (!token || SKIP_URLS.some(url => req.url.includes(url))) {
    return next(req);
  }

  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
