import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map } from 'rxjs/operators';
import { HotelScopePreferenceService } from './hotel-scope-preference.service';
import { normalizeMojibakePayload } from '../text/mojibake.util';
import type {
  CancellationPolicy,
  MealPlan,
  RateInventoryListQuery,
  RateInventoryLookup,
  RateInventoryPagedResult,
  RatePlan,
  RoomInventory,
  RoomRateCalendar,
  TaxProfile,
  UpsertCancellationPolicyRequest,
  UpsertMealPlanRequest,
  UpsertRatePlanRequest,
  UpsertRoomInventoryRequest,
  UpsertRoomRateCalendarRequest,
  UpsertTaxProfileRequest,
} from '../models/rate-inventory.model';

@Injectable({ providedIn: 'root' })
export class RateInventoryService {
  private readonly http = inject(HttpClient);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly baseUrl = '/api/v1/rate-inventory';

  listHotels() {
    return this.http.get<RateInventoryLookup[]>(`${this.baseUrl}/lookups/hotels`).pipe(
      map(normalizeMojibakePayload),
      map(hotels => this.hotelScope.filterById(hotels, hotel => hotel.id))
    );
  }

  listRoomTypeLookups(hotelId?: string) {
    return this.http
      .get<RateInventoryLookup[]>(`${this.baseUrl}/lookups/room-types`, { params: optionalParam('hotelId', hotelId) })
      .pipe(map(normalizeMojibakePayload));
  }

  listRatePlanLookups(hotelId?: string) {
    return this.http
      .get<RateInventoryLookup[]>(`${this.baseUrl}/lookups/rate-plans`, { params: optionalParam('hotelId', hotelId) })
      .pipe(map(normalizeMojibakePayload));
  }

  listMealPlanLookups() {
    return this.http.get<RateInventoryLookup[]>(`${this.baseUrl}/lookups/meal-plans`).pipe(map(normalizeMojibakePayload));
  }

  listCancellationPolicyLookups(policyType?: string) {
    return this.http
      .get<RateInventoryLookup[]>(`${this.baseUrl}/lookups/cancellation-policies`, {
        params: optionalParam('policyType', policyType),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  listMealPlans(query: Partial<RateInventoryListQuery> = {}) {
    return this.http
      .get<RateInventoryPagedResult<MealPlan>>(`${this.baseUrl}/meal-plans`, { params: toListParams(query) })
      .pipe(map(normalizeMojibakePayload));
  }

  createMealPlan(request: UpsertMealPlanRequest) {
    return this.http.post<MealPlan>(`${this.baseUrl}/meal-plans`, request).pipe(map(normalizeMojibakePayload));
  }

  updateMealPlan(id: number, request: UpsertMealPlanRequest) {
    return this.http.put<void>(`${this.baseUrl}/meal-plans/${id}`, request);
  }

  deleteMealPlan(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/meal-plans/${id}`);
  }

  listCancellationPolicies(query: Partial<RateInventoryListQuery> = {}) {
    return this.http
      .get<RateInventoryPagedResult<CancellationPolicy>>(`${this.baseUrl}/cancellation-policies`, {
        params: toListParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  createCancellationPolicy(request: UpsertCancellationPolicyRequest) {
    return this.http.post<CancellationPolicy>(`${this.baseUrl}/cancellation-policies`, request).pipe(map(normalizeMojibakePayload));
  }

  updateCancellationPolicy(id: number, request: UpsertCancellationPolicyRequest) {
    return this.http.put<void>(`${this.baseUrl}/cancellation-policies/${id}`, request);
  }

  deleteCancellationPolicy(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/cancellation-policies/${id}`);
  }

  listRatePlans(query: Partial<RateInventoryListQuery> = {}) {
    return this.http
      .get<RateInventoryPagedResult<RatePlan>>(`${this.baseUrl}/rate-plans`, { params: toListParams(query) })
      .pipe(map(normalizeMojibakePayload));
  }

  createRatePlan(request: UpsertRatePlanRequest) {
    return this.http.post<RatePlan>(`${this.baseUrl}/rate-plans`, request).pipe(map(normalizeMojibakePayload));
  }

  updateRatePlan(id: string, request: UpsertRatePlanRequest) {
    return this.http.put<void>(`${this.baseUrl}/rate-plans/${id}`, request);
  }

  deleteRatePlan(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/rate-plans/${id}`);
  }

  listTaxProfiles(query: Partial<RateInventoryListQuery> = {}) {
    return this.http
      .get<RateInventoryPagedResult<TaxProfile>>(`${this.baseUrl}/tax-profiles`, { params: toListParams(query) })
      .pipe(map(normalizeMojibakePayload));
  }

  createTaxProfile(request: UpsertTaxProfileRequest) {
    return this.http.post<TaxProfile>(`${this.baseUrl}/tax-profiles`, request).pipe(map(normalizeMojibakePayload));
  }

  updateTaxProfile(id: number, request: UpsertTaxProfileRequest) {
    return this.http.put<void>(`${this.baseUrl}/tax-profiles/${id}`, request);
  }

  deleteTaxProfile(id: number) {
    return this.http.delete<void>(`${this.baseUrl}/tax-profiles/${id}`);
  }

  listRoomRateCalendars(query: Partial<RateInventoryListQuery> = {}) {
    return this.http
      .get<RateInventoryPagedResult<RoomRateCalendar>>(`${this.baseUrl}/room-rate-calendars`, {
        params: toListParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  createRoomRateCalendar(request: UpsertRoomRateCalendarRequest) {
    return this.http.post<RoomRateCalendar[]>(`${this.baseUrl}/room-rate-calendars`, request).pipe(map(normalizeMojibakePayload));
  }

  updateRoomRateCalendar(id: string, request: UpsertRoomRateCalendarRequest) {
    return this.http.put<void>(`${this.baseUrl}/room-rate-calendars/${id}`, request);
  }

  deleteRoomRateCalendar(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/room-rate-calendars/${id}`);
  }

  listRoomInventories(query: Partial<RateInventoryListQuery> = {}) {
    return this.http
      .get<RateInventoryPagedResult<RoomInventory>>(`${this.baseUrl}/room-inventories`, {
        params: toListParams(query),
      })
      .pipe(map(normalizeMojibakePayload));
  }

  createRoomInventory(request: UpsertRoomInventoryRequest) {
    return this.http.post<RoomInventory[]>(`${this.baseUrl}/room-inventories`, request).pipe(map(normalizeMojibakePayload));
  }

  updateRoomInventory(id: string, request: UpsertRoomInventoryRequest) {
    return this.http.put<void>(`${this.baseUrl}/room-inventories/${id}`, request);
  }

  deleteRoomInventory(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/room-inventories/${id}`);
  }
}

function optionalParam(name: string, value?: string) {
  return value ? new HttpParams().set(name, value) : new HttpParams();
}

function toListParams(query: Partial<RateInventoryListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 20);

  if (query.sort) params = params.set('sort', query.sort);
  if (query.search) params = params.set('search', query.search.trim());
  if (query.status) params = params.set('status', query.status);
  if (query.hotelId) params = params.set('hotelId', query.hotelId);
  if (query.roomTypeId) params = params.set('roomTypeId', query.roomTypeId);
  if (query.ratePlanId) params = params.set('ratePlanId', query.ratePlanId);
  if (query.fromDate) params = params.set('fromDate', query.fromDate);
  if (query.toDate) params = params.set('toDate', query.toDate);
  if (query.stopSell !== undefined) params = params.set('stopSell', query.stopSell);
  return params;
}
