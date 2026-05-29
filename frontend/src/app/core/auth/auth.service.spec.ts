import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        AuthService,
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Router, useValue: { navigate: vi.fn() } },
      ],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('logs staff in through the v1 staff auth endpoint and stores access context', () => {
    service.login({ email: 'admin@atithisuite.com', password: 'Admin@1234' }).subscribe();

    const req = http.expectOne('/api/v1/auth/staff/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    req.flush({
      accessToken: 'token',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
        permissions: ['payment.refund'],
        hotels: [{ hotelId: 'hotel-1', hotelName: 'Atithi Grand', canAccessHotel: true, isPrimaryHotel: true }],
        menus: [],
      },
    });

    expect(service.accessToken()).toBe('token');
    expect(service.hasPermission('payment.refund')).toBe(true);
    expect(service.canAccessHotel('hotel-1')).toBe(true);
    expect(service.defaultAuthenticatedUrl()).toBe('/admin/dashboard');
  });

  it('requests and verifies customer OTP through customer auth endpoints', () => {
    service.requestCustomerOtp({ purpose: 'Login', email: 'guest@example.com' }).subscribe(result => {
      expect(result.otpRequestId).toBe('otp-1');
    });

    const requestOtp = http.expectOne('/api/v1/customer/auth/request-otp');
    expect(requestOtp.request.method).toBe('POST');
    requestOtp.flush({ otpRequestId: 'otp-1', expiresOnUtc: new Date().toISOString(), deliveryStatus: 'Queued' });

    service.verifyCustomerOtp({ otpRequestId: 'otp-1', otp: '123456' }).subscribe();

    const verifyOtp = http.expectOne('/api/v1/customer/auth/verify-otp');
    expect(verifyOtp.request.method).toBe('POST');
    expect(verifyOtp.request.withCredentials).toBe(true);
    verifyOtp.flush({
      accessToken: 'customer-token',
      user: {
        userId: 'customer-user',
        fullName: 'Customer Guest',
        email: 'guest@example.com',
        userType: 'Customer',
        roles: ['Customer'],
        roleCodes: ['CUSTOMER'],
      },
    });

    expect(service.isCustomer()).toBe(true);
    expect(service.defaultAuthenticatedUrl()).toBe('/bookings/my');
  });

  it('routes housekeeping staff to their cleaning task queue by default', () => {
    service.login({ email: 'staff@atithisuite.com', password: 'Staff@1234' }).subscribe();

    const req = http.expectOne('/api/v1/auth/staff/login');
    req.flush({
      accessToken: 'staff-token',
      user: {
        userId: 'staff-user',
        fullName: 'Anita Desk',
        email: 'staff@atithisuite.com',
        userType: 'Staff',
        roles: ['Housekeeping Staff'],
        roleCodes: ['HOUSEKEEPING_STAFF'],
        permissions: ['housekeeping.task.update', 'housekeeping.task.start', 'housekeeping.task.complete'],
        hotels: [{ hotelId: 'hotel-1', hotelName: 'Atithi Grand', canAccessHotel: true, isPrimaryHotel: true }],
        menus: [],
      },
    });

    expect(service.defaultAuthenticatedUrl()).toBe('/admin/housekeeping-maintenance/tasks');
  });

  it('routes generic staff with housekeeping permissions to the cleaning task queue', () => {
    service.login({ email: 'anita@atithisuite.com', password: 'Staff@1234' }).subscribe();

    const req = http.expectOne('/api/v1/auth/staff/login');
    req.flush({
      accessToken: 'staff-token',
      user: {
        userId: 'staff-user',
        fullName: 'Anita Desk',
        email: 'anita@atithisuite.com',
        userType: 'Staff',
        roles: ['Staff'],
        roleCodes: ['STAFF'],
        permissions: ['booking.view', 'housekeeping.task.update', 'housekeeping.task.start', 'housekeeping.task.complete'],
        hotels: [{ hotelId: 'hotel-1', hotelName: 'Atithi Grand', canAccessHotel: true, isPrimaryHotel: true }],
        menus: [],
      },
    });

    expect(service.defaultAuthenticatedUrl()).toBe('/admin/housekeeping-maintenance/tasks');
  });
});
