import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  CommunicationListQuery,
  CommunicationLookups,
  CommunicationPagedResult,
  NotificationTemplate,
  UpsertNotificationTemplateRequest,
} from '../models/communication.model';

@Injectable({ providedIn: 'root' })
export class CommunicationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  getLookups() {
    return this.http.get<CommunicationLookups>(`${this.baseUrl}/communication/lookups`);
  }

  listNotificationTemplates(query: Partial<CommunicationListQuery> = {}) {
    return this.http.get<CommunicationPagedResult<NotificationTemplate>>(`${this.baseUrl}/notification-templates`, {
      params: toListParams(query),
    });
  }

  createNotificationTemplate(request: UpsertNotificationTemplateRequest) {
    return this.http.post<NotificationTemplate>(`${this.baseUrl}/notification-templates`, request);
  }

  updateNotificationTemplate(id: string, request: UpsertNotificationTemplateRequest) {
    return this.http.put<void>(`${this.baseUrl}/notification-templates/${id}`, request);
  }

  deleteNotificationTemplate(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/notification-templates/${id}`);
  }
}

function toListParams(query: Partial<CommunicationListQuery>) {
  let params = new HttpParams()
    .set('page', query.page ?? 1)
    .set('size', query.size ?? 20);

  if (query.search) params = params.set('search', query.search.trim());
  if (query.templateType) params = params.set('templateType', query.templateType);
  if (query.channel) params = params.set('channel', query.channel);
  if (query.status) params = params.set('status', query.status);
  if (query.hotelId) params = params.set('hotelId', query.hotelId);
  if (query.sort) params = params.set('sort', query.sort);
  return params;
}
