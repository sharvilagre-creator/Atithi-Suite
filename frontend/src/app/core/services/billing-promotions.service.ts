import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  BillingPromotionsListQuery,
  BillingPromotionsLookups,
  BillingPromotionsPagedResult,
  PaymentMethodMaster,
  PromoCodeMaster,
  UpsertPaymentMethodRequest,
  UpsertPromoCodeRequest,
} from '../models/billing-promotions.model';

@Injectable({ providedIn: 'root' })
export class BillingPromotionsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/billing-promotions';

  getLookups() {
    return this.http.get<BillingPromotionsLookups>(`${this.baseUrl}/lookups`);
  }

  listPaymentMethods(query: Partial<BillingPromotionsListQuery> = {}) {
    return this.http.get<BillingPromotionsPagedResult<PaymentMethodMaster>>(`${this.baseUrl}/payment-methods`, {
      params: toListParams(query),
    });
  }

  createPaymentMethod(request: UpsertPaymentMethodRequest) {
    return this.http.post<PaymentMethodMaster>(`${this.baseUrl}/payment-methods`, request);
  }

  updatePaymentMethod(id: number, request: UpsertPaymentMethodRequest) {
    return this.http.put<void>(`${this.baseUrl}/payment-methods/${id}`, request);
  }

  deletePaymentMethod(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/payment-methods/${id}`);
  }

  listPromoCodes(query: Partial<BillingPromotionsListQuery> = {}) {
    return this.http.get<BillingPromotionsPagedResult<PromoCodeMaster>>(`${this.baseUrl}/promo-codes`, {
      params: toListParams(query),
    });
  }

  createPromoCode(request: UpsertPromoCodeRequest) {
    return this.http.post<PromoCodeMaster>(`${this.baseUrl}/promo-codes`, request);
  }

  updatePromoCode(id: string, request: UpsertPromoCodeRequest) {
    return this.http.put<void>(`${this.baseUrl}/promo-codes/${id}`, request);
  }

  deletePromoCode(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/promo-codes/${id}`);
  }
}

function toListParams(query: Partial<BillingPromotionsListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 20);

  if (query.sort) params = params.set('sort', query.sort);
  if (query.search) params = params.set('search', query.search.trim());
  if (query.status) params = params.set('status', query.status);
  if (query.hotelId) params = params.set('hotelId', query.hotelId);
  if (query.discountType) params = params.set('discountType', query.discountType);
  return params;
}
