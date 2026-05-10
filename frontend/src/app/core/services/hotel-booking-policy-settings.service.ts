import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  HotelBookingPolicySettingsListQuery,
  HotelBookingPolicySettingsPagedResult,
  HotelBookingPolicySettingsRequest,
  HotelBookingPolicySettingsRow,
} from '../models/hotel-booking-policy-settings.model';

@Injectable({ providedIn: 'root' })
export class HotelBookingPolicySettingsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/property/hotel-booking-policy-settings';

  listSettings(query: HotelBookingPolicySettingsListQuery = {}) {
    let params = new HttpParams()
      .set('page', query.page ?? 1)
      .set('size', query.size ?? 20);

    for (const [key, value] of Object.entries(query)) {
      if (value === undefined || value === null || value === '' || key === 'page' || key === 'size') {
        continue;
      }
      params = params.set(key, String(value));
    }

    return this.http.get<HotelBookingPolicySettingsPagedResult>(this.baseUrl, { params });
  }

  getSetting(id: string) {
    return this.http.get<HotelBookingPolicySettingsRow>(`${this.baseUrl}/${id}`);
  }

  createSetting(request: HotelBookingPolicySettingsRequest) {
    return this.http.post<HotelBookingPolicySettingsRow>(this.baseUrl, normalizeRequest(request));
  }

  updateSetting(id: string, request: HotelBookingPolicySettingsRequest) {
    return this.http.put<HotelBookingPolicySettingsRow>(`${this.baseUrl}/${id}`, normalizeRequest(request));
  }

  deleteSetting(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}

function normalizeRequest(request: HotelBookingPolicySettingsRequest): HotelBookingPolicySettingsRequest {
  return {
    ...request,
    childAgeLimit: request.childrenAllowed ? emptyNumberToNull(request.childAgeLimit) : null,
    defaultCancellationPolicyId: emptyNumberToNull(request.defaultCancellationPolicyId),
    defaultNoShowPolicyId: emptyNumberToNull(request.defaultNoShowPolicyId),
    termsAndConditions: emptyTextToNull(request.termsAndConditions),
    privacyPolicyText: emptyTextToNull(request.privacyPolicyText),
  };
}

function emptyNumberToNull(value: number | null | undefined) {
  return value === undefined || value === null || Number.isNaN(value) ? null : value;
}

function emptyTextToNull(value: string | null | undefined) {
  const text = value?.trim();
  return text ? text : null;
}
