import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map } from 'rxjs/operators';
import { HotelScopePreferenceService } from './hotel-scope-preference.service';
import type {
  BookingSource,
  SourceChannelListQuery,
  SourceChannelLookups,
  SourceChannelPagedResult,
  TravelAgent,
  UpsertBookingSourceRequest,
  UpsertTravelAgentRequest,
} from '../models/source-channel.model';

@Injectable({ providedIn: 'root' })
export class SourceChannelService {
  private readonly http = inject(HttpClient);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly baseUrl = '/api/v1';

  getLookups() {
    return this.http.get<SourceChannelLookups>(`${this.baseUrl}/source-channels/lookups`).pipe(
      map(lookups => ({
        ...lookups,
        hotels: this.hotelScope.filterById(lookups.hotels, hotel => hotel.id),
      }))
    );
  }

  listBookingSources(query: Partial<SourceChannelListQuery> = {}) {
    return this.http.get<SourceChannelPagedResult<BookingSource>>(`${this.baseUrl}/booking-sources`, {
      params: toListParams(query),
    });
  }

  createBookingSource(request: UpsertBookingSourceRequest) {
    return this.http.post<BookingSource>(`${this.baseUrl}/booking-sources`, request);
  }

  updateBookingSource(id: number, request: UpsertBookingSourceRequest) {
    return this.http.put<void>(`${this.baseUrl}/booking-sources/${id}`, request);
  }

  deleteBookingSource(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/booking-sources/${id}`);
  }

  listTravelAgents(hotelId: string, query: Partial<SourceChannelListQuery> = {}) {
    return this.http.get<SourceChannelPagedResult<TravelAgent>>(`${this.baseUrl}/hotels/${hotelId}/travel-agents`, {
      params: toListParams(query),
    });
  }

  createTravelAgent(hotelId: string, request: UpsertTravelAgentRequest) {
    return this.http.post<TravelAgent>(`${this.baseUrl}/hotels/${hotelId}/travel-agents`, request);
  }

  updateTravelAgent(hotelId: string, id: string, request: UpsertTravelAgentRequest) {
    return this.http.put<void>(`${this.baseUrl}/hotels/${hotelId}/travel-agents/${id}`, request);
  }

  deleteTravelAgent(hotelId: string, id: string) {
    return this.http.delete<void>(`${this.baseUrl}/hotels/${hotelId}/travel-agents/${id}`);
  }
}

function toListParams(query: Partial<SourceChannelListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 20);

  if (query.search) params = params.set('search', query.search.trim());
  if (query.status) params = params.set('status', query.status);
  if (query.sourceType) params = params.set('sourceType', query.sourceType);
  if (query.agentType) params = params.set('agentType', query.agentType);
  if (query.sort) params = params.set('sort', query.sort);
  return params;
}
