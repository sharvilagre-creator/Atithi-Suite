import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import type { CustomerNotificationPreferences, CustomerProfile } from '../../core/models/customer-api.model';
import { CustomerProfileService } from '../../core/services/customer-profile.service';
import { ProfileComponent } from './profile.component';

describe('ProfileComponent', () => {
  let fixture: ComponentFixture<ProfileComponent>;
  let component: ProfileComponent;
  let profileService: {
    getProfile: ReturnType<typeof vi.fn>;
    notificationPreferences: ReturnType<typeof vi.fn>;
    updateProfile: ReturnType<typeof vi.fn>;
    updateLanguage: ReturnType<typeof vi.fn>;
    updateNotificationPreferences: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    profileService = {
      getProfile: vi.fn(() => of(profile())),
      notificationPreferences: vi.fn(() => of(preferences())),
      updateProfile: vi.fn(() => of(profile({ firstName: 'Asha', preferredLanguageCode: 'mr-IN' }))),
      updateLanguage: vi.fn(() => of(profile({ preferredLanguageCode: 'mr-IN' }))),
      updateNotificationPreferences: vi.fn(() => of(preferences({ allowSms: false, preferredLanguageCode: 'mr-IN' }))),
    };

    await TestBed.configureTestingModule({
      imports: [ProfileComponent],
      providers: [
        { provide: CustomerProfileService, useValue: profileService },
      ],
    }).compileComponents();
  });

  function createComponent() {
    fixture = TestBed.createComponent(ProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  it('shows loading until customer profile data is loaded', () => {
    const profileSubject = new Subject<CustomerProfile>();
    const preferencesSubject = new Subject<CustomerNotificationPreferences>();
    profileService.getProfile.mockReturnValue(profileSubject.asObservable());
    profileService.notificationPreferences.mockReturnValue(preferencesSubject.asObservable());

    createComponent();

    expect(component.loading()).toBe(true);
    expect(fixture.nativeElement.querySelector('[data-testid="profile-loading"]')).not.toBeNull();

    profileSubject.next(profile({ firstName: 'Asha' }));
    profileSubject.complete();
    preferencesSubject.next(preferences({ allowWhatsApp: true }));
    preferencesSubject.complete();
    fixture.detectChanges();

    expect(component.loading()).toBe(false);
    expect(component.form.controls.firstName.value).toBe('Asha');
    expect(fixture.nativeElement.textContent).toContain('Asha Patel');
  });

  it('shows an unauthorized load state when the customer token is rejected', () => {
    profileService.getProfile.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 401 })));

    createComponent();
    fixture.detectChanges();

    expect(component.loading()).toBe(false);
    expect(component.error()).toBe('Please sign in again to view your profile.');
    expect(fixture.nativeElement.querySelector('[data-testid="profile-error"]')?.textContent).toContain('Please sign in again');
  });

  it('validates required fields before saving', () => {
    createComponent();

    component.form.patchValue({ firstName: '', mobileNumber: '' });
    component.save();

    expect(component.error()).toBe('Complete the required profile fields.');
    expect(profileService.updateProfile).not.toHaveBeenCalled();
  });

  it('saves profile, language, and notification preferences', () => {
    createComponent();

    component.form.patchValue({
      firstName: 'Asha',
      lastName: 'Patel',
      email: 'asha@example.com',
      mobileNumber: '+919876543210',
      preferredCurrency: 'INR',
      preferredLanguageCode: 'mr-IN',
      allowSms: false,
      marketingMessages: true,
    });
    component.save();

    expect(profileService.updateProfile).toHaveBeenCalledWith({
      firstName: 'Asha',
      lastName: 'Patel',
      email: 'asha@example.com',
      mobileNumber: '+919876543210',
      preferredCurrency: 'INR',
      address: profile().address,
    });
    expect(profileService.updateLanguage).toHaveBeenCalledWith({ preferredLanguageCode: 'mr-IN' });
    expect(profileService.updateNotificationPreferences).toHaveBeenCalledWith({
      allowEmail: true,
      allowSms: false,
      allowWhatsApp: true,
      allowPush: true,
      bookingUpdates: true,
      paymentUpdates: true,
      marketingMessages: true,
      preferredLanguageCode: 'mr-IN',
    });
    expect(component.saved()).toBe(true);
    expect(component.error()).toBe('');
  });

  it('shows save errors from the customer profile API', () => {
    profileService.updateProfile.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { message: 'Profile request is invalid.' },
    })));
    createComponent();

    component.save();

    expect(component.saved()).toBe(false);
    expect(component.error()).toBe('Profile request is invalid.');
    expect(profileService.updateProfile).toHaveBeenCalled();
  });

  function profile(overrides: Partial<CustomerProfile> = {}): CustomerProfile {
    return {
      customerId: 'customer-1',
      userId: 'user-1',
      firstName: 'Asha',
      lastName: 'Patel',
      email: 'asha@example.com',
      mobileNumber: '+919876543210',
      preferredCurrency: 'INR',
      preferredLanguageCode: 'en-IN',
      address: { city: 'Pune', state: 'Maharashtra', country: 'India', postalCode: '411001' },
      ...overrides,
    };
  }

  function preferences(overrides: Partial<CustomerNotificationPreferences> = {}): CustomerNotificationPreferences {
    return {
      allowEmail: true,
      allowSms: true,
      allowWhatsApp: true,
      allowPush: true,
      bookingUpdates: true,
      paymentUpdates: true,
      marketingMessages: false,
      preferredLanguageCode: 'en-IN',
      ...overrides,
    };
  }
});
