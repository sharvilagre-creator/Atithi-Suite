import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import type {
  CustomerNotification,
  CustomerPagedResult,
  MobileAppConfig,
  MobileDeviceRegistrationRequest,
  MobileDeviceRegistrationResponse,
  MobileDeviceUnregisterRequest,
  MobileNotificationReadResponse,
  MobileNotificationsQuery,
} from '../models/customer-api.model';
import { customerMobileHeaders, unwrapCustomerEnvelope, type CustomerMobileHeaderInput } from './customer-booking-api.service';

@Injectable({ providedIn: 'root' })
export class CustomerMobileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/mobile';

  appConfig(headers: CustomerMobileHeaderInput = {}) {
    return this.http.get<MobileAppConfig>(`${this.baseUrl}/app-config`, {
      headers: customerMobileHeaders(headers),
    }).pipe(map(unwrapCustomerEnvelope));
  }

  registerDevice(request: MobileDeviceRegistrationRequest, headers: CustomerMobileHeaderInput = {}) {
    const body = normalizeDevice(request);
    return this.http.post<MobileDeviceRegistrationResponse>(`${this.baseUrl}/devices/register`, body, {
      headers: customerMobileHeaders(headers),
    }).pipe(map(unwrapCustomerEnvelope));
  }

  unregisterDevice(request: MobileDeviceUnregisterRequest, headers: CustomerMobileHeaderInput = {}) {
    return this.http.post<void>(`${this.baseUrl}/devices/unregister`, trimPayload(request), {
      headers: customerMobileHeaders(headers),
    });
  }

  notifications(query: MobileNotificationsQuery = {}, headers: CustomerMobileHeaderInput = {}) {
    return this.http.get<CustomerPagedResult<CustomerNotification>>(`${this.baseUrl}/notifications`, {
      headers: customerMobileHeaders(headers),
      params: toParams({
        unreadOnly: query.unreadOnly ?? false,
        page: query.page ?? 1,
        pageSize: query.pageSize ?? 20,
      }),
    }).pipe(map(unwrapCustomerEnvelope));
  }

  markNotificationRead(notificationId: string, headers: CustomerMobileHeaderInput = {}) {
    return this.http.post<MobileNotificationReadResponse>(`${this.baseUrl}/notifications/${notificationId}/read`, {}, {
      headers: customerMobileHeaders(headers),
    }).pipe(map(unwrapCustomerEnvelope));
  }
}

function normalizeDevice(request: MobileDeviceRegistrationRequest): MobileDeviceRegistrationRequest {
  return {
    ...request,
    deviceId: trimToNull(request.deviceId),
    deviceToken: request.deviceToken.trim(),
    platform: request.platform.trim(),
    pushProvider: trimToNull(request.pushProvider),
    deviceName: trimToNull(request.deviceName),
    appVersion: trimToNull(request.appVersion),
    osVersion: trimToNull(request.osVersion),
  };
}

function toParams(source: Record<string, unknown>) {
  let params = new HttpParams();
  Object.entries(source).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, String(value));
    }
  });
  return params;
}

function trimPayload<T extends object>(source: T): T {
  return Object.entries(source as Record<string, unknown>).reduce((acc, [key, value]) => {
    acc[key as keyof T] = (typeof value === 'string' ? trimToNull(value) : value) as T[keyof T];
    return acc;
  }, { ...source });
}

function trimToNull(value: unknown): string | null {
  if (value === undefined || value === null) return null;
  return String(value).trim() || null;
}
