import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export type TranslationEntityKind =
  | 'roomType'
  | 'amenity'
  | 'mealPlan'
  | 'ratePlan'
  | 'cancellationPolicy'
  | 'chargeType'
  | 'hotelContent';

export interface EntityTranslationQuery {
  entityType: string;
  entityId: string;
  fieldName: string;
  languageCode: string;
}

export interface EntityTranslation {
  entityType: string;
  entityId: string;
  fieldName: string;
  languageCode: string;
  translatedValue: string;
}

export interface MasterTranslation {
  id?: string;
  languageCode: string;
  translationFallbackUsed?: boolean;
  roomTypeId?: string;
  roomTypeName?: string;
  amenityId?: number;
  amenityName?: string;
  mealPlanId?: number;
  mealPlanName?: string;
  ratePlanId?: string;
  ratePlanName?: string;
  policyId?: number;
  policyName?: string;
  chargeTypeId?: number;
  chargeTypeName?: string;
  hotelId?: string;
  displayName?: string;
  shortDescription?: string;
  longDescription?: string;
  description?: string;
  termsText?: string;
  termsAndConditions?: string;
  privacyPolicyText?: string;
  houseRulesText?: string;
  seoTitle?: string;
  seoDescription?: string;
}

export interface MissingTranslationLog {
  id: string;
  languageCode: string;
  resourceType: string;
  resourceKey: string;
  moduleName?: string | null;
  requestedOnUtc: string;
}

export interface MissingTranslationLogQuery {
  page?: number;
  pageSize?: number;
  languageCode?: string;
  resourceType?: string;
  moduleName?: string;
  search?: string;
}

export interface LocalizationPagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface TranslationCacheInvalidationRequest {
  scope: string;
  languageCode?: string;
  key?: string;
  entityType?: string;
  entityId?: string;
  fieldName?: string;
}

export interface TranslationCacheInvalidationResponse {
  scope: string;
  languageCode?: string | null;
  key?: string | null;
  removedCount: number;
  invalidatedOnUtc: string;
}

@Injectable({ providedIn: 'root' })
export class LocalizationAdminService {
  private readonly http = inject(HttpClient);

  getMasterTranslation(kind: TranslationEntityKind, id: string | number, languageCode: string) {
    return this.http.get<MasterTranslation>(`${this.masterPath(kind, id)}`, {
      params: new HttpParams().set('languageCode', languageCode),
    });
  }

  saveMasterTranslation(kind: TranslationEntityKind, id: string | number, request: MasterTranslation) {
    return this.http.put<MasterTranslation>(`${this.masterPath(kind, id)}`, request);
  }

  getEntityTranslation(query: EntityTranslationQuery) {
    return this.http.get<EntityTranslation>('/api/v1/localization/entity-translations', {
      params: new HttpParams()
        .set('entityType', query.entityType.trim())
        .set('entityId', query.entityId.trim())
        .set('fieldName', query.fieldName.trim())
        .set('languageCode', query.languageCode),
    });
  }

  saveEntityTranslations(translations: EntityTranslation[]) {
    return this.http.put<EntityTranslation[]>('/api/v1/localization/entity-translations', {
      translations: translations.map(item => ({
        ...item,
        entityType: item.entityType.trim(),
        entityId: item.entityId.trim(),
        fieldName: item.fieldName.trim(),
        translatedValue: item.translatedValue.trim(),
      })),
    });
  }

  getMissingTranslations(query: MissingTranslationLogQuery = {}) {
    let params = new HttpParams()
      .set('page', String(query.page ?? 1))
      .set('pageSize', String(query.pageSize ?? 50));

    params = this.setOptional(params, 'languageCode', query.languageCode);
    params = this.setOptional(params, 'resourceType', query.resourceType);
    params = this.setOptional(params, 'moduleName', query.moduleName);
    params = this.setOptional(params, 'search', query.search);

    return this.http.get<LocalizationPagedResult<MissingTranslationLog>>('/api/v1/localization/missing-translations', {
      params,
    });
  }

  invalidateCache(request: TranslationCacheInvalidationRequest) {
    return this.http.post<TranslationCacheInvalidationResponse>('/api/v1/localization/cache/invalidate', {
      ...request,
      scope: request.scope.trim(),
      languageCode: request.languageCode?.trim() || undefined,
      key: request.key?.trim() || undefined,
      entityType: request.entityType?.trim() || undefined,
      entityId: request.entityId?.trim() || undefined,
      fieldName: request.fieldName?.trim() || undefined,
    });
  }

  private masterPath(kind: TranslationEntityKind, id: string | number) {
    const encoded = encodeURIComponent(String(id).trim());
    switch (kind) {
      case 'roomType':
        return `/api/v1/room-types/${encoded}/translations`;
      case 'amenity':
        return `/api/v1/amenities/${encoded}/translations`;
      case 'mealPlan':
        return `/api/v1/meal-plans/${encoded}/translations`;
      case 'ratePlan':
        return `/api/v1/rate-plans/${encoded}/translations`;
      case 'cancellationPolicy':
        return `/api/v1/cancellation-policies/${encoded}/translations`;
      case 'chargeType':
        return `/api/v1/charge-types/${encoded}/translations`;
      case 'hotelContent':
        return `/api/v1/hotels/${encoded}/content-translations`;
    }
  }

  private setOptional(params: HttpParams, key: string, value?: string) {
    const normalized = value?.trim();
    return normalized ? params.set(key, normalized) : params;
  }
}
