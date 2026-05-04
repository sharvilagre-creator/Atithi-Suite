import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type { HotelDetail, HotelSearchQuery, HotelSearchResult, HotelSummary } from '../models/hotel.model';
import type { RoomAvailability } from '../models/room.model';
import type { PagedResult } from '../models/api.model';
import type { Review } from '../models/review.model';

@Injectable({ providedIn: 'root' })
export class HotelService {
  private readonly http = inject(HttpClient);

  searchHotels(query: HotelSearchQuery) {
    return this.http.post<HotelSearchResult>('/api/hotels/search', query);
  }

  getHotel(id: string) {
    return this.http.get<HotelDetail>(`/api/hotels/${id}`);
  }

  listHotels(page = 1, pageSize = 20) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<HotelSummary>>('/api/hotels', { params });
  }

  getReviews(hotelId: string, page = 1, pageSize = 10) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<Review>>(`/api/hotels/${hotelId}/reviews`, { params });
  }

  getRoomAvailability(roomTypeId: string, from: string, days = 30) {
    const params = new HttpParams().set('from', from).set('days', days);
    return this.http.get<RoomAvailability[]>(`/api/rooms/${roomTypeId}/availability`, { params });
  }
}
