import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import type { HotelPropertyLookup } from '../models/hotel-property.model';

@Injectable({ providedIn: 'root' })
export class HotelLookupService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/property/lookups';

  getPropertyTypes() {
    return this.http.get<HotelPropertyLookup[]>(`${this.baseUrl}/property-types`);
  }

  getCurrencies() {
    return this.http.get<HotelPropertyLookup[]>(`${this.baseUrl}/currencies`);
  }

  getTimeZones() {
    return this.http.get<HotelPropertyLookup[]>(`${this.baseUrl}/time-zones`);
  }

  getPaymentMethods() {
    return this.http.get<HotelPropertyLookup[]>(`${this.baseUrl}/payment-methods`);
  }

  getTaxProfiles() {
    return this.http.get<HotelPropertyLookup[]>(`${this.baseUrl}/tax-profiles`);
  }
}
