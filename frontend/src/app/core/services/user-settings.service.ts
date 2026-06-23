import { DOCUMENT } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { tap } from 'rxjs/operators';
import { AuthService } from '../auth/auth.service';
import type {
  ChangePasswordRequest,
  ContactChangeRequestResponse,
  RequestContactChangeRequest,
  RevokeUserSettingsSessionRequest,
  UpdateNotificationPreferenceGroupRequest,
  UpdateUserDisplayPreferenceRequest,
  UpdateUserSettingsProfileRequest,
  UserDisplayPreference,
  UserSettingsActivityQuery,
  UserSettingsLoginActivityPage,
  UserSettingsNotificationGroup,
  UserSettingsOverview,
  UserSettingsProfile,
  UserSettingsSecurity,
  UserSettingsSessionPage,
  UserSettingsSessionQuery,
  VerifyContactChangeRequest,
  VerifyContactChangeResponse,
} from '../models/user-settings.model';
import { LanguageService } from './language.service';
import { HotelScopePreferenceService } from './hotel-scope-preference.service';
import { ListPreferencesService } from './list-preferences.service';

const BASE_URL = '/api/v1/user-settings';
const LANDING_PAGE_KEY_PREFIX = 'atithi.defaultLandingPage.';

@Injectable({ providedIn: 'root' })
export class UserSettingsService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly listPreferences = inject(ListPreferencesService);
  private readonly document = inject(DOCUMENT);

  getOverview() {
    return this.http.get<UserSettingsOverview>(BASE_URL).pipe(
      tap(result => this.applyPreferences(result.preferences, result.profile.userId))
    );
  }

  updateProfile(request: UpdateUserSettingsProfileRequest) {
    return this.http.put<UserSettingsProfile>(`${BASE_URL}/profile`, request);
  }

  requestContactChange(request: RequestContactChangeRequest) {
    return this.http.post<ContactChangeRequestResponse>(`${BASE_URL}/contact-changes`, request);
  }

  cancelContactChange(verificationId: string) {
    return this.http.delete<void>(`${BASE_URL}/contact-changes/${verificationId}`);
  }

  verifyContactChange(verificationId: string, request: VerifyContactChangeRequest) {
    return this.http.post<VerifyContactChangeResponse>(`${BASE_URL}/contact-changes/${verificationId}/verify`, request);
  }

  getSecurity() {
    return this.http.get<UserSettingsSecurity>(`${BASE_URL}/security`);
  }

  getPreferences() {
    return this.http.get<UserDisplayPreference>(`${BASE_URL}/preferences`).pipe(
      tap(preferences => this.applyPreferences(preferences))
    );
  }

  savePreferences(request: UpdateUserDisplayPreferenceRequest) {
    return this.http.put<UserDisplayPreference>(`${BASE_URL}/preferences`, request).pipe(
      tap(preferences => this.applyPreferences(preferences))
    );
  }

  getNotificationPreferences() {
    return this.http.get<UserSettingsNotificationGroup[]>(`${BASE_URL}/notification-preferences`);
  }

  saveNotificationPreferenceGroup(groupCode: string, request: UpdateNotificationPreferenceGroupRequest) {
    return this.http.put<UserSettingsNotificationGroup>(`${BASE_URL}/notification-preferences/${groupCode}`, request);
  }

  getLoginHistory(query: UserSettingsActivityQuery = {}) {
    return this.http.get<UserSettingsLoginActivityPage>(`${BASE_URL}/activity/login-history`, {
      params: toParams(query),
    });
  }

  getSessions(query: UserSettingsSessionQuery = {}) {
    return this.http.get<UserSettingsSessionPage>(`${BASE_URL}/activity/sessions`, {
      params: toParams(query),
    });
  }

  revokeSession(sessionId: string, request: RevokeUserSettingsSessionRequest = {}) {
    return this.http.post<void>(`${BASE_URL}/activity/sessions/${sessionId}/revoke`, request);
  }

  changePassword(request: ChangePasswordRequest) {
    return this.http.post<void>('/api/v1/auth/staff/change-password', request);
  }

  applyPreferences(preferences: UserDisplayPreference, userId = this.auth.currentUser()?.userId) {
    this.language.setLanguage(preferences.languageCode);
    this.applyTheme(preferences.theme);
    this.listPreferences.setRowsPerPage(preferences.rowsPerPage);
    this.hotelScope.setScope(preferences.defaultHotelIds, preferences.hotelOptions);
    this.auth.applyHotelScope(preferences.defaultHotelIds, preferences.hotelOptions);

    if (!userId) {
      return;
    }

    if (!preferences.defaultLandingPage) {
      localStorage.removeItem(defaultLandingPageStorageKey(userId));
      localStorage.removeItem(defaultLandingPageRouteStorageKey(userId));
      return;
    }

    localStorage.setItem(defaultLandingPageStorageKey(userId), preferences.defaultLandingPage);
    const selected = preferences.landingPageOptions.find(option => option.key === preferences.defaultLandingPage);
    if (selected) {
      localStorage.setItem(defaultLandingPageRouteStorageKey(userId), selected.route);
    } else {
      localStorage.removeItem(defaultLandingPageRouteStorageKey(userId));
    }
  }

  private applyTheme(theme: string) {
    const normalized = theme.toLowerCase();
    const value = normalized === 'light' || normalized === 'dark' ? normalized : '';
    if (value) {
      this.document.documentElement.dataset['atithiTheme'] = value;
      return;
    }

    delete this.document.documentElement.dataset['atithiTheme'];
  }
}

export function defaultLandingPageStorageKey(userId: string) {
  return `${LANDING_PAGE_KEY_PREFIX}${userId}`;
}

export function defaultLandingPageRouteStorageKey(userId: string) {
  return `${LANDING_PAGE_KEY_PREFIX}${userId}.route`;
}

function toParams(query: object) {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query) as [string, string | number | boolean | null | undefined][]) {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, String(value));
    }
  }

  return params;
}
