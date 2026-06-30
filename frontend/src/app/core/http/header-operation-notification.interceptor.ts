import {
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpResponse,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { throwError } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import { HeaderOperationNotificationService } from '../../shared/components/header-operation-notification.service';

export const SUPPRESS_HEADER_OPERATION_NOTIFICATION = new HttpContextToken<boolean>(() => false);

const OPERATION_METHODS = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);
const SKIP_URL_PARTS = [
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

export const headerOperationNotificationInterceptor: HttpInterceptorFn = (request, next) => {
  const notifications = inject(HeaderOperationNotificationService);
  const router = inject(Router);
  const shouldNotify = shouldNotifyForRequest(request.method, request.url, router.url)
    && !request.context.get(SUPPRESS_HEADER_OPERATION_NOTIFICATION);

  if (!shouldNotify) {
    return next(request);
  }

  return next(request).pipe(
    tap(event => {
      if (!(event instanceof HttpResponse)) {
        return;
      }

      showResponseNotification(event, notifications);
    }),
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) {
        notifications.error(errorMessage(error));
      }

      return throwError(() => error);
    })
  );
};

function shouldNotifyForRequest(method: string, url: string, currentRoute: string) {
  return isPmsRoute(currentRoute)
    && OPERATION_METHODS.has(method.toUpperCase())
    && isApiUrl(url)
    && !SKIP_URL_PARTS.some(skipUrl => url.includes(skipUrl));
}

function showResponseNotification(
  response: HttpResponse<unknown>,
  notifications: HeaderOperationNotificationService
) {
  if (hasExplicitFailure(response.body)) {
    notifications.error(responseMessage(response.body) || 'Error');
    return;
  }

  notifications.success(responseMessage(response.body) || 'Success');
}

function errorMessage(error: unknown) {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Error';
  }

  if (error.status === 0) {
    return 'Error';
  }

  const payload = parsePayload(error.error);
  return validationMessage(payload)
    || responseMessage(payload)
    || 'Error';
}

function responseMessage(payload: unknown): string {
  const normalized = parsePayload(payload);

  if (typeof normalized === 'string') {
    return normalized.trim();
  }

  if (!isRecord(normalized)) {
    return '';
  }

  const message = textValue(normalized['message']);
  if (message) {
    return message;
  }

  const data = normalized['data'];
  if (isRecord(data)) {
    return textValue(data['message']);
  }

  return '';
}

function validationMessage(payload: unknown): string {
  const normalized = parsePayload(payload);
  if (!isRecord(normalized)) {
    return '';
  }

  const errors = normalized['errors'];
  if (Array.isArray(errors)) {
    return errors.map(textValue).find(Boolean) || '';
  }

  if (!isRecord(errors)) {
    return '';
  }

  for (const messages of Object.values(errors)) {
    if (Array.isArray(messages)) {
      const message = messages.map(textValue).find(Boolean);
      if (message) {
        return message;
      }
    }

    const message = textValue(messages);
    if (message) {
      return message;
    }
  }

  return '';
}

function hasExplicitFailure(payload: unknown) {
  const normalized = parsePayload(payload);
  return isRecord(normalized) && normalized['success'] === false;
}

function parsePayload(payload: unknown): unknown {
  if (typeof payload !== 'string') {
    return payload;
  }

  const trimmed = payload.trim();
  if (!trimmed || !/^[{[]/.test(trimmed)) {
    return trimmed;
  }

  try {
    return JSON.parse(trimmed) as unknown;
  } catch {
    return trimmed;
  }
}

function textValue(value: unknown) {
  return typeof value === 'string' ? value.trim() : '';
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function isPmsRoute(route: string) {
  return route.startsWith('/admin') || route.startsWith('/owner');
}

function isApiUrl(url: string) {
  return url.startsWith('/api/') || url.includes('/api/');
}
