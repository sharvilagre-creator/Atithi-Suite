import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class HotelMediaService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/property/hotels';

  listMedia(hotelId: string) {
    return this.http.get<unknown[]>(`${this.baseUrl}/${hotelId}/media`);
  }

  uploadMedia(hotelId: string, formData: FormData) {
    return this.http.post<unknown>(`${this.baseUrl}/${hotelId}/media`, formData);
  }
}
