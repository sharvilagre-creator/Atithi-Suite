import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  ChargeTypeListResponse,
  FolioStatement,
  GuestFolioApiResponse,
  GuestFolioDetail,
  GuestFolioListFilter,
  GuestFolioListResponse,
  PostFolioChargeRequest,
  PostFolioChargeResponse,
  UpsertChargeTypeRequest,
  VoidFolioChargeRequest,
  VoidFolioChargeResponse,
  ChargeType,
} from '../models/guest-folio.model';

@Injectable({ providedIn: 'root' })
export class GuestFolioService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  chargeTypes(hotelId: string, filter: Record<string, unknown> = {}) {
    return this.http.get<ChargeTypeListResponse>(`${this.baseUrl}/hotels/${hotelId}/charge-types`, {
      params: toParams(filter),
    });
  }

  createChargeType(hotelId: string, request: UpsertChargeTypeRequest) {
    return this.http.post<GuestFolioApiResponse<ChargeType>>(
      `${this.baseUrl}/hotels/${hotelId}/charge-types`,
      normalizePayload(request)
    );
  }

  updateChargeType(chargeTypeId: number, request: UpsertChargeTypeRequest) {
    return this.http.put<GuestFolioApiResponse<ChargeType>>(
      `${this.baseUrl}/charge-types/${chargeTypeId}`,
      normalizePayload(request)
    );
  }

  deactivateChargeType(chargeTypeId: number) {
    return this.http.delete<GuestFolioApiResponse<{ chargeTypeId: number }>>(
      `${this.baseUrl}/charge-types/${chargeTypeId}`
    );
  }

  folios(hotelId: string, filter: Partial<GuestFolioListFilter>) {
    return this.http.get<GuestFolioListResponse>(`${this.baseUrl}/hotels/${hotelId}/folios`, {
      params: toParams(filter),
    });
  }

  folio(bookingId: string) {
    return this.http.get<GuestFolioDetail>(`${this.baseUrl}/bookings/${bookingId}/folio`);
  }

  postCharge(folioId: string, request: PostFolioChargeRequest) {
    return this.http.post<GuestFolioApiResponse<PostFolioChargeResponse>>(
      `${this.baseUrl}/folios/${folioId}/charges`,
      normalizePayload(request)
    );
  }

  voidCharge(chargeId: string, request: VoidFolioChargeRequest) {
    return this.http.post<GuestFolioApiResponse<VoidFolioChargeResponse>>(
      `${this.baseUrl}/folio-charges/${chargeId}/void`,
      normalizePayload(request)
    );
  }

  statement(bookingId: string) {
    return this.http.get<FolioStatement>(`${this.baseUrl}/bookings/${bookingId}/folio/statement`);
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
