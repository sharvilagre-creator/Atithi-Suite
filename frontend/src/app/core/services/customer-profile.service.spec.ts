import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CustomerProfileService } from './customer-profile.service';

describe('CustomerProfileService', () => {
  let service: CustomerProfileService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CustomerProfileService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads and updates only customer profile route through envelopes', () => {
    service.getProfile().subscribe(profile => {
      expect(profile.firstName).toBe('Asha');
      expect(profile.address?.city).toBe('Pune');
    });
    const get = http.expectOne('/api/v1/customer/profile');
    expect(get.request.method).toBe('GET');
    get.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        customerId: 'customer-1',
        userId: 'user-1',
        firstName: 'Asha',
        lastName: 'Patel',
        email: 'asha@example.com',
        mobileNumber: '+919876543210',
        preferredCurrency: 'INR',
        preferredLanguageCode: 'en-IN',
        address: { city: 'Pune', state: 'Maharashtra', country: 'India', postalCode: '411001' },
      },
    });

    service.updateProfile({
      firstName: ' Asha ',
      lastName: ' Patel ',
      email: ' asha@example.com ',
      mobileNumber: ' +919876543210 ',
      preferredCurrency: ' inr ',
      address: { city: ' Mumbai ', state: ' Maharashtra ', country: ' India ', postalCode: ' 400001 ' },
    }).subscribe(profile => expect(profile.preferredCurrency).toBe('INR'));

    const update = http.expectOne('/api/v1/customer/profile');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body.firstName).toBe('Asha');
    expect(update.request.body.preferredCurrency).toBe('INR');
    expect(update.request.body.address.city).toBe('Mumbai');
    update.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        customerId: 'customer-1',
        userId: 'user-1',
        firstName: 'Asha',
        lastName: 'Patel',
        email: 'asha@example.com',
        mobileNumber: '+919876543210',
        preferredCurrency: 'INR',
        preferredLanguageCode: 'en-IN',
        address: { city: 'Mumbai', state: 'Maharashtra', country: 'India', postalCode: '400001' },
      },
    });
  });

  it('updates preferred language with normalized customer payload', () => {
    service.updateLanguage({ preferredLanguageCode: ' mr-IN ' }).subscribe(profile => {
      expect(profile.preferredLanguageCode).toBe('mr-IN');
    });

    const req = http.expectOne('/api/v1/customer/language');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ preferredLanguageCode: 'mr-IN' });
    req.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        customerId: 'customer-1',
        userId: 'user-1',
        firstName: 'Asha',
        mobileNumber: '+919876543210',
        preferredCurrency: 'INR',
        preferredLanguageCode: 'mr-IN',
      },
    });
  });

  it('loads and updates notification preferences through customer routes', () => {
    service.notificationPreferences().subscribe(preferences => {
      expect(preferences.allowWhatsApp).toBe(true);
      expect(preferences.preferredLanguageCode).toBe('en-IN');
    });

    const get = http.expectOne('/api/v1/customer/notification-preferences');
    expect(get.request.method).toBe('GET');
    get.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        allowEmail: true,
        allowSms: true,
        allowWhatsApp: true,
        allowPush: false,
        bookingUpdates: true,
        paymentUpdates: true,
        marketingMessages: false,
        preferredLanguageCode: 'en-IN',
      },
    });

    service.updateNotificationPreferences({
      allowEmail: true,
      allowSms: false,
      allowWhatsApp: true,
      allowPush: false,
      bookingUpdates: true,
      paymentUpdates: false,
      marketingMessages: true,
      preferredLanguageCode: ' mr-IN ',
    }).subscribe(preferences => {
      expect(preferences.paymentUpdates).toBe(false);
      expect(preferences.preferredLanguageCode).toBe('mr-IN');
    });

    const update = http.expectOne('/api/v1/customer/notification-preferences');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body.allowSms).toBe(false);
    expect(update.request.body.marketingMessages).toBe(true);
    expect(update.request.body.preferredLanguageCode).toBe('mr-IN');
    update.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        allowEmail: true,
        allowSms: false,
        allowWhatsApp: true,
        allowPush: false,
        bookingUpdates: true,
        paymentUpdates: false,
        marketingMessages: true,
        preferredLanguageCode: 'mr-IN',
      },
    });
  });

  it('surfaces customer profile validation envelopes', () => {
    const error = vi.fn();
    service.updateProfile({
      firstName: 'Asha',
      mobileNumber: '+919876543210',
      preferredCurrency: 'INR',
    }).subscribe({ next: vi.fn(), error });

    const req = http.expectOne('/api/v1/customer/profile');
    req.flush({
      success: false,
      message: 'Profile request is invalid.',
      messageCode: 'VALIDATION_ERROR',
      errors: { request: ['Customer profile cannot update staff/internal fields: role.'] },
      traceId: 'trace-profile',
    }, { status: 400, statusText: 'Bad Request' });

    expect(error).toHaveBeenCalled();
    expect(error.mock.calls[0][0].status).toBe(400);
    expect(error.mock.calls[0][0].error.messageCode).toBe('VALIDATION_ERROR');
    expect(error.mock.calls[0][0].error.errors.request[0]).toContain('role');
  });
});
