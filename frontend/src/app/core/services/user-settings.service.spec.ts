import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../auth/auth.service';
import type { UserDisplayPreference, UserSettingsOverview } from '../models/user-settings.model';
import { LanguageService } from './language.service';
import {
  defaultLandingPageRouteStorageKey,
  defaultLandingPageStorageKey,
  UserSettingsService,
} from './user-settings.service';
import { ROWS_PER_PAGE_STORAGE_KEY } from './list-preferences.service';

describe('UserSettingsService', () => {
  let service: UserSettingsService;
  let http: HttpTestingController;
  let languageService: { setLanguage: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    localStorage.clear();
    document.documentElement.removeAttribute('data-atithi-theme');
    languageService = { setLanguage: vi.fn() };

    TestBed.configureTestingModule({
      providers: [
        UserSettingsService,
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { currentUser: () => ({ userId: 'user-1' }), applyHotelScope: vi.fn() } },
        { provide: LanguageService, useValue: languageService },
      ],
    });

    service = TestBed.inject(UserSettingsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
    document.documentElement.removeAttribute('data-atithi-theme');
  });

  it('loads overview and applies language, theme, and default landing page', () => {
    service.getOverview().subscribe(result => {
      expect(result.profile.fullName).toBe('Admin User');
    });

    const req = http.expectOne('/api/v1/user-settings');
    expect(req.request.method).toBe('GET');
    req.flush(overviewFixture());

    expect(languageService.setLanguage).toHaveBeenCalledWith('mr-IN');
    expect(document.documentElement.dataset['atithiTheme']).toBe('dark');
    expect(localStorage.getItem(ROWS_PER_PAGE_STORAGE_KEY)).toBe('10');
    expect(localStorage.getItem(defaultLandingPageStorageKey('user-1'))).toBe('AdminDashboard');
    expect(localStorage.getItem(defaultLandingPageRouteStorageKey('user-1'))).toBe('/admin/dashboard');
  });

  it('uses documented profile and contact change endpoints', () => {
    service.updateProfile({ fullName: 'Admin User', profileImageUrl: '/profiles/admin.png', rowVersion: 'rv' }).subscribe();
    const profileReq = http.expectOne('/api/v1/user-settings/profile');
    expect(profileReq.request.method).toBe('PUT');
    expect(profileReq.request.body.fullName).toBe('Admin User');
    profileReq.flush(overviewFixture().profile);

    service.requestContactChange({ contactType: 'Email', newValue: 'new@example.com', deliveryChannel: 'Email' }).subscribe();
    const contactReq = http.expectOne('/api/v1/user-settings/contact-changes');
    expect(contactReq.request.method).toBe('POST');
    contactReq.flush({ verificationId: 'verify-1', contactType: 'Email', maskedValue: 'n***@example.com', deliveryChannel: 'Email', expiresOnUtc: new Date().toISOString(), deliveryStatus: 'Queued' });

    service.verifyContactChange('verify-1', { code: '123456' }).subscribe();
    const verifyReq = http.expectOne('/api/v1/user-settings/contact-changes/verify-1/verify');
    expect(verifyReq.request.method).toBe('POST');
    expect(verifyReq.request.body.code).toBe('123456');
    verifyReq.flush({ contactType: 'Email', verifiedValue: 'new@example.com', verifiedOnUtc: new Date().toISOString(), profile: overviewFixture().profile });

    service.cancelContactChange('verify-1').subscribe();
    const cancelReq = http.expectOne('/api/v1/user-settings/contact-changes/verify-1');
    expect(cancelReq.request.method).toBe('DELETE');
    cancelReq.flush(null);
  });

  it('uses documented security and password endpoints', () => {
    service.getSecurity().subscribe();
    const securityReq = http.expectOne('/api/v1/user-settings/security');
    expect(securityReq.request.method).toBe('GET');
    securityReq.flush(overviewFixture().security);

    service.changePassword({ currentPassword: 'Current@123', newPassword: 'NewPassword@123' }).subscribe();
    const passwordReq = http.expectOne('/api/v1/auth/staff/change-password');
    expect(passwordReq.request.method).toBe('POST');
    expect(passwordReq.request.body.currentPassword).toBe('Current@123');
    passwordReq.flush(null);
  });

  it('uses preference endpoints and clears system theme marker', () => {
    service.getPreferences().subscribe();
    const getReq = http.expectOne('/api/v1/user-settings/preferences');
    expect(getReq.request.method).toBe('GET');
    getReq.flush({ ...preferenceFixture(), theme: 'System' });

    expect(languageService.setLanguage).toHaveBeenCalledWith('mr-IN');
    expect(document.documentElement.dataset['atithiTheme']).toBeUndefined();

    service.savePreferences({
      languageCode: 'en-IN',
      dateFormat: 'yyyy-MM-dd',
      timeFormat: '24-hour',
      theme: 'Light',
      defaultLandingPage: 'AdminDashboard',
      rowsPerPage: 25,
      defaultHotelIds: ['hotel-1'],
      rowVersion: 'rv',
    }).subscribe();
    const saveReq = http.expectOne('/api/v1/user-settings/preferences');
    expect(saveReq.request.method).toBe('PUT');
    expect(saveReq.request.body.timeFormat).toBe('24-hour');
    expect(saveReq.request.body.rowsPerPage).toBe(25);
    expect(saveReq.request.body.defaultHotelIds).toEqual(['hotel-1']);
    saveReq.flush({ ...preferenceFixture(), languageCode: 'en-IN', theme: 'Light', rowsPerPage: 25 });

    expect(document.documentElement.dataset['atithiTheme']).toBe('light');
    expect(localStorage.getItem(ROWS_PER_PAGE_STORAGE_KEY)).toBe('25');
  });

  it('clears saved landing page cache when no default landing page is selected', () => {
    localStorage.setItem(defaultLandingPageStorageKey('user-1'), 'AdminDashboard');
    localStorage.setItem(defaultLandingPageRouteStorageKey('user-1'), '/admin/dashboard');

    service.applyPreferences({ ...preferenceFixture(), defaultLandingPage: null }, 'user-1');

    expect(localStorage.getItem(defaultLandingPageStorageKey('user-1'))).toBeNull();
    expect(localStorage.getItem(defaultLandingPageRouteStorageKey('user-1'))).toBeNull();
  });

  it('uses notification, activity, session, and revoke endpoints with query params', () => {
    service.getNotificationPreferences().subscribe();
    const notificationReq = http.expectOne('/api/v1/user-settings/notification-preferences');
    expect(notificationReq.request.method).toBe('GET');
    notificationReq.flush(overviewFixture().notificationGroups);

    service.saveNotificationPreferenceGroup('BookingAlerts', {
      allowInApp: true,
      allowPush: true,
      allowEmail: false,
      allowSms: true,
      allowWhatsApp: true,
      isMuted: false,
      mutedUntilUtc: null,
      preferredLanguageCode: 'en-IN',
    }).subscribe();
    const saveNotificationReq = http.expectOne('/api/v1/user-settings/notification-preferences/BookingAlerts');
    expect(saveNotificationReq.request.method).toBe('PUT');
    expect(saveNotificationReq.request.body.allowEmail).toBe(false);
    saveNotificationReq.flush(overviewFixture().notificationGroups[0]);

    service.getLoginHistory({ status: 'Failed', pageNumber: 2, pageSize: 5 }).subscribe();
    const historyReq = http.expectOne('/api/v1/user-settings/activity/login-history?status=Failed&pageNumber=2&pageSize=5');
    expect(historyReq.request.method).toBe('GET');
    historyReq.flush({ items: [], totalCount: 0, pageNumber: 2, pageSize: 5 });

    service.getSessions({ status: 'Active', pageNumber: 1, pageSize: 10 }).subscribe();
    const sessionsReq = http.expectOne('/api/v1/user-settings/activity/sessions?status=Active&pageNumber=1&pageSize=10');
    expect(sessionsReq.request.method).toBe('GET');
    sessionsReq.flush({ items: [], totalCount: 0, pageNumber: 1, pageSize: 10 });

    service.revokeSession('session-1', { reason: 'Review' }).subscribe();
    const revokeReq = http.expectOne('/api/v1/user-settings/activity/sessions/session-1/revoke');
    expect(revokeReq.request.method).toBe('POST');
    expect(revokeReq.request.body.reason).toBe('Review');
    revokeReq.flush(null);
  });

  function overviewFixture(): UserSettingsOverview {
    return {
      profile: {
        userId: 'user-1',
        fullName: 'Admin User',
        userName: 'admin',
        email: 'admin@example.com',
        emailConfirmed: true,
        mobileNumber: '+919876543210',
        mobileConfirmed: true,
        profileImageUrl: null,
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
        primaryHotelId: 'hotel-1',
        primaryHotelName: 'Atithi Grand',
        departmentName: 'Administration',
        designation: 'Administrator',
        status: 'Active',
        rowVersion: 'rv-profile',
      },
      security: {
        passwordChangedOnUtc: '2026-06-10T08:30:00Z',
        isMfaEnabled: false,
        accessFailedCount: 0,
        lastLoginOnUtc: '2026-06-14T07:35:00Z',
        lastLoginIpSummary: '103.10.x.x',
        lastLoginDeviceSummary: 'Chrome',
      },
      preferences: preferenceFixture(),
      notificationGroups: [
        {
          groupCode: 'BookingAlerts',
          displayName: 'Booking alerts',
          eventCodes: ['BOOKING_CONFIRMED'],
          allowInApp: true,
          allowPush: true,
          allowEmail: true,
          allowSms: true,
          allowWhatsApp: true,
          isMuted: false,
          mutedUntilUtc: null,
          preferredLanguageCode: 'en-IN',
          isRequired: false,
        },
      ],
      activitySummary: {
        recentFailedLoginCount: 0,
        activeSessionCount: 1,
      },
    };
  }

  function preferenceFixture(): UserDisplayPreference {
    return {
      languageCode: 'mr-IN',
      dateFormat: 'dd-MM-yyyy',
      timeFormat: '12-hour',
      theme: 'Dark',
      defaultLandingPage: 'AdminDashboard',
      rowsPerPage: 10,
      defaultHotelIds: ['hotel-1'],
      rowVersion: 'rv-preferences',
      hotelOptions: [
        { hotelId: 'hotel-1', hotelName: 'Atithi Grand', isPrimaryHotel: true, canAccessHotel: true },
        { hotelId: 'hotel-2', hotelName: 'Lake View', isPrimaryHotel: false, canAccessHotel: true },
      ],
      landingPageOptions: [
        { key: 'AdminDashboard', label: 'Admin dashboard', route: '/admin/dashboard' },
      ],
    };
  }
});
