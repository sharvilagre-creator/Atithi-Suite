import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map } from 'rxjs/operators';
import { HotelScopePreferenceService } from './hotel-scope-preference.service';
import type {
  CreateHotelWizardRequest,
  CreateHotelWizardResponse,
  HotelPropertyLookup,
  HotelPropertyListQuery,
  HotelPropertyPagedResult,
} from '../models/hotel-property.model';

@Injectable({ providedIn: 'root' })
export class HotelPropertyService {
  private readonly http = inject(HttpClient);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly baseUrl = '/api/v1/property/hotels';

  listHotels(query: HotelPropertyListQuery = {}) {
    let params = new HttpParams()
      .set('page', query.page ?? 1)
      .set('size', query.size ?? 20);

    for (const [key, value] of Object.entries(query)) {
      if (value === undefined || value === null || value === '' || key === 'page' || key === 'size') {
        continue;
      }
      params = params.set(key, String(value));
    }

    return this.http.get<HotelPropertyPagedResult>(this.baseUrl, { params }).pipe(
      map(result => {
        const items = this.hotelScope.filterById(result.items, hotel => hotel.hotelId);
        return items.length === result.items.length
          ? result
          : { ...result, items, totalCount: items.length };
      })
    );
  }

  createHotel(request: CreateHotelWizardRequest) {
    return this.http.post<CreateHotelWizardResponse>(this.baseUrl, request);
  }

  getHotel(hotelId: string) {
    return this.http.get<CreateHotelWizardRequest>(`${this.baseUrl}/${hotelId}`);
  }

  updateHotel(hotelId: string, request: CreateHotelWizardRequest) {
    return this.http.put<CreateHotelWizardResponse>(`${this.baseUrl}/${hotelId}`, request);
  }

  activateHotel(hotelId: string) {
    return this.http.post<void>(`${this.baseUrl}/${hotelId}/activate`, {});
  }

  inactivateHotel(hotelId: string) {
    return this.http.post<void>(`${this.baseUrl}/${hotelId}/inactivate`, {});
  }

  setDefaultHotel(hotelId: string) {
    return this.http.post<void>(`${this.baseUrl}/${hotelId}/set-default`, {});
  }

  deleteHotel(hotelId: string) {
    return this.http.delete<void>(`${this.baseUrl}/${hotelId}`);
  }

  listCancellationPolicies() {
    return this.http.get<HotelPropertyLookup[]>('/api/v1/property/lookups/cancellation-policies');
  }
}
