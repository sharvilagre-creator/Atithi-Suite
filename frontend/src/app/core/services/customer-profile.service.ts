import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import type {
  CustomerLanguageUpdateRequest,
  CustomerNotificationPreferences,
  CustomerProfile,
  CustomerProfileUpdateRequest,
} from '../models/customer-api.model';
import { unwrapCustomerEnvelope } from './customer-booking-api.service';

@Injectable({ providedIn: 'root' })
export class CustomerProfileService {
  private readonly http = inject(HttpClient);
  private readonly customerUrl = '/api/v1/customer';
  private readonly baseUrl = `${this.customerUrl}/profile`;

  getProfile() {
    return this.http.get<CustomerProfile>(this.baseUrl).pipe(map(unwrapCustomerEnvelope));
  }

  updateProfile(request: CustomerProfileUpdateRequest) {
    return this.http.put<CustomerProfile>(this.baseUrl, normalizeProfile(request)).pipe(map(unwrapCustomerEnvelope));
  }

  updateLanguage(request: CustomerLanguageUpdateRequest) {
    return this.http.put<CustomerProfile>(`${this.customerUrl}/language`, {
      preferredLanguageCode: (request.preferredLanguageCode || 'en-IN').trim(),
    }).pipe(map(unwrapCustomerEnvelope));
  }

  notificationPreferences() {
    return this.http.get<CustomerNotificationPreferences>(`${this.customerUrl}/notification-preferences`)
      .pipe(map(unwrapCustomerEnvelope));
  }

  updateNotificationPreferences(request: CustomerNotificationPreferences) {
    return this.http.put<CustomerNotificationPreferences>(`${this.customerUrl}/notification-preferences`, {
      ...request,
      preferredLanguageCode: (request.preferredLanguageCode || 'en-IN').trim(),
    }).pipe(map(unwrapCustomerEnvelope));
  }
}

function normalizeProfile(request: CustomerProfileUpdateRequest): CustomerProfileUpdateRequest {
  return {
    ...request,
    firstName: trimToNull(request.firstName),
    lastName: trimToNull(request.lastName),
    email: trimToNull(request.email),
    mobileNumber: trimToNull(request.mobileNumber),
    preferredCurrency: (request.preferredCurrency || 'INR').trim().toUpperCase(),
    address: request.address
      ? {
          ...request.address,
          addressLine1: trimToNull(request.address.addressLine1),
          addressLine2: trimToNull(request.address.addressLine2),
          city: trimToNull(request.address.city),
          state: trimToNull(request.address.state),
          country: trimToNull(request.address.country),
          postalCode: trimToNull(request.address.postalCode),
        }
      : null,
  };
}

function trimToNull(value: unknown): string | null {
  if (value === undefined || value === null) return null;
  return String(value).trim() || null;
}
