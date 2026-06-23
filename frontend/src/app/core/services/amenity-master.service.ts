import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map } from 'rxjs';
import { HotelScopePreferenceService } from './hotel-scope-preference.service';
import type {
  AmenityAssignmentRow,
  AmenityCategoryForm,
  AmenityCategoryRow,
  AmenityForm,
  AmenityRow,
  ListQuery,
  PagedList,
  TargetSelector,
  UpdateAmenityAssignmentsRequest,
} from '../models/amenity.model';

type MaybePaged<T> = T[] | PagedList<T> | (Omit<PagedList<T>, 'size'> & { pageSize?: number; size?: number });
const DEFAULT_PAGE_SIZE = 8;

@Injectable({ providedIn: 'root' })
export class AmenityMasterService {
  private readonly http = inject(HttpClient);
  private readonly hotelScope = inject(HotelScopePreferenceService);

  listCategories(query: Partial<ListQuery> = {}) {
    const normalized = normalizeQuery(query);
    return this.http
      .get<MaybePaged<AmenityCategoryRow>>('/api/v1/amenity-categories', {
        params: toHttpParams(normalized),
      })
      .pipe(map(response => adaptPaged(response, normalized)));
  }

  createCategory(request: AmenityCategoryForm) {
    return this.http.post<AmenityCategoryRow>('/api/v1/amenity-categories', request);
  }

  updateCategory(id: number, request: AmenityCategoryForm) {
    return this.http.put<void>(`/api/v1/amenity-categories/${id}`, request);
  }

  listAmenities(query: Partial<ListQuery> & { categoryId?: number | null; level?: string; status?: string } = {}) {
    const normalized = normalizeQuery(query);
    let params = toHttpParams(normalized);
    if (query.categoryId) params = params.set('categoryId', query.categoryId);
    if (query.level) params = params.set('level', query.level);
    if (query.status) params = params.set('status', query.status);

    return this.http
      .get<MaybePaged<AmenityRow>>('/api/v1/amenities', { params })
      .pipe(map(response => adaptPaged(response, normalized)));
  }

  createAmenity(request: AmenityForm) {
    return this.http.post<AmenityRow>('/api/v1/amenities', request);
  }

  updateAmenity(id: number, request: Partial<AmenityForm>) {
    return this.http.put<void>(`/api/v1/amenities/${id}`, request);
  }

  deleteAmenity(id: number) {
    return this.http.delete<void>(`/api/v1/amenities/${id}`);
  }

  getHotelTargets(search = '') {
    return this.http.get<TargetSelector[]>('/api/v1/amenity-targets/hotels', {
      params: targetParams({ search }),
    }).pipe(map(targets => this.hotelScope.filterById(targets, target => target.id)));
  }

  getRoomTypeTargets(hotelId?: string | null, search = '') {
    return this.http.get<TargetSelector[]>('/api/v1/amenity-targets/room-types', {
      params: targetParams({ hotelId, search }),
    });
  }

  getRoomTargets(filters: { hotelId?: string | null; roomTypeId?: string | null; search?: string } = {}) {
    return this.http.get<TargetSelector[]>('/api/v1/amenity-targets/rooms', {
      params: targetParams(filters),
    });
  }

  listHotelAmenities(hotelId: string, query: Partial<ListQuery> = {}) {
    const normalized = normalizeQuery(query);
    return this.http
      .get<MaybePaged<AmenityAssignmentRow>>(`/api/v1/hotels/${hotelId}/amenities`, {
        params: toHttpParams(normalized),
      })
      .pipe(map(response => adaptPaged(response, normalized)));
  }

  saveHotelAmenities(hotelId: string, request: UpdateAmenityAssignmentsRequest) {
    return this.http.put<void>(`/api/v1/hotels/${hotelId}/amenities`, request);
  }

  listRoomTypeAmenities(roomTypeId: string, query: Partial<ListQuery> = {}) {
    const normalized = normalizeQuery(query);
    return this.http
      .get<MaybePaged<AmenityAssignmentRow>>(`/api/v1/room-types/${roomTypeId}/amenities`, {
        params: toHttpParams(normalized),
      })
      .pipe(map(response => adaptPaged(response, normalized)));
  }

  saveRoomTypeAmenities(roomTypeId: string, request: UpdateAmenityAssignmentsRequest) {
    return this.http.put<void>(`/api/v1/room-types/${roomTypeId}/amenities`, request);
  }

  listRoomAmenities(roomId: string, query: Partial<ListQuery> = {}) {
    const normalized = normalizeQuery(query);
    return this.http
      .get<MaybePaged<AmenityAssignmentRow>>(`/api/v1/rooms/${roomId}/amenities`, {
        params: toHttpParams(normalized),
      })
      .pipe(map(response => adaptPaged(response, normalized)));
  }

  saveRoomAmenities(roomId: string, request: UpdateAmenityAssignmentsRequest) {
    return this.http.put<void>(`/api/v1/rooms/${roomId}/amenities`, request);
  }
}

function normalizeQuery(query: Partial<ListQuery>): ListQuery {
  return {
    page: Math.max(1, query.page ?? 1),
    size: Math.max(1, query.size ?? DEFAULT_PAGE_SIZE),
    sort: query.sort ?? 'displayOrder:asc',
    search: query.search?.trim() ?? '',
  };
}

function toHttpParams(query: ListQuery): HttpParams {
  let params = new HttpParams().set('page', query.page).set('size', query.size);
  if (query.sort) params = params.set('sort', query.sort);
  if (query.search) params = params.set('search', query.search);
  return params;
}

function targetParams(filters: Record<string, string | null | undefined>) {
  let params = new HttpParams();
  Object.entries(filters).forEach(([key, value]) => {
    if (value) params = params.set(key, value);
  });
  return params;
}

function adaptPaged<T>(response: MaybePaged<T>, query: ListQuery): PagedList<T> {
  if (Array.isArray(response)) {
    return {
      items: response,
      totalCount: response.length,
      page: query.page,
      size: query.size,
      pageSize: query.size,
    };
  }

  const size = response.size ?? response.pageSize ?? query.size;
  return {
    items: response.items ?? [],
    totalCount: response.totalCount ?? 0,
    page: response.page ?? query.page,
    size,
    pageSize: response.pageSize ?? size,
  };
}
