import type { PagedResponse } from './identity-access.model';

export interface UserSettingsOverview {
  profile: UserSettingsProfile;
  security: UserSettingsSecurity;
  preferences: UserDisplayPreference;
  notificationGroups: UserSettingsNotificationGroup[];
  activitySummary: UserSettingsActivitySummary;
}

export interface UserSettingsProfile {
  userId: string;
  fullName: string;
  userName?: string | null;
  email?: string | null;
  emailConfirmed: boolean;
  pendingEmail?: string | null;
  mobileNumber?: string | null;
  mobileConfirmed: boolean;
  pendingMobileNumber?: string | null;
  profileImageUrl?: string | null;
  userType: string;
  roles: string[];
  roleCodes: string[];
  primaryHotelId?: string | null;
  primaryHotelName?: string | null;
  departmentName?: string | null;
  designation?: string | null;
  status: string;
  rowVersion?: string | null;
}

export interface UpdateUserSettingsProfileRequest {
  fullName: string;
  profileImageUrl?: string | null;
  rowVersion?: string | null;
}

export interface RequestContactChangeRequest {
  contactType: 'Email' | 'Mobile';
  newValue: string;
  deliveryChannel?: 'Email' | 'SMS' | 'WhatsApp';
}

export interface ContactChangeRequestResponse {
  verificationId: string;
  contactType: 'Email' | 'Mobile';
  maskedValue: string;
  deliveryChannel: string;
  expiresOnUtc: string;
  deliveryStatus: string;
  developmentCode?: string | null;
}

export interface VerifyContactChangeRequest {
  code: string;
}

export interface VerifyContactChangeResponse {
  contactType: 'Email' | 'Mobile';
  verifiedValue: string;
  verifiedOnUtc: string;
  profile: UserSettingsProfile;
}

export interface UserSettingsSecurity {
  passwordChangedOnUtc?: string | null;
  isMfaEnabled: boolean;
  accessFailedCount: number;
  lockoutEndUtc?: string | null;
  lastLoginOnUtc?: string | null;
  lastLoginIpSummary?: string | null;
  lastLoginDeviceSummary?: string | null;
}

export interface UserDisplayPreference {
  languageCode: 'en-IN' | 'mr-IN' | string;
  dateFormat: 'dd-MM-yyyy' | 'yyyy-MM-dd' | 'dd/MM/yyyy' | string;
  timeFormat: '12-hour' | '24-hour' | string;
  theme: 'System' | 'Light' | 'Dark' | string;
  defaultLandingPage?: string | null;
  rowsPerPage: number;
  defaultHotelIds: string[];
  hotelOptions: UserSettingsHotelOption[];
  landingPageOptions: UserSettingsLandingPageOption[];
  rowVersion?: string | null;
}

export interface UserSettingsHotelOption {
  hotelId: string;
  hotelName: string;
  isPrimaryHotel: boolean;
  canAccessHotel: boolean;
}

export interface UserSettingsLandingPageOption {
  key: string;
  label: string;
  route: string;
}

export interface UpdateUserDisplayPreferenceRequest {
  languageCode: string;
  dateFormat: string;
  timeFormat: string;
  theme: string;
  defaultLandingPage?: string | null;
  rowsPerPage: number;
  defaultHotelIds: string[];
  rowVersion?: string | null;
}

export interface UserSettingsNotificationGroup {
  groupCode: string;
  displayName: string;
  description?: string | null;
  eventCodes: string[];
  allowInApp: boolean;
  allowPush: boolean;
  allowEmail: boolean;
  allowSms: boolean;
  allowWhatsApp: boolean;
  isMuted: boolean;
  mutedUntilUtc?: string | null;
  preferredLanguageCode: string;
  isRequired: boolean;
}

export type UpdateNotificationPreferenceGroupRequest = Pick<
  UserSettingsNotificationGroup,
  'allowInApp' | 'allowPush' | 'allowEmail' | 'allowSms' | 'allowWhatsApp' | 'isMuted' | 'mutedUntilUtc' | 'preferredLanguageCode'
>;

export interface UserSettingsActivitySummary {
  recentFailedLoginCount: number;
  activeSessionCount: number;
}

export interface UserSettingsActivityQuery {
  status?: string;
  fromDate?: string;
  toDate?: string;
  pageNumber?: number;
  pageSize?: number;
}

export interface UserSettingsSessionQuery {
  status?: string;
  pageNumber?: number;
  pageSize?: number;
}

export interface UserSettingsLoginActivity {
  id: string;
  loginType: string;
  loginIdentifier?: string | null;
  ipAddress?: string | null;
  userAgent?: string | null;
  deviceId?: string | null;
  loginStatus: string;
  failureReason?: string | null;
  createdOnUtc: string;
}

export interface UserSettingsSession {
  sessionId: string;
  sessionType: string;
  ipAddress?: string | null;
  userAgent?: string | null;
  deviceId?: string | null;
  startedOnUtc: string;
  lastActivityOnUtc?: string | null;
  expiresOnUtc?: string | null;
  revokedOnUtc?: string | null;
  revokeReason?: string | null;
  status: string;
  isCurrent: boolean;
}

export interface RevokeUserSettingsSessionRequest {
  reason?: string | null;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface UserSettingsErrorResponse {
  error: string;
  code?: string | null;
  errors?: Record<string, string[]>;
}

export type UserSettingsLoginActivityPage = PagedResponse<UserSettingsLoginActivity>;
export type UserSettingsSessionPage = PagedResponse<UserSettingsSession>;
