import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type { Review, CreateReviewRequest } from '../models/review.model';
import type { PagedResult } from '../models/api.model';

@Injectable({ providedIn: 'root' })
export class ReviewService {
  private readonly http = inject(HttpClient);

  create(request: CreateReviewRequest) {
    return this.http.post<Review>('/api/reviews', request);
  }

  getForHotel(hotelId: string, page = 1, pageSize = 10) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<Review>>(`/api/hotels/${hotelId}/reviews`, { params });
  }
}
