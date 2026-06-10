import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  CommunicationListQuery,
  CommunicationLookups,
  CommunicationPagedResult,
  CreateInAppNotificationRequest,
  InAppNotificationBulkActionRequest,
  InAppNotificationBulkActionResponse,
  InAppNotification,
  InAppNotificationListQuery,
  InAppNotificationListResponse,
  ManagerSummarySchedule,
  ManagerSummaryScheduleListResponse,
  NotificationActionRequest,
  NotificationDashboard,
  NotificationLogDetail,
  NotificationLogListQuery,
  NotificationLogListResponse,
  NotificationOperationResponse,
  NotificationPreference,
  NotificationPreferenceListResponse,
  NotificationProviderLookup,
  NotificationProviderSettingsRequest,
  NotificationQueueDetail,
  NotificationQueueListQuery,
  NotificationQueueListResponse,
  NotificationReminderSchedule,
  NotificationReminderScheduleListQuery,
  NotificationReminderScheduleListResponse,
  NotificationRule,
  NotificationRuleListQuery,
  NotificationRuleListResponse,
  NotificationTemplate,
  NotificationTemplatePreviewRequest,
  NotificationTemplatePreviewResponse,
  NotificationTemplateTestSendRequest,
  NotificationUnreadCountResponse,
  PushDevice,
  PushDeviceListResponse,
  PushDeviceRegistrationRequest,
  PushDeviceUnregisterRequest,
  PushTestRequest,
  PushTestResponse,
  ManualNotificationRequest,
  UpsertManagerSummaryScheduleRequest,
  UpsertNotificationPreferenceRequest,
  UpsertNotificationReminderScheduleRequest,
  UpsertNotificationRuleRequest,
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

  previewNotificationTemplate(id: string, request: NotificationTemplatePreviewRequest) {
    return this.http.post<NotificationTemplatePreviewResponse>(`${this.baseUrl}/notification-templates/${id}/preview`, request);
  }

  testSendNotificationTemplate(id: string, request: NotificationTemplateTestSendRequest) {
    return this.http.post<NotificationOperationResponse>(`${this.baseUrl}/notification-templates/${id}/test-send`, request);
  }

  getNotificationDashboard(hotelId?: string) {
    let params = new HttpParams();
    if (hotelId) params = params.set('hotelId', hotelId);
    return this.http.get<NotificationDashboard>(`${this.baseUrl}/notifications/dashboard`, { params });
  }

  listNotificationQueue(query: Partial<NotificationQueueListQuery> = {}) {
    return this.http.get<NotificationQueueListResponse>(`${this.baseUrl}/notifications/queue`, {
      params: toNotificationParams(query, { page: 1, pageSize: 20 }),
    });
  }

  getNotificationQueueItem(id: string) {
    return this.http.get<NotificationQueueDetail>(`${this.baseUrl}/notifications/queue/${id}`);
  }

  retryNotificationQueueItem(id: string, request: NotificationActionRequest = {}) {
    return this.http.post<NotificationOperationResponse>(`${this.baseUrl}/notifications/queue/${id}/retry`, request);
  }

  cancelNotificationQueueItem(id: string, request: NotificationActionRequest = {}) {
    return this.http.post<NotificationOperationResponse>(`${this.baseUrl}/notifications/queue/${id}/cancel`, request);
  }

  markNotificationQueueItemSkipped(id: string, request: NotificationActionRequest = {}) {
    return this.http.post<NotificationOperationResponse>(`${this.baseUrl}/notifications/queue/${id}/mark-skipped`, request);
  }

  listNotificationLogs(query: Partial<NotificationLogListQuery> = {}) {
    return this.http.get<NotificationLogListResponse>(`${this.baseUrl}/notifications/logs`, {
      params: toNotificationParams(query, { page: 1, pageSize: 20 }),
    });
  }

  getNotificationLog(id: string) {
    return this.http.get<NotificationLogDetail>(`${this.baseUrl}/notifications/logs/${id}`);
  }

  resendNotificationLog(id: string, request: NotificationActionRequest = {}) {
    return this.http.post<NotificationOperationResponse>(`${this.baseUrl}/notifications/logs/${id}/resend`, request);
  }

  getNotificationProviders(hotelId?: string, channel?: string) {
    let params = new HttpParams();
    if (hotelId?.trim()) params = params.set('hotelId', hotelId.trim());
    if (channel?.trim()) params = params.set('channel', channel.trim());
    return this.http.get<NotificationProviderLookup[]>(`${this.baseUrl}/notifications/providers`, { params });
  }

  saveNotificationProvider(request: NotificationProviderSettingsRequest) {
    return this.http.post<NotificationProviderLookup>(`${this.baseUrl}/notifications/providers`, request);
  }

  sendManualNotification(request: ManualNotificationRequest) {
    return this.http.post<NotificationOperationResponse>(`${this.baseUrl}/notifications/manual-send`, request);
  }

  listInAppNotifications(query: Partial<InAppNotificationListQuery> = {}) {
    return this.http.get<InAppNotificationListResponse>(`${this.baseUrl}/notifications/in-app`, {
      params: toNotificationParams(query, { page: 1, pageSize: 20 }),
    });
  }

  getUnreadNotificationCount(hotelId?: string) {
    let params = new HttpParams();
    if (hotelId?.trim()) params = params.set('hotelId', hotelId.trim());
    return this.http.get<NotificationUnreadCountResponse>(`${this.baseUrl}/notifications/unread-count`, { params });
  }

  getInAppNotification(id: string) {
    return this.http.get<InAppNotification>(`${this.baseUrl}/notifications/in-app/${id}`);
  }

  createInAppNotification(request: CreateInAppNotificationRequest) {
    return this.http.post<InAppNotification>(`${this.baseUrl}/notifications/in-app`, request);
  }

  markInAppNotificationRead(id: string) {
    return this.http.post<InAppNotification>(`${this.baseUrl}/notifications/in-app/${id}/mark-read`, {});
  }

  markInAppNotificationUnread(id: string) {
    return this.http.post<InAppNotification>(`${this.baseUrl}/notifications/in-app/${id}/mark-unread`, {});
  }

  markAllInAppNotificationsRead(request: InAppNotificationBulkActionRequest = {}) {
    return this.http.post<InAppNotificationBulkActionResponse>(`${this.baseUrl}/notifications/in-app/read-all`, request);
  }

  archiveInAppNotification(id: string) {
    return this.http.post<InAppNotification>(`${this.baseUrl}/notifications/in-app/${id}/archive`, {});
  }

  archiveAllInAppNotifications(request: InAppNotificationBulkActionRequest = {}) {
    return this.http.post<InAppNotificationBulkActionResponse>(`${this.baseUrl}/notifications/in-app/archive-all`, request);
  }

  listPushDevices() {
    return this.http.get<PushDeviceListResponse>(`${this.baseUrl}/push/devices`);
  }

  registerPushDevice(request: PushDeviceRegistrationRequest) {
    return this.http.post<PushDevice>(`${this.baseUrl}/push/devices/register`, request);
  }

  unregisterPushDevice(request: PushDeviceUnregisterRequest) {
    return this.http.post<void>(`${this.baseUrl}/push/devices/unregister`, request);
  }

  sendPushTest(request: PushTestRequest) {
    return this.http.post<PushTestResponse>(`${this.baseUrl}/push/test`, request);
  }

  listNotificationPreferences(eventCode?: string) {
    let params = new HttpParams();
    if (eventCode?.trim()) params = params.set('eventCode', eventCode.trim());
    return this.http.get<NotificationPreferenceListResponse>(`${this.baseUrl}/notifications/preferences`, { params });
  }

  saveNotificationPreference(request: UpsertNotificationPreferenceRequest) {
    return this.http.put<NotificationPreference>(`${this.baseUrl}/notifications/preferences`, request);
  }

  listReminderSchedules(query: Partial<NotificationReminderScheduleListQuery> = {}) {
    return this.http.get<NotificationReminderScheduleListResponse>(`${this.baseUrl}/notifications/reminder-schedules`, {
      params: toNotificationParams(query, { page: 1, pageSize: 50 }),
    });
  }

  saveReminderSchedule(request: UpsertNotificationReminderScheduleRequest) {
    return this.http.post<NotificationReminderSchedule>(`${this.baseUrl}/notifications/reminder-schedules`, request);
  }

  listManagerSummarySchedules(hotelId?: string) {
    let params = new HttpParams();
    if (hotelId) params = params.set('hotelId', hotelId);
    return this.http.get<ManagerSummaryScheduleListResponse>(`${this.baseUrl}/notifications/manager-summary-schedules`, { params });
  }

  saveManagerSummarySchedule(request: UpsertManagerSummaryScheduleRequest) {
    return this.http.post<ManagerSummarySchedule>(`${this.baseUrl}/notifications/manager-summary-schedules`, request);
  }

  listNotificationRules(query: Partial<NotificationRuleListQuery> = {}) {
    return this.http.get<NotificationRuleListResponse>(`${this.baseUrl}/notifications/rules`, {
      params: toNotificationParams(query, { page: 1, pageSize: 50 }),
    });
  }

  saveNotificationRule(request: UpsertNotificationRuleRequest) {
    return this.http.post<NotificationRule>(`${this.baseUrl}/notifications/rules`, request);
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

function toNotificationParams(query: object, defaults: Record<string, number>) {
  let params = new HttpParams();
  const combined: Record<string, unknown> = { ...defaults, ...(query as Record<string, unknown>) };
  for (const [key, value] of Object.entries(combined)) {
    if (value === undefined || value === null || value === '') continue;
    params = params.set(key, String(typeof value === 'string' ? value.trim() : value));
  }
  return params;
}
