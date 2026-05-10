import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  HotelOperationalSettingsListQuery,
  HotelOperationalSettingsPagedResult,
  HotelOperationalSettingsRequest,
  HotelOperationalSettingsRow,
} from '../models/hotel-operational-settings.model';

@Injectable({ providedIn: 'root' })
export class HotelOperationalSettingsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/property/hotel-operational-settings';

  listSettings(query: HotelOperationalSettingsListQuery = {}) {
    let params = new HttpParams()
      .set('page', query.page ?? 1)
      .set('size', query.size ?? 20);

    for (const [key, value] of Object.entries(query)) {
      if (value === undefined || value === null || value === '' || key === 'page' || key === 'size') {
        continue;
      }
      params = params.set(key, String(value));
    }

    return this.http.get<HotelOperationalSettingsPagedResult>(this.baseUrl, { params });
  }

  getSetting(id: string) {
    return this.http.get<HotelOperationalSettingsRow>(`${this.baseUrl}/${id}`);
  }

  createSetting(request: HotelOperationalSettingsRequest) {
    return this.http.post<HotelOperationalSettingsRow>(this.baseUrl, normalizeRequest(request));
  }

  updateSetting(id: string, request: HotelOperationalSettingsRequest) {
    return this.http.put<HotelOperationalSettingsRow>(`${this.baseUrl}/${id}`, normalizeRequest(request));
  }

  deleteSetting(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}

function normalizeRequest(request: HotelOperationalSettingsRequest): HotelOperationalSettingsRequest {
  return {
    ...request,
    defaultCheckInTime: toMinuteTime(request.defaultCheckInTime),
    defaultCheckoutTime: toMinuteTime(request.defaultCheckoutTime),
    maximumBookingNights: emptyNumberToNull(request.maximumBookingNights),
    advanceBookingDays: emptyNumberToNull(request.advanceBookingDays),
  };
}

function toMinuteTime(value: string) {
  return value.length >= 5 ? value.slice(0, 5) : value;
}

function emptyNumberToNull(value: number | null | undefined) {
  return value === undefined || value === null || Number.isNaN(value) ? null : value;
}
