import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    localStorage.clear();
    router = { navigate: vi.fn() };

    TestBed.configureTestingModule({
      providers: [
        AuthService,
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Router, useValue: router },
      ],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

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
    expect(service.currentHotelName()).toBe('Atithi Grand');
  });

  it('updates the selected hotel context for the active session', () => {
    service.currentUser.set({
      userId: 'admin-user',
      name: 'Admin User',
      role: 'Admin',
      roles: ['Admin'],
      roleCodes: ['SUPER_ADMIN'],
      userType: 'SuperAdmin',
      permissions: [],
      hotels: [
        { hotelId: 'hotel-1', hotelName: 'Atithi Grand', canAccessHotel: true, isPrimaryHotel: true },
      ],
      menus: [],
      selectedHotelId: 'hotel-1',
      selectedHotelName: 'Atithi Grand',
      accessToken: 'staff-token',
    });

    service.setSelectedHotelContext('hotel-7', 'Blue Harbor Residency');

    expect(service.currentUser()?.selectedHotelId).toBe('hotel-7');
    expect(service.currentUser()?.selectedHotelName).toBe('Blue Harbor Residency');
    expect(service.currentHotelName()).toBe('Blue Harbor Residency');
  });

  it('keeps the saved hotel scope after reloading the current user profile', () => {
    service.currentUser.set({
      userId: 'admin-user',
      name: 'Admin User',
      role: 'Admin',
      roles: ['Admin'],
      roleCodes: ['SUPER_ADMIN'],
      userType: 'SuperAdmin',
      permissions: [],
      hotels: [
        { hotelId: 'hotel-1', hotelName: 'Atithi Grand', canAccessHotel: true, isPrimaryHotel: true },
        { hotelId: 'hotel-2', hotelName: 'Lake View', canAccessHotel: true, isPrimaryHotel: false },
      ],
      menus: [],
      selectedHotelId: 'hotel-1',
      selectedHotelName: 'Atithi Grand',
      accessToken: 'staff-token',
    });

    service.applyHotelScope(['hotel-2'], [
      { hotelId: 'hotel-1', hotelName: 'Atithi Grand', canAccessHotel: true, isPrimaryHotel: true },
      { hotelId: 'hotel-2', hotelName: 'Lake View', canAccessHotel: true, isPrimaryHotel: false },
    ]);

    expect(service.currentUser()?.hotels.map(hotel => hotel.hotelId)).toEqual(['hotel-2']);

    service.loadMe().subscribe();
    const req = http.expectOne('/api/v1/auth/me');
    req.flush({
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@example.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
        permissions: [],
        hotels: [
          { hotelId: 'hotel-1', hotelName: 'Atithi Grand', canAccessHotel: true, isPrimaryHotel: true },
          { hotelId: 'hotel-2', hotelName: 'Lake View', canAccessHotel: true, isPrimaryHotel: false },
        ],
        menus: [],
      },
    });

    expect(service.currentUser()?.hotels.map(hotel => hotel.hotelId)).toEqual(['hotel-2']);
    expect(service.currentUser()?.selectedHotelId).toBe('hotel-2');
  });

  it('uses the saved landing page key and ignores a stale cached route', () => {
    localStorage.setItem('atithi.defaultLandingPage.admin-user', 'AdminDashboard');
    localStorage.setItem('atithi.defaultLandingPage.admin-user.route', '/admin/users');
    service.currentUser.set({
      userId: 'admin-user',
      name: 'Admin User',
      role: 'Admin',
      roles: ['Admin'],
      roleCodes: ['SUPER_ADMIN'],
      userType: 'SuperAdmin',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'staff-token',
    });

    expect(service.defaultAuthenticatedUrl()).toBe('/admin/dashboard');
  });

  it('does not store a staff session when MFA is still required', () => {
    service.login({ email: 'admin@atithisuite.com', password: 'Admin@1234' }).subscribe();

    const req = http.expectOne('/api/v1/auth/staff/login');
    req.flush({
      accessToken: '',
      mfaRequired: true,
      mfaChallengeId: 'challenge-1',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
      },
    });

    expect(service.isAuthenticated()).toBe(false);
    expect(service.accessToken()).toBeNull();
  });

  it('verifies staff MFA through the v1 endpoint and stores access context', () => {
    service.verifyStaffMfa({ mfaChallengeId: 'challenge-1', code: '123456' }).subscribe();

    const req = http.expectOne('/api/v1/auth/staff/mfa/verify');
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.body).toEqual({ mfaChallengeId: 'challenge-1', code: '123456' });
    req.flush({
      accessToken: 'token',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
        permissions: ['dashboard.view'],
        hotels: [],
        menus: [],
      },
    });

    expect(service.isAuthenticated()).toBe(true);
    expect(service.accessToken()).toBe('token');
  });

  it('requests and verifies customer OTP through customer auth endpoints', () => {
    service.requestCustomerOtp({ purpose: 'Login', email: 'guest@example.com' }).subscribe(result => {
      expect(result.otpRequestId).toBe('otp-1');
    });

    const requestOtp = http.expectOne('/api/v1/customer/auth/request-otp');
    expect(requestOtp.request.method).toBe('POST');
    requestOtp.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: { otpRequestId: 'otp-1', expiresOnUtc: new Date().toISOString(), deliveryStatus: 'Queued' },
    });

    service.verifyCustomerOtp({ otpRequestId: 'otp-1', otp: '123456' }).subscribe();

    const verifyOtp = http.expectOne('/api/v1/customer/auth/verify-otp');
    expect(verifyOtp.request.method).toBe('POST');
    expect(verifyOtp.request.withCredentials).toBe(true);
    verifyOtp.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        accessToken: 'customer-token',
        user: {
          userId: 'customer-user',
          fullName: 'Customer Guest',
          email: 'guest@example.com',
          userType: 'Customer',
          roles: ['Customer'],
          roleCodes: ['CUSTOMER'],
        },
      },
    });

    expect(service.isCustomer()).toBe(true);
    expect(service.defaultAuthenticatedUrl()).toBe('/bookings/my');
  });

  it('loads the current customer through the customer envelope and preserves the token', () => {
    service.currentUser.set({
      userId: 'customer-user',
      name: 'Customer Guest',
      role: 'Customer',
      roles: ['Customer'],
      roleCodes: ['CUSTOMER'],
      userType: 'Customer',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'customer-token',
    });

    service.loadMe().subscribe();

    const req = http.expectOne('/api/v1/customer/me');
    expect(req.request.method).toBe('GET');
    req.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        user: {
          userId: 'customer-user',
          firstName: 'Asha',
          lastName: 'Patel',
          fullName: 'Asha Patel',
          email: 'asha@example.com',
          userType: 'Customer',
          roles: ['Customer'],
          roleCodes: ['CUSTOMER'],
          permissions: ['customer.api.access'],
        },
      },
    });

    expect(service.accessToken()).toBe('customer-token');
    expect(service.currentUser()?.name).toBe('Asha Patel');
    expect(service.hasPermission('customer.api.access')).toBe(true);
  });

  it('logs staff out to the admin login screen', () => {
    service.currentUser.set({
      userId: 'admin-user',
      name: 'Admin User',
      role: 'Admin',
      roles: ['Admin'],
      roleCodes: ['SUPER_ADMIN'],
      userType: 'SuperAdmin',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'staff-token',
    });

    service.logout().subscribe();

    const req = http.expectOne('/api/v1/auth/staff/logout');
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    req.flush({});

    expect(service.currentUser()).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/auth/admin-login']);
  });

  it('logs customers out to the customer login screen', () => {
    service.currentUser.set({
      userId: 'customer-user',
      name: 'Customer Guest',
      role: 'Customer',
      roles: ['Customer'],
      roleCodes: ['CUSTOMER'],
      userType: 'Customer',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'customer-token',
    });

    service.logout().subscribe();

    const req = http.expectOne('/api/v1/customer/auth/logout');
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    req.flush({});

    expect(service.currentUser()).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/auth/login']);
  });

  it('refreshes customer sessions through the customer auth endpoint envelope', () => {
    service.currentUser.set({
      userId: 'customer-user',
      name: 'Customer Guest',
      role: 'Customer',
      roles: ['Customer'],
      roleCodes: ['CUSTOMER'],
      userType: 'Customer',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'old-token',
    });

    service.refresh().subscribe();

    const req = http.expectOne('/api/v1/customer/auth/refresh');
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    req.flush({
      success: true,
      message: '',
      messageCode: 'OK',
      data: {
        accessToken: 'new-customer-token',
        user: {
          userId: 'customer-user',
          fullName: 'Customer Guest',
          email: 'guest@example.com',
          userType: 'Customer',
          roles: ['Customer'],
          roleCodes: ['CUSTOMER'],
        },
      },
    });

    expect(service.accessToken()).toBe('new-customer-token');
    expect(service.isCustomer()).toBe(true);
  });

  it('surfaces customer OTP error envelopes', () => {
    const error = vi.fn();
    service.requestCustomerOtp({ purpose: 'Login', mobileNumber: '+919876543210' }).subscribe({ next: vi.fn(), error });

    const req = http.expectOne('/api/v1/customer/auth/request-otp');
    req.flush({
      success: false,
      message: 'Too many requests.',
      messageCode: 'RATE_LIMITED',
      errors: {},
      traceId: 'trace-otp',
    }, { status: 429, statusText: 'Too Many Requests' });

    expect(error).toHaveBeenCalled();
    expect(error.mock.calls[0][0].status).toBe(429);
    expect(error.mock.calls[0][0].error.messageCode).toBe('RATE_LIMITED');
  });

  it('requests staff password reset through the v1 staff auth endpoint', () => {
    service.requestStaffPasswordReset({ identifier: 'admin@atithisuite.com' }).subscribe(result => {
      expect(result.deliveryStatus).toBe('Queued');
    });

    const req = http.expectOne('/api/v1/auth/staff/forgot-password');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ identifier: 'admin@atithisuite.com' });
    req.flush({ deliveryStatus: 'Queued' });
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
