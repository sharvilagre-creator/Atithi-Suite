import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  let fixture: ComponentFixture<LoginComponent>;
  let component: LoginComponent;
  let auth: {
    requestCustomerOtp: ReturnType<typeof vi.fn>;
    verifyCustomerOtp: ReturnType<typeof vi.fn>;
    defaultAuthenticatedUrl: ReturnType<typeof vi.fn>;
  };
  let router: {
    navigateByUrl: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    auth = {
      requestCustomerOtp: vi.fn(),
      verifyCustomerOtp: vi.fn(),
      defaultAuthenticatedUrl: vi.fn(() => '/bookings/my'),
    };
    router = {
      navigateByUrl: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap({}) } },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
  });

  it('requests an OTP for customer email login', () => {
    auth.requestCustomerOtp.mockReturnValue(of({
      otpRequestId: 'otp-1',
      expiresOnUtc: new Date().toISOString(),
      deliveryStatus: 'Queued',
    }));

    component.identifier = 'guest@example.com';
    component.submit();

    expect(auth.requestCustomerOtp).toHaveBeenCalledWith({
      purpose: 'Login',
      email: 'guest@example.com',
      mobileNumber: undefined,
    });
    expect(component.step()).toBe('verify');
    expect(component.loading()).toBe(false);
  });

  it('verifies OTP and navigates to customer bookings', () => {
    auth.verifyCustomerOtp.mockReturnValue(of({
      accessToken: 'token',
      user: {
        userId: 'customer-user',
        fullName: 'Customer Guest',
        email: 'guest@example.com',
        userType: 'Customer',
        roles: ['Customer'],
        roleCodes: ['CUSTOMER'],
      },
    }));

    component.step.set('verify');
    component['otpRequestId'] = 'otp-1';
    component.otp = '123456';
    component.submit();

    expect(auth.verifyCustomerOtp).toHaveBeenCalledWith({
      otpRequestId: 'otp-1',
      otp: '123456',
    });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/bookings/my');
  });

  it('shows backend OTP errors', () => {
    auth.requestCustomerOtp.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 400,
      error: { error: 'Identifier is required.' },
    })));

    component.identifier = 'guest@example.com';
    component.submit();

    expect(component.error()).toBe('Identifier is required.');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });
});
