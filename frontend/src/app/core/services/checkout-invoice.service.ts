import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  CheckoutApiResponse,
  CheckoutConfirmation,
  CheckoutReadiness,
  ConfirmCheckoutRequest,
  DepartureListQuery,
  DepartureListResponse,
  InvoiceBillingRequest,
  InvoiceDetail,
  InvoiceListQuery,
  InvoiceListResponse,
  InvoicePreviewResponse,
} from '../models/checkout-invoice.model';

@Injectable({ providedIn: 'root' })
export class CheckoutInvoiceService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  departures(hotelId: string, query: DepartureListQuery = {}) {
    return this.http.get<DepartureListResponse>(`${this.baseUrl}/hotels/${hotelId}/departures`, {
      params: toParams(query),
    });
  }

  readiness(bookingId: string) {
    return this.http.get<CheckoutReadiness>(`${this.baseUrl}/bookings/${bookingId}/checkout-readiness`);
  }

  invoicePreview(bookingId: string, request: InvoiceBillingRequest) {
    return this.http.post<InvoicePreviewResponse>(
      `${this.baseUrl}/bookings/${bookingId}/invoice-preview`,
      normalizePayload(request)
    );
  }

  confirmCheckout(bookingId: string, request: ConfirmCheckoutRequest) {
    return this.http.post<CheckoutApiResponse<CheckoutConfirmation>>(
      `${this.baseUrl}/bookings/${bookingId}/checkout`,
      normalizePayload(request)
    );
  }

  invoice(invoiceId: string) {
    return this.http.get<InvoiceDetail>(`${this.baseUrl}/invoices/${invoiceId}`);
  }

  invoices(hotelId: string, query: InvoiceListQuery = {}) {
    return this.http.get<InvoiceListResponse>(`${this.baseUrl}/hotels/${hotelId}/invoices`, {
      params: toParams(query),
    });
  }
}

function toParams(filter: object) {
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
