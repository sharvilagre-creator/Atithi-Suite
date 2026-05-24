import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  PaymentGatewayEvent,
  PaymentGatewayApiResponse,
  PaymentGatewayPagedResult,
  PaymentGatewayProvider,
  PaymentGatewayRefund,
  PaymentGatewaySetting,
  PaymentReconcileResponse,
  PaymentSession,
  CreatePaymentGatewayRefundRequest,
  SavePaymentGatewaySettingRequest,
} from '../models/payment-gateway.model';

@Injectable({ providedIn: 'root' })
export class PaymentGatewayService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/admin';

  providers() {
    return this.http.get<PaymentGatewayProvider[]>(`${this.baseUrl}/payment-gateway-providers`);
  }

  settings(hotelId?: string | null) {
    return this.http.get<PaymentGatewaySetting[]>(`${this.baseUrl}/payment-gateway-settings`, {
      params: toParams({ hotelId }),
    });
  }

  saveSetting(request: SavePaymentGatewaySettingRequest) {
    return this.http.post<{ success: boolean; message: string; data: PaymentGatewaySetting }>(
      `${this.baseUrl}/payment-gateway-settings`,
      normalize(request)
    );
  }

  sessions(filter: Record<string, unknown>) {
    return this.http.get<PaymentGatewayPagedResult<PaymentSession>>(`${this.baseUrl}/payment-sessions`, {
      params: toParams(filter),
    });
  }

  reconcile(paymentSessionId: string) {
    return this.http.post<PaymentReconcileResponse>(`${this.baseUrl}/payment-sessions/${paymentSessionId}/reconcile`, {});
  }

  events(filter: Record<string, unknown>) {
    return this.http.get<PaymentGatewayPagedResult<PaymentGatewayEvent>>(`${this.baseUrl}/payment-gateway-events`, {
      params: toParams(filter),
    });
  }

  event(eventId: string) {
    return this.http.get<PaymentGatewayEvent>(`${this.baseUrl}/payment-gateway-events/${eventId}`);
  }

  createRefund(bookingId: string, request: CreatePaymentGatewayRefundRequest) {
    return this.http.post<PaymentGatewayApiResponse<PaymentGatewayRefund>>(
      `${this.baseUrl}/bookings/${bookingId}/payment-gateway-refunds`,
      normalize(request)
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

function normalize<T extends object>(payload: T): T {
  return Object.fromEntries(
    Object.entries(payload).map(([key, value]) => [key, typeof value === 'string' ? value.trim() : value])
  ) as T;
}
