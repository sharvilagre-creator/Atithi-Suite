import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import type {
  UserSettingsNotificationGroup,
  UserSettingsOverview,
  UserSettingsProfile,
  UserSettingsSession,
} from '../../core/models/user-settings.model';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { TranslationService } from '../../core/services/translation.service';
import { UserSettingsService } from '../../core/services/user-settings.service';
import { UserSettingsPageComponent } from './user-settings-page.component';

describe('UserSettingsPageComponent', () => {
  let fixture: ComponentFixture<UserSettingsPageComponent>;
  let component: UserSettingsPageComponent;
  let service: UserSettingsServiceMock;

  beforeEach(async () => {
    service = createServiceMock();

    await TestBed.configureTestingModule({
      imports: [UserSettingsPageComponent],
      providers: [
        { provide: UserSettingsService, useValue: service },
        {
          provide: AuthService,
          useValue: {
            currentUser: () => ({ userId: 'user-1', name: 'Fallback User' }),
            loadMe: vi.fn(() => of(null)),
          },
        },
        {
          provide: TranslationService,
          useValue: {
            translateOrDefault: (_key: string, fallback: string) => fallback,
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(UserSettingsPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads the settings page and renders protected profile fields as read-only', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    expect(service.getOverview).toHaveBeenCalled();
    expect(component.settings()?.profile.fullName).toBe('Admin User');

    const text = fixture.nativeElement.textContent as string;
    const readOnlyInputs = fixture.nativeElement.querySelectorAll('input[readonly]');

    expect(text).toContain('User Settings');
    expect(text).toContain('Admin User');
    expect(text).toContain('User type');
    expect(text).toContain('Role');
    expect(text).toContain('Property');
    expect(fixture.nativeElement.querySelector('.settings-tabs')).toBeNull();
    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Profile',
      'Security',
      'Preferences',
      'Notifications',
      'Activity',
    ]);
    expect(readOnlyInputs.length).toBeGreaterThanOrEqual(6);
  });

  it('shows overview load errors when settings are unavailable', () => {
    service.getOverview.mockReturnValueOnce(throwError(() => ({ error: { error: 'API unavailable' } })));
    component.settings.set(null);
    component.loadOverview();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Settings unavailable');
    expect(text).toContain('API unavailable');
    expect(text).toContain('Retry');
  });

  it('validates profile form and submits only editable profile fields', () => {
    component.profileForm.controls.fullName.setValue('');
    component.saveProfile();
    expect(service.updateProfile).not.toHaveBeenCalled();

    component.profileForm.patchValue({ fullName: 'Updated User', profileImageUrl: '/profiles/admin.png' });
    component.saveProfile();

    expect(service.updateProfile).toHaveBeenCalledWith({
      fullName: 'Updated User',
      profileImageUrl: '/profiles/admin.png',
      rowVersion: 'rv-profile',
    });
    expect(component.profileForm.get('email')).toBeNull();
    expect(component.profileForm.get('userType')).toBeNull();
    expect(component.profileForm.get('role')).toBeNull();
  });

  it('blocks weak or mismatched passwords and surfaces backend password errors', () => {
    component.setActiveTab('security');
    component.passwordForm.patchValue({
      currentPassword: 'Current@123',
      newPassword: 'weak',
      confirmNewPassword: 'weak',
    });
    component.changePassword();
    expect(service.changePassword).not.toHaveBeenCalled();

    component.passwordForm.patchValue({
      currentPassword: 'Current@123',
      newPassword: 'StrongPass@123',
      confirmNewPassword: 'Different@123',
    });
    component.changePassword();
    expect(service.changePassword).not.toHaveBeenCalled();

    service.changePassword.mockReturnValueOnce(throwError(() => ({ error: { error: 'Current password is invalid.' } })));
    component.passwordForm.patchValue({
      currentPassword: 'Current@123',
      newPassword: 'StrongPass@123',
      confirmNewPassword: 'StrongPass@123',
    });
    component.changePassword();

    expect(service.changePassword).toHaveBeenCalledWith({
      currentPassword: 'Current@123',
      newPassword: 'StrongPass@123',
    });
    expect(component.error()).toBe('Current password is invalid.');
  });

  it('saves language date time theme and landing page preferences', () => {
    component.setActiveTab('preferences');
    component.preferencesForm.patchValue({
      languageCode: 'mr-IN',
      dateFormat: 'yyyy-MM-dd',
      timeFormat: '24-hour',
      theme: 'Dark',
      defaultLandingPage: 'AdminDashboard',
      rowsPerPage: 10,
      defaultHotelIds: ['hotel-1'],
    });

    component.savePreferences();

    expect(service.savePreferences).toHaveBeenCalledWith({
      languageCode: 'mr-IN',
      dateFormat: 'yyyy-MM-dd',
      timeFormat: '24-hour',
      theme: 'Dark',
      defaultLandingPage: 'AdminDashboard',
      rowsPerPage: 10,
      defaultHotelIds: ['hotel-1'],
      rowVersion: 'rv-preferences',
    });
  });

  it('does not submit default hotel ids for non-super-admin users', () => {
    component.settings.update(current => current ? {
      ...current,
      profile: {
        ...current.profile,
        userType: 'Staff',
        roleCodes: ['FRONT_DESK'],
      },
      preferences: {
        ...current.preferences,
        defaultHotelIds: ['hotel-1'],
      },
    } : current);
    component.setActiveTab('preferences');
    component.preferencesForm.patchValue({
      languageCode: 'en-IN',
      dateFormat: 'dd-MM-yyyy',
      timeFormat: '12-hour',
      theme: 'System',
      rowsPerPage: 20,
      defaultHotelIds: ['hotel-1'],
    });

    component.savePreferences();

    expect(service.savePreferences).toHaveBeenCalledWith(expect.objectContaining({
      defaultHotelIds: [],
    }));
  });

  it('loads assigned hotels as the effective default when no hotel ids are saved', () => {
    const hotels = overviewFixture().preferences.hotelOptions;
    component.setActiveTab('preferences');
    component.preferencesForm.controls.defaultHotelIds.setValue([]);

    expect(component.defaultHotelSummary(hotels)).toBe('All assigned hotels');
    expect(component.isDefaultHotelSelected('hotel-1', hotels)).toBe(true);
    expect(component.isDefaultHotelSelected('hotel-2', hotels)).toBe(true);

    component.toggleDefaultHotel('hotel-1', false, hotels);
    expect(component.preferencesForm.controls.defaultHotelIds.value).toEqual(['hotel-2']);
    expect(component.isOnlyDefaultHotelSelected('hotel-2', hotels)).toBe(true);

    component.toggleDefaultHotel('hotel-2', false, hotels);
    expect(component.preferencesForm.controls.defaultHotelIds.value).toEqual(['hotel-2']);
  });

  it('shows an explicit empty state when no assigned hotels are returned', () => {
    component.settings.update(current => current ? {
      ...current,
      preferences: {
        ...current.preferences,
        defaultHotelIds: [],
        hotelOptions: [],
      },
    } : current);
    component.preferencesForm.controls.defaultHotelIds.setValue([]);
    component.setActiveTab('preferences');
    fixture.detectChanges();

    const trigger = fixture.nativeElement.querySelector('.hotel-scope-trigger') as HTMLButtonElement;
    trigger.click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No assigned hotels available');
  });

  it('saves notification toggles while preserving required group metadata', () => {
    component.setActiveTab('notifications');
    const requiredGroup = overviewFixture().notificationGroups[1];

    component.saveNotification(requiredGroup, { allowEmail: false });

    expect(requiredGroup.isRequired).toBe(true);
    expect(service.saveNotificationPreferenceGroup).toHaveBeenCalledWith('SystemAdminAlerts', {
      allowInApp: true,
      allowPush: true,
      allowEmail: false,
      allowSms: true,
      allowWhatsApp: true,
      isMuted: false,
      mutedUntilUtc: null,
      preferredLanguageCode: 'en-IN',
    });
  });

  it('loads activity empty states and revokes another active session', () => {
    component.setActiveTab('activity');

    expect(service.getLoginHistory).toHaveBeenCalledWith({ pageNumber: 1, pageSize: 10 });
    expect(service.getSessions).toHaveBeenCalledWith({ pageNumber: 1, pageSize: 10 });
    expect(component.loginHistory()).toEqual([]);
    expect(component.sessions()).toEqual([]);

    const otherSession: UserSettingsSession = {
      sessionId: 'session-2',
      sessionType: 'AdminWeb',
      status: 'Active',
      startedOnUtc: '2026-06-14T07:35:00Z',
      isCurrent: false,
    };
    component.sessions.set([otherSession]);
    component.revokeSession(otherSession);

    expect(service.revokeSession).toHaveBeenCalledWith('session-2', { reason: 'Revoked from user settings.' });
  });

  it('requests OTP verifies contact change and displays disabled MFA state', () => {
    component.requestContactChange('Email');
    expect(service.requestContactChange).not.toHaveBeenCalled();

    component.emailForm.controls.newValue.setValue('new@example.com');
    component.requestContactChange('Email');
    expect(service.requestContactChange).toHaveBeenCalledWith({
      contactType: 'Email',
      newValue: 'new@example.com',
      deliveryChannel: 'Email',
    });
    expect(component.pendingContact()?.developmentCode).toBe('123456');

    component.verifyForm.controls.code.setValue('123456');
    component.verifyContactChange();

    expect(service.verifyContactChange).toHaveBeenCalledWith('verify-1', { code: '123456' });
    expect(component.settings()?.profile.email).toBe('new@example.com');
    expect(component.verifiedLabel(false)).toBe('Unverified');
    component.setActiveTab('security');
    fixture.detectChanges();
    expect((fixture.nativeElement.textContent as string)).toContain('Disabled');
  });

  function createServiceMock(): UserSettingsServiceMock {
    const overview = overviewFixture();
    return {
      getOverview: vi.fn(() => of(overview)),
      updateProfile: vi.fn((request: { fullName: string; profileImageUrl?: string | null; rowVersion?: string | null }) => of({
        ...overview.profile,
        fullName: request.fullName,
        profileImageUrl: request.profileImageUrl,
      })),
      requestContactChange: vi.fn(() => of({
        verificationId: 'verify-1',
        contactType: 'Email',
        maskedValue: 'n***@example.com',
        deliveryChannel: 'Email',
        expiresOnUtc: '2026-06-14T08:00:00Z',
        deliveryStatus: 'Queued',
        developmentCode: '123456',
      })),
      cancelContactChange: vi.fn(() => of(void 0)),
      verifyContactChange: vi.fn(() => of({
        contactType: 'Email',
        verifiedValue: 'new@example.com',
        verifiedOnUtc: '2026-06-14T08:00:00Z',
        profile: { ...overview.profile, email: 'new@example.com', emailConfirmed: true },
      })),
      getSecurity: vi.fn(() => of(overview.security)),
      getPreferences: vi.fn(() => of(overview.preferences)),
      savePreferences: vi.fn(() => of(overview.preferences)),
      getNotificationPreferences: vi.fn(() => of(overview.notificationGroups)),
      saveNotificationPreferenceGroup: vi.fn((groupCode: string) => of(overview.notificationGroups.find(group => group.groupCode === groupCode)!)),
      getLoginHistory: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 10 })),
      getSessions: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 10 })),
      revokeSession: vi.fn(() => of(void 0)),
      changePassword: vi.fn(() => of(void 0)),
    } as unknown as UserSettingsServiceMock;
  }

  function overviewFixture(): UserSettingsOverview {
    const profile: UserSettingsProfile = {
      userId: 'user-1',
      fullName: 'Admin User',
      userName: 'admin',
      email: 'admin@example.com',
      emailConfirmed: true,
      mobileNumber: '+919876543210',
      mobileConfirmed: false,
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
    };
    const notificationGroups: UserSettingsNotificationGroup[] = [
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
      {
        groupCode: 'SystemAdminAlerts',
        displayName: 'System and admin alerts',
        eventCodes: ['PASSWORD_CHANGED', 'CONTACT_VERIFIED', 'SESSION_REVOKED'],
        allowInApp: true,
        allowPush: true,
        allowEmail: true,
        allowSms: true,
        allowWhatsApp: true,
        isMuted: false,
        mutedUntilUtc: null,
        preferredLanguageCode: 'en-IN',
        isRequired: true,
      },
    ];

    return {
      profile,
      security: {
        passwordChangedOnUtc: '2026-06-10T08:30:00Z',
        isMfaEnabled: false,
        accessFailedCount: 0,
        lastLoginOnUtc: '2026-06-14T07:35:00Z',
        lastLoginIpSummary: '103.10.x.x',
        lastLoginDeviceSummary: 'Chrome',
      },
      preferences: {
        languageCode: 'en-IN',
        dateFormat: 'dd-MM-yyyy',
        timeFormat: '12-hour',
        theme: 'System',
        defaultLandingPage: 'AdminDashboard',
        rowsPerPage: 20,
        defaultHotelIds: ['hotel-1'],
        rowVersion: 'rv-preferences',
        hotelOptions: [
          { hotelId: 'hotel-1', hotelName: 'Atithi Grand', isPrimaryHotel: true, canAccessHotel: true },
          { hotelId: 'hotel-2', hotelName: 'Lake View', isPrimaryHotel: false, canAccessHotel: true },
        ],
        landingPageOptions: [
          { key: 'AdminDashboard', label: 'Admin dashboard', route: '/admin/dashboard' },
        ],
      },
      notificationGroups,
      activitySummary: {
        recentFailedLoginCount: 0,
        activeSessionCount: 1,
      },
    };
  }
});

type UserSettingsServiceMock = {
  [K in keyof Pick<
    UserSettingsService,
    | 'getOverview'
    | 'updateProfile'
    | 'requestContactChange'
    | 'cancelContactChange'
    | 'verifyContactChange'
    | 'getSecurity'
    | 'getPreferences'
    | 'savePreferences'
    | 'getNotificationPreferences'
    | 'saveNotificationPreferenceGroup'
    | 'getLoginHistory'
    | 'getSessions'
    | 'revokeSession'
    | 'changePassword'
  >]: ReturnType<typeof vi.fn>;
};
