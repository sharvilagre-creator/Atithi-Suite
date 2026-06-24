import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { Subject, of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { AdminLoginComponent } from './admin-login.component';

describe('AdminLoginComponent', () => {
  let fixture: ComponentFixture<AdminLoginComponent>;
  let component: AdminLoginComponent;
  let auth: {
    login: ReturnType<typeof vi.fn>;
    verifyStaffMfa: ReturnType<typeof vi.fn>;
    defaultAuthenticatedUrl: ReturnType<typeof vi.fn>;
  };
  let router: {
    navigateByUrl: ReturnType<typeof vi.fn>;
  };
  let routeStub: {
    snapshot: {
      queryParamMap: ReturnType<typeof convertToParamMap>;
    };
  };

  beforeEach(async () => {
    auth = {
      login: vi.fn(),
      verifyStaffMfa: vi.fn(),
      defaultAuthenticatedUrl: vi.fn(() => '/admin/dashboard'),
    };
    router = {
      navigateByUrl: vi.fn(),
    };
    routeStub = {
      snapshot: { queryParamMap: convertToParamMap({}) },
    };

    await TestBed.configureTestingModule({
      imports: [AdminLoginComponent],
      providers: [
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
        { provide: ActivatedRoute, useValue: routeStub },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminLoginComponent);
    component = fixture.componentInstance;
  });

  it('submits staff credentials through the auth service', () => {
    auth.login.mockReturnValue(of({
      accessToken: 'token',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
      },
    }));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'Admin@1234',
    });
    component.submit();

    expect(auth.login).toHaveBeenCalledWith({
      email: 'admin@atithisuite.com',
      password: 'Admin@1234',
    });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/dashboard');
  });

  it('accepts username-style owner identifiers and trims whitespace before login', () => {
    auth.login.mockReturnValue(of({
      accessToken: 'token',
      user: {
        userId: 'owner-user',
        fullName: 'Owner User',
        email: 'owner@AtithiSuite_V1.com',
        userType: 'Owner',
        roles: ['Owner'],
        roleCodes: ['OWNER'],
      },
    }));

    component.form.setValue({
      email: ' owner@AtithiSuite_V1.com ',
      password: 'Owner@1234',
    });
    component.submit();

    expect(auth.login).toHaveBeenCalledWith({
      email: 'owner@AtithiSuite_V1.com',
      password: 'Owner@1234',
    });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/dashboard');
  });

  it('redirects to a safe admin or owner return URL after login', () => {
    routeStub.snapshot.queryParamMap = convertToParamMap({
      returnUrl: '/owner/dashboard?tab=properties',
    });
    auth.login.mockReturnValue(of({
      accessToken: 'token',
      user: {
        userId: 'owner-user',
        fullName: 'Owner User',
        email: 'owner@atithisuite.com',
        userType: 'Owner',
        roles: ['Owner'],
        roleCodes: ['OWNER'],
      },
    }));

    component.form.setValue({
      email: 'owner@atithisuite.com',
      password: 'Owner@1234',
    });
    component.submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/owner/dashboard?tab=properties');
  });

  it('falls back to the authenticated default for unsafe return URLs', () => {
    routeStub.snapshot.queryParamMap = convertToParamMap({
      returnUrl: 'https://evil.example/phish',
    });
    auth.login.mockReturnValue(of({
      accessToken: 'token',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
      },
    }));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'Admin@1234',
    });
    component.submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/dashboard');
  });

  it('does not redirect admin login to customer or scheme-relative return URLs', () => {
    routeStub.snapshot.queryParamMap = convertToParamMap({
      returnUrl: '//evil.example',
    });
    auth.login.mockReturnValue(of({
      accessToken: 'token',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
      },
    }));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'Admin@1234',
    });
    component.submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/dashboard');

    router.navigateByUrl.mockClear();
    routeStub.snapshot.queryParamMap = convertToParamMap({
      returnUrl: '/bookings/my',
    });
    component.submit();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/dashboard');
  });

  it('does not navigate when additional verification is required', () => {
    auth.login.mockReturnValue(of({
      accessToken: '',
      mfaRequired: true,
      mfaChallengeId: 'challenge-1',
      developmentMfaCode: '123456',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
      },
    }));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'Admin@1234',
    });
    component.submit();

    expect(component.mfaPending()).toBe(true);
    expect(component.mfaChallengeId()).toBe('challenge-1');
    expect(component.mfaDevelopmentCode()).toBe('123456');
    expect(component.error()).toBeNull();
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('verifies the MFA challenge before navigating', () => {
    auth.login.mockReturnValue(of({
      accessToken: '',
      mfaRequired: true,
      mfaChallengeId: 'challenge-1',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: [],
        roleCodes: [],
      },
    }));
    auth.verifyStaffMfa.mockReturnValue(of({
      accessToken: 'token',
      user: {
        userId: 'admin-user',
        fullName: 'Admin User',
        email: 'admin@atithisuite.com',
        userType: 'SuperAdmin',
        roles: ['Admin'],
        roleCodes: ['SUPER_ADMIN'],
      },
    }));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'Admin@1234',
    });
    component.submit();
    component.mfaForm.setValue({ code: '654321' });
    component.verifyMfa();

    expect(auth.verifyStaffMfa).toHaveBeenCalledWith({
      mfaChallengeId: 'challenge-1',
      code: '654321',
    });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/admin/dashboard');
  });

  it('shows a validation message when required login fields are missing', () => {
    component.form.setValue({
      email: '',
      password: '',
    });
    component.submit();

    expect(component.error()).toBe('Enter your username or email and password.');
    expect(auth.login).not.toHaveBeenCalled();
  });

  it('associates labels and validation errors with the login inputs', () => {
    fixture.detectChanges();

    const emailLabel: HTMLLabelElement = fixture.nativeElement.querySelector('label[for="admin-login-email"]');
    const passwordLabel: HTMLLabelElement = fixture.nativeElement.querySelector('label[for="admin-login-password"]');
    const emailInput: HTMLInputElement = fixture.nativeElement.querySelector('#admin-login-email');
    const passwordInput: HTMLInputElement = fixture.nativeElement.querySelector('#admin-login-password');

    expect(emailLabel.textContent).toContain('Username / Email');
    expect(passwordLabel.textContent).toContain('Password');
    expect(emailInput.name).toBe('username');
    expect(passwordInput.name).toBe('current-password');
    expect(emailInput.getAttribute('aria-invalid')).toBeNull();
    expect(passwordInput.getAttribute('aria-invalid')).toBeNull();

    component.form.setValue({
      email: '',
      password: '',
    });
    component.submit();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#admin-login-error')?.getAttribute('role')).toBe('alert');
    expect(emailInput.getAttribute('aria-invalid')).toBe('true');
    expect(passwordInput.getAttribute('aria-invalid')).toBe('true');
    expect(emailInput.getAttribute('aria-describedby')).toBe('admin-login-error admin-login-email-error');
    expect(passwordInput.getAttribute('aria-describedby')).toBe('admin-login-error admin-login-password-error');
  });

  it('links the Caps Lock warning to the password field', () => {
    fixture.detectChanges();
    const passwordInput: HTMLInputElement = fixture.nativeElement.querySelector('#admin-login-password');

    component.updateCapsLock({
      getModifierState: (key: string) => key === 'CapsLock',
    } as unknown as KeyboardEvent);
    fixture.detectChanges();

    expect(passwordInput.getAttribute('aria-describedby')).toContain('admin-login-caps-lock-warning');
  });

  it('toggles password visibility and uses current password autocomplete', () => {
    fixture.detectChanges();

    const passwordInput: HTMLInputElement = fixture.nativeElement.querySelector('input[autocomplete="current-password"]');
    const toggle: HTMLButtonElement = fixture.nativeElement.querySelector('.legacy-password-toggle');

    expect(passwordInput.type).toBe('password');
    expect(toggle.getAttribute('aria-label')).toBe('Show password');
    expect(toggle.querySelector('svg')).not.toBeNull();
    expect(toggle.textContent?.trim()).toBe('');

    toggle.click();
    fixture.detectChanges();

    expect(passwordInput.type).toBe('text');
    expect(toggle.getAttribute('aria-label')).toBe('Hide password');
    expect(toggle.querySelector('svg')).not.toBeNull();
    expect(toggle.textContent?.trim()).toBe('');
  });

  it('keeps the action arrow inside the submit button', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.legacy-login-title .legacy-login-arrow')).toBeNull();
    expect(fixture.nativeElement.querySelector('.legacy-login-button .legacy-login-button-icon')).not.toBeNull();
  });

  it('shows a Caps Lock warning for the password field', () => {
    component.updateCapsLock({
      getModifierState: (key: string) => key === 'CapsLock',
    } as unknown as KeyboardEvent);
    fixture.detectChanges();

    expect(component.capsLockOn()).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Caps Lock is on.');

    component.clearCapsLock();
    fixture.detectChanges();

    expect(component.capsLockOn()).toBe(false);
    expect(fixture.nativeElement.textContent).not.toContain('Caps Lock is on.');
  });

  it('ignores keyup events that do not expose getModifierState', () => {
    component.updateCapsLock({} as KeyboardEvent);

    expect(component.capsLockOn()).toBe(false);
  });

  it('shows a signing in state while login is in progress', () => {
    const login$ = new Subject<unknown>();
    auth.login.mockReturnValue(login$);
    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'Admin@1234',
    });

    component.submit();
    fixture.detectChanges();

    const submitButton: HTMLButtonElement = fixture.nativeElement.querySelector('.legacy-login-button');
    expect(submitButton.disabled).toBe(true);
    expect(submitButton.textContent?.trim()).toBe('SIGNING IN...');

    login$.complete();
    fixture.detectChanges();

    expect(component.loading()).toBe(false);
  });

  it('shows safe login errors without echoing backend details', () => {
    auth.login.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 401,
      error: { error: 'Invalid credentials or account is locked.' },
    })));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'wrong-password',
    });
    component.submit();

    expect(component.error()).toBe('Unable to sign in. Check your credentials or contact your administrator.');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('shows a throttling message for rate-limited sign-in attempts', () => {
    auth.login.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 429 })));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'wrong-password',
    });
    component.submit();

    expect(component.error()).toBe('Too many sign-in attempts. Please wait before trying again.');
  });
});
