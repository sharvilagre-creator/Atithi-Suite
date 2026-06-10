import type { PagedResult } from './room-setup.model';

export interface CommunicationListQuery {
  page: number;
  size: number;
  pageSize?: number;
  search?: string;
  templateType?: string;
  channel?: string;
  status?: string;
  hotelId?: string;
  sort?: string;
}

export type CommunicationPagedResult<T> = PagedResult<T>;

export interface CommunicationLookup {
  id: string;
  code: string;
  name: string;
  status: string;
}

export interface CommunicationLookups {
  templateTypes: string[];
  channels: string[];
  statuses: string[];
  exampleVariables: string[];
  hotels: CommunicationLookup[];
}

export interface NotificationDashboard {
  pendingCount: number;
  failedCount: number;
  sentTodayCount: number;
  skippedTodayCount: number;
  unreadInAppCount: number;
  activeTemplateCount: number;
  activeRuleCount: number;
  enabledReminderCount: number;
}

export interface NotificationTemplate {
  id: string;
  hotelId?: string | null;
  hotelName?: string | null;
  templateCode: string;
  templateName: string;
  templateType: string;
  channel: string;
  subject?: string | null;
  subjectTemplate?: string | null;
  body: string;
  bodyTemplate?: string | null;
  availableVariables: string[];
  languageCode?: string | null;
  isHtml?: boolean;
  isDefault: boolean;
  status: string;
  rowVersion?: string | null;
}

export interface UpsertNotificationTemplateRequest {
  hotelId?: string | null;
  templateCode: string;
  templateName: string;
  templateType: string;
  channel: string;
  subject?: string | null;
  subjectTemplate?: string | null;
  body: string;
  bodyTemplate?: string | null;
  availableVariables: string[];
  languageCode?: string | null;
  isHtml?: boolean;
  isDefault: boolean;
  status?: string | null;
  rowVersion?: string | null;
}

export interface NotificationTemplatePreviewRequest {
  languageCode?: string | null;
  variables: Record<string, string | null>;
}

export interface NotificationTemplatePreviewResponse {
  languageCode?: string;
  subject?: string | null;
  body: string;
  missingVariables: string[];
  warnings: string[];
}

export interface NotificationTemplateTestSendRequest extends NotificationTemplatePreviewRequest {
  recipientAddress: string;
  recipientName?: string | null;
}

export interface NotificationQueueListQuery {
  page: number;
  pageSize: number;
  hotelId?: string;
  eventCode?: string;
  channel?: string;
  queueStatus?: string;
  recipient?: string;
  scheduledFromUtc?: string;
  scheduledToUtc?: string;
  relatedEntityType?: string;
  relatedEntityId?: string;
}

export interface NotificationQueueItem {
  id: string;
  hotelId?: string | null;
  eventCode: string;
  channel: string;
  recipientType: string;
  recipientName?: string | null;
  recipientAddress: string;
  subject?: string | null;
  templateId?: string | null;
  languageCode?: string;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  priority: string;
  queueStatus: string;
  scheduledOnUtc: string;
  sentOnUtc?: string | null;
  attemptCount: number;
  maxAttempts: number;
  lastError?: string | null;
  providerName?: string | null;
  providerMessageId?: string | null;
  createdOnUtc: string;
}

export interface NotificationQueueDetail extends NotificationQueueItem {
  body: string;
  attachments: NotificationAttachment[];
}

export interface NotificationQueueListResponse {
  items: NotificationQueueItem[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface NotificationLogListQuery {
  page: number;
  pageSize: number;
  hotelId?: string;
  fromUtc?: string;
  toUtc?: string;
  eventCode?: string;
  channel?: string;
  deliveryStatus?: string;
  recipient?: string;
  relatedEntityType?: string;
  relatedEntityId?: string;
}

export interface NotificationLog {
  id: string;
  queueId?: string | null;
  hotelId?: string | null;
  eventCode: string;
  channel: string;
  recipientType: string;
  recipientName?: string | null;
  recipientAddress: string;
  subject?: string | null;
  templateId?: string | null;
  languageCode?: string;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  deliveryStatus: string;
  providerName?: string | null;
  providerMessageId?: string | null;
  errorMessage?: string | null;
  sentOnUtc?: string | null;
  deliveredOnUtc?: string | null;
  failedOnUtc?: string | null;
  createdOnUtc: string;
}

export interface NotificationLogDetail extends NotificationLog {
  body?: string | null;
}

export interface NotificationLogListResponse {
  items: NotificationLog[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface NotificationAttachment {
  id: string;
  fileName: string;
  fileUrl?: string | null;
  fileStoragePath?: string | null;
  contentType?: string | null;
  fileSizeInBytes?: number | null;
}

export interface NotificationActionRequest {
  reason?: string | null;
}

export interface NotificationOperationResponse {
  queueId?: string | null;
  queueStatus: string;
  message: string;
}

export interface NotificationProviderLookup {
  id?: string | null;
  hotelId?: string | null;
  channel: string;
  providerName: string;
  apiBaseUrl?: string | null;
  apiKeyReference?: string | null;
  secretReference?: string | null;
  senderName?: string | null;
  senderEmail?: string | null;
  senderPhone?: string | null;
  environment: string;
  isEnabled: boolean;
  status: string;
}

export interface NotificationProviderSettingsRequest extends NotificationProviderLookup {
  isDefault?: boolean;
}

export interface ManualNotificationRequest {
  hotelId?: string | null;
  channel: string;
  recipientType: string;
  recipientUserId?: string | null;
  recipientName?: string | null;
  recipientAddress: string;
  templateId?: string | null;
  subject?: string | null;
  message?: string | null;
  languageCode?: string | null;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  variables: Record<string, string | null>;
}

export interface InAppNotificationListQuery {
  page: number;
  pageSize: number;
  hotelId?: string;
  userId?: string;
  isRead?: boolean;
  priority?: string;
  eventCode?: string;
  fromUtc?: string;
  toUtc?: string;
  includeArchived?: boolean;
}

export interface InAppNotification {
  id: string;
  hotelId?: string | null;
  userId: string;
  eventCode: string;
  title: string;
  message: string;
  priority: string;
  severity?: string | null;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  deepLink?: string | null;
  isRead: boolean;
  readOnUtc?: string | null;
  isArchived?: boolean;
  archivedOnUtc?: string | null;
  deliveredInAppOnUtc?: string | null;
  createdOnUtc: string;
}

export interface InAppNotificationListResponse {
  items: InAppNotification[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface CreateInAppNotificationRequest {
  hotelId?: string | null;
  userId: string;
  eventCode: string;
  title: string;
  message: string;
  priority: string;
  severity?: string | null;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
  deepLink?: string | null;
  idempotencyKey?: string | null;
}

export interface NotificationUnreadCountResponse {
  unreadCount: number;
}

export interface InAppNotificationBulkActionRequest {
  hotelId?: string | null;
  eventCode?: string | null;
}

export interface InAppNotificationBulkActionResponse {
  updatedCount: number;
  unreadCount: number;
}

export interface RealtimeNotification {
  id: string;
  eventCode: string;
  title: string;
  message: string;
  priority: string;
  severity?: string | null;
  deepLink?: string | null;
  createdOnUtc: string;
  isRead: boolean;
}

export interface RealtimeNotificationReceived {
  notification: RealtimeNotification;
  unreadCount: number;
}

export interface RealtimeNotificationReadState {
  notificationId: string;
  isRead: boolean;
  isArchived: boolean;
  unreadCount: number;
}

export interface PushDeviceRegistrationRequest {
  deviceToken: string;
  platform: string;
  pushProvider: string;
  deviceName?: string | null;
  browserName?: string | null;
  appVersion?: string | null;
  osVersion?: string | null;
  hotelId?: string | null;
}

export interface PushDeviceUnregisterRequest {
  deviceId?: string | null;
  deviceToken?: string | null;
  hotelId?: string | null;
}

export interface PushDevice {
  id: string;
  hotelId?: string | null;
  deviceTokenHash: string;
  platform: string;
  pushProvider: string;
  deviceName?: string | null;
  browserName?: string | null;
  appVersion?: string | null;
  osVersion?: string | null;
  isActive: boolean;
  lastSeenOnUtc?: string | null;
  createdOnUtc: string;
}

export interface PushDeviceListResponse {
  items: PushDevice[];
  totalCount: number;
}

export interface PushTestRequest {
  deviceId?: string | null;
  title: string;
  message: string;
}

export interface PushTestResponse {
  queueId?: string | null;
  logId?: string | null;
  deliveryStatus: string;
  message: string;
}

export interface NotificationPreference {
  id: string;
  hotelId?: string | null;
  eventCode: string;
  allowInApp: boolean;
  allowPush: boolean;
  allowEmail: boolean;
  allowSms: boolean;
  allowWhatsApp: boolean;
  isMuted: boolean;
  mutedUntilUtc?: string | null;
  preferredLanguageCode: string;
}

export interface NotificationPreferenceListResponse {
  items: NotificationPreference[];
  totalCount: number;
}

export type UpsertNotificationPreferenceRequest = Omit<NotificationPreference, 'id'> & {
  id?: string | null;
};

export interface NotificationReminderScheduleListQuery {
  page: number;
  pageSize: number;
  hotelId?: string;
  reminderCode?: string;
  channel?: string;
  status?: string;
}

export interface NotificationReminderSchedule {
  id: string;
  hotelId: string;
  reminderCode: string;
  reminderName: string;
  eventCode: string;
  channel: string;
  recipientType: string;
  triggerType: string;
  offsetMinutes: number;
  isEnabled: boolean;
  status: string;
  createdOnUtc?: string;
  modifiedOnUtc?: string | null;
}

export interface NotificationReminderScheduleListResponse {
  items: NotificationReminderSchedule[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export type UpsertNotificationReminderScheduleRequest = Omit<NotificationReminderSchedule, 'id' | 'createdOnUtc' | 'modifiedOnUtc'> & {
  id?: string | null;
};

export interface ManagerSummarySchedule {
  id: string;
  hotelId: string;
  scheduleName: string;
  sendTimeLocal: string;
  summaryPeriod: string;
  channel: string;
  recipientUserId?: string | null;
  recipientEmail?: string | null;
  recipientMobile?: string | null;
  isEnabled: boolean;
  status: string;
}

export interface ManagerSummaryScheduleListResponse {
  items: ManagerSummarySchedule[];
  totalCount: number;
}

export type UpsertManagerSummaryScheduleRequest = Omit<ManagerSummarySchedule, 'id'> & {
  id?: string | null;
};

export interface NotificationRuleListQuery {
  page: number;
  pageSize: number;
  hotelId?: string;
  eventCode?: string;
  channel?: string;
  recipientType?: string;
  status?: string;
}

export interface NotificationRule {
  id: string;
  hotelId: string;
  eventCode: string;
  channel: string;
  recipientType: string;
  templateId?: string | null;
  isEnabled: boolean;
  sendImmediately: boolean;
  delayMinutes?: number | null;
  status: string;
}

export interface NotificationRuleListResponse {
  items: NotificationRule[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export type UpsertNotificationRuleRequest = Omit<NotificationRule, 'id'> & {
  id?: string | null;
};
