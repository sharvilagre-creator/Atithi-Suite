import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map } from 'rxjs';
import type { Review, CreateReviewRequest } from '../models/review.model';
import type { PagedResult } from '../models/api.model';
import type { CustomerReview, CustomerReviewSubmitRequest, PublicReviewSummary } from '../models/customer-api.model';
import { unwrapCustomerEnvelope } from './customer-booking-api.service';

@Injectable({ providedIn: 'root' })
export class ReviewService {
  private readonly http = inject(HttpClient);
  private readonly customerUrl = '/api/v1/customer';
  private readonly publicUrl = '/api/v1/public';

  create(request: CreateReviewRequest) {
    return this.http.post<Review>('/api/reviews', request);
  }

  getForHotel(hotelId: string, page = 1, pageSize = 10) {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<PagedResult<Review>>(`/api/hotels/${hotelId}/reviews`, { params });
  }

  submitForBooking(bookingId: string, request: CustomerReviewSubmitRequest) {
    return this.http.post<CustomerReview>(`${this.customerUrl}/bookings/${bookingId}/review`, request)
      .pipe(map(unwrapCustomerEnvelope));
  }

  getForBooking(bookingId: string) {
    return this.http.get<CustomerReview>(`${this.customerUrl}/bookings/${bookingId}/review`)
      .pipe(map(unwrapCustomerEnvelope));
  }

  getApprovedPublic(hotelId: string) {
    return this.http.get<PublicReviewSummary>(`${this.publicUrl}/hotels/${hotelId}/reviews`)
      .pipe(map(unwrapCustomerEnvelope));
  }
}
