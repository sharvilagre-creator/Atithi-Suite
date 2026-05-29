import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { AdminLoginComponent } from './admin-login.component';

describe('AdminLoginComponent', () => {
  let fixture: ComponentFixture<AdminLoginComponent>;
  let component: AdminLoginComponent;
  let auth: {
    login: ReturnType<typeof vi.fn>;
    defaultAuthenticatedUrl: ReturnType<typeof vi.fn>;
  };
  let router: {
    navigateByUrl: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    auth = {
      login: vi.fn(),
      defaultAuthenticatedUrl: vi.fn(() => '/admin/dashboard'),
    };
    router = {
      navigateByUrl: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [AdminLoginComponent],
      providers: [
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap({}) } },
        },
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

  it('shows a validation message when required login fields are missing', () => {
    component.form.setValue({
      email: '',
      password: '',
    });
    component.submit();

    expect(component.error()).toBe('Enter your username or email and password.');
    expect(auth.login).not.toHaveBeenCalled();
  });

  it('shows backend staff login errors', () => {
    auth.login.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 401,
      error: { error: 'Invalid credentials.' },
    })));

    component.form.setValue({
      email: 'admin@atithisuite.com',
      password: 'wrong-password',
    });
    component.submit();

    expect(component.error()).toBe('Invalid credentials.');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });
});
