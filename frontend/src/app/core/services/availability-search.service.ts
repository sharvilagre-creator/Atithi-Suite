import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import type { AvailabilitySearchRequest, AvailabilitySearchResponse } from '../models/availability-search.model';

@Injectable({ providedIn: 'root' })
export class AvailabilitySearchService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/availability';

  search(request: AvailabilitySearchRequest) {
    return this.http.post<AvailabilitySearchResponse>(`${this.baseUrl}/search`, normalizeRequest(request));
  }
}

function normalizeRequest(request: AvailabilitySearchRequest): AvailabilitySearchRequest {
  return {
    ...request,
    children: Number(request.children ?? 0),
    adults: Number(request.adults),
    rooms: Number(request.rooms),
    roomTypeId: request.roomTypeId || null,
    ratePlanId: request.ratePlanId || null,
    promoCode: request.promoCode?.trim() || null,
  };
}
