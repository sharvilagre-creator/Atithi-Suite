import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map } from 'rxjs/operators';
import { HotelScopePreferenceService } from './hotel-scope-preference.service';
import type {
  CorporateCustomer,
  CustomerType,
  DocumentType,
  GuestCategory,
  GuestCustomerListQuery,
  GuestCustomerLookup,
  GuestCustomerPagedResult,
  GuestType,
  UpsertCorporateCustomerRequest,
  UpsertCustomerTypeRequest,
  UpsertDocumentTypeRequest,
  UpsertGuestCategoryRequest,
  UpsertGuestTypeRequest,
} from '../models/guest-customer.model';

@Injectable({ providedIn: 'root' })
export class GuestCustomerService {
  private readonly http = inject(HttpClient);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly baseUrl = '/api/v1/guest-customer';

  listHotels() {
    return this.http.get<GuestCustomerLookup[]>(`${this.baseUrl}/lookups/hotels`).pipe(
      map(hotels => this.hotelScope.filterById(hotels, hotel => hotel.id))
    );
  }

  listRatePlans(hotelId?: string) {
    return this.http.get<GuestCustomerLookup[]>(`${this.baseUrl}/lookups/rate-plans`, {
      params: optionalParam('hotelId', hotelId),
    });
  }

  listCustomerTypes(query: Partial<GuestCustomerListQuery> = {}) {
    return this.http.get<GuestCustomerPagedResult<CustomerType>>(`${this.baseUrl}/customer-types`, { params: toListParams(query) });
  }

  createCustomerType(request: UpsertCustomerTypeRequest) {
    return this.http.post<CustomerType>(`${this.baseUrl}/customer-types`, request);
  }

  updateCustomerType(id: number, request: UpsertCustomerTypeRequest) {
    return this.http.put<void>(`${this.baseUrl}/customer-types/${id}`, request);
  }

  deleteCustomerType(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/customer-types/${id}`);
  }

  listGuestTypes(query: Partial<GuestCustomerListQuery> = {}) {
    return this.http.get<GuestCustomerPagedResult<GuestType>>(`${this.baseUrl}/guest-types`, { params: toListParams(query) });
  }

  createGuestType(request: UpsertGuestTypeRequest) {
    return this.http.post<GuestType>(`${this.baseUrl}/guest-types`, request);
  }

  updateGuestType(id: number, request: UpsertGuestTypeRequest) {
    return this.http.put<void>(`${this.baseUrl}/guest-types/${id}`, request);
  }

  deleteGuestType(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/guest-types/${id}`);
  }

  listGuestCategories(query: Partial<GuestCustomerListQuery> = {}) {
    return this.http.get<GuestCustomerPagedResult<GuestCategory>>(`${this.baseUrl}/guest-categories`, {
      params: toListParams(query),
    });
  }

  createGuestCategory(request: UpsertGuestCategoryRequest) {
    return this.http.post<GuestCategory>(`${this.baseUrl}/guest-categories`, request);
  }

  updateGuestCategory(id: number, request: UpsertGuestCategoryRequest) {
    return this.http.put<void>(`${this.baseUrl}/guest-categories/${id}`, request);
  }

  deleteGuestCategory(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/guest-categories/${id}`);
  }

  listDocumentTypes(query: Partial<GuestCustomerListQuery> = {}) {
    return this.http.get<GuestCustomerPagedResult<DocumentType>>(`${this.baseUrl}/document-types`, { params: toListParams(query) });
  }

  createDocumentType(request: UpsertDocumentTypeRequest) {
    return this.http.post<DocumentType>(`${this.baseUrl}/document-types`, request);
  }

  updateDocumentType(id: number, request: UpsertDocumentTypeRequest) {
    return this.http.put<void>(`${this.baseUrl}/document-types/${id}`, request);
  }

  deleteDocumentType(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/document-types/${id}`);
  }

  listCorporateCustomers(query: Partial<GuestCustomerListQuery> = {}) {
    return this.http.get<GuestCustomerPagedResult<CorporateCustomer>>(`${this.baseUrl}/corporate-customers`, {
      params: toListParams(query),
    });
  }

  createCorporateCustomer(request: UpsertCorporateCustomerRequest) {
    return this.http.post<CorporateCustomer>(`${this.baseUrl}/corporate-customers`, request);
  }

  updateCorporateCustomer(id: string, request: UpsertCorporateCustomerRequest) {
    return this.http.put<void>(`${this.baseUrl}/corporate-customers/${id}`, request);
  }

  deleteCorporateCustomer(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/corporate-customers/${id}`);
  }
}

function optionalParam(name: string, value?: string) {
  return value ? new HttpParams().set(name, value) : new HttpParams();
}

function toListParams(query: Partial<GuestCustomerListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 20);

  if (query.search) params = params.set('search', query.search.trim());
  if (query.status) params = params.set('status', query.status);
  if (query.hotelId) params = params.set('hotelId', query.hotelId);
  if (query.companyName) params = params.set('companyName', query.companyName.trim());
  if (query.corporateCode) params = params.set('corporateCode', query.corporateCode.trim());
  if (query.contractRatePlanId) params = params.set('contractRatePlanId', query.contractRatePlanId);
  return params;
}
