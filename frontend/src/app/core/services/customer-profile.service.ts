import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type { CustomerProfile, CustomerProfileUpdateRequest } from '../models/customer-api.model';

@Injectable({ providedIn: 'root' })
export class CustomerProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/customer/profile';

  getProfile() {
    return this.http.get<CustomerProfile>(this.baseUrl);
  }

  updateProfile(request: CustomerProfileUpdateRequest) {
    return this.http.put<CustomerProfile>(this.baseUrl, normalizeProfile(request));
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
