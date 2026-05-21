import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  BookingPaymentDueFilter,
  BookingPaymentDueListResponse,
  BookingPaymentsResponse,
  CollectPaymentRequest,
  CollectPaymentResponse,
  PaymentActionResponse,
  PaymentHistoryFilter,
  PaymentHistoryResponse,
  PaymentReceipt,
  PaymentSummary,
  ProcessRefundRequest,
  ProcessRefundResponse,
  RefundDueFilter,
  RefundDueListResponse,
} from '../models/booking-payment.model';

@Injectable({ providedIn: 'root' })
export class BookingPaymentService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  summary(bookingId: string) {
    return this.http.get<PaymentSummary>(`${this.baseUrl}/bookings/${bookingId}/payment-summary`);
  }

  bookingPayments(bookingId: string) {
    return this.http.get<BookingPaymentsResponse>(`${this.baseUrl}/bookings/${bookingId}/payments`);
  }

  collectPayment(bookingId: string, request: CollectPaymentRequest) {
    return this.http.post<PaymentActionResponse<CollectPaymentResponse>>(
      `${this.baseUrl}/bookings/${bookingId}/payments`,
      normalizePayload(request)
    );
  }

  receipt(paymentId: string) {
    return this.http.get<PaymentReceipt>(`${this.baseUrl}/payments/${paymentId}/receipt`);
  }

  bookingsDue(hotelId: string, filter: Partial<BookingPaymentDueFilter>) {
    return this.http.get<BookingPaymentDueListResponse>(`${this.baseUrl}/hotels/${hotelId}/payments/bookings-due`, {
      params: toParams(filter),
    });
  }

  paymentHistory(hotelId: string, filter: Partial<PaymentHistoryFilter>) {
    return this.http.get<PaymentHistoryResponse>(`${this.baseUrl}/hotels/${hotelId}/payments`, {
      params: toParams(filter),
    });
  }

  refundsDue(hotelId: string, filter: Partial<RefundDueFilter>) {
    return this.http.get<RefundDueListResponse>(`${this.baseUrl}/hotels/${hotelId}/refunds/due`, {
      params: toParams(filter),
    });
  }

  processRefund(bookingId: string, request: ProcessRefundRequest) {
    return this.http.post<PaymentActionResponse<ProcessRefundResponse>>(
      `${this.baseUrl}/bookings/${bookingId}/refunds`,
      normalizePayload(request)
    );
  }
}

function toParams(filter: Record<string, unknown>) {
  let params = new HttpParams();
  Object.entries(filter).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, `${value}`.trim());
    }
  });
  return params;
}

function normalizePayload<T extends object>(payload: T): T {
  return Object.entries(payload).reduce((result, [key, value]) => {
    result[key as keyof T] = typeof value === 'string' ? value.trim() as T[keyof T] : value as T[keyof T];
    return result;
  }, { ...payload });
}
