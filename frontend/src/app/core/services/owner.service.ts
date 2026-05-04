import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type { HotelSummary, HotelDetail, CreateHotelRequest, UpdateHotelRequest } from '../models/hotel.model';
import type { RoomType, CreateRoomTypeRequest, BlockDatesRequest } from '../models/room.model';
import type { BookingSummary } from '../models/booking.model';
import type { PagedResult } from '../models/api.model';

export interface OwnerHotelStats {
  hotelId: string;
  name: string;
  totalBookings: number;
  totalRevenue: number;
  occupancyLast30Days: number;
}

@Injectable({ providedIn: 'root' })
export class OwnerService {
  private readonly http = inject(HttpClient);

  createHotel(request: CreateHotelRequest) {
    return this.http.post<HotelDetail>('/api/hotels', request);
  }

  updateHotel(id: string, request: UpdateHotelRequest) {
    return this.http.put<HotelDetail>(`/api/hotels/${id}`, request);
  }

  deleteHotel(id: string) {
    return this.http.delete<void>(`/api/hotels/${id}`);
  }

  getMyHotels(page = 1, pageSize = 20) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<HotelSummary>>('/api/hotels', { params });
  }

  getDashboard() {
    return this.http.get<OwnerHotelStats[]>('/api/dashboard/owner');
  }

  createRoomType(hotelId: string, request: CreateRoomTypeRequest) {
    return this.http.post<RoomType>(`/api/hotels/${hotelId}/room-types`, request);
  }

  blockDates(roomTypeId: string, request: BlockDatesRequest) {
    return this.http.post<void>(`/api/rooms/${roomTypeId}/block`, request);
  }

  getHotelBookings(hotelId: string, params?: Record<string, string>) {
    let httpParams = new HttpParams();
    if (params) {
      Object.entries(params).forEach(([k, v]) => (httpParams = httpParams.set(k, v)));
    }
    return this.http.get<PagedResult<BookingSummary>>(`/api/hotels/${hotelId}/bookings`, {
      params: httpParams,
    });
  }
}
