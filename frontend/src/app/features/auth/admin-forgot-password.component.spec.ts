import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { AdminForgotPasswordComponent } from './admin-forgot-password.component';

describe('AdminForgotPasswordComponent', () => {
  let fixture: ComponentFixture<AdminForgotPasswordComponent>;
  let component: AdminForgotPasswordComponent;
  let auth: {
    requestStaffPasswordReset: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    auth = {
      requestStaffPasswordReset: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [AdminForgotPasswordComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminForgotPasswordComponent);
    component = fixture.componentInstance;
  });

  it('requests reset instructions for a trimmed staff identifier', () => {
    auth.requestStaffPasswordReset.mockReturnValue(of({ deliveryStatus: 'Queued' }));

    component.form.setValue({ identifier: ' admin@atithisuite.com ' });
    component.submit();

    expect(auth.requestStaffPasswordReset).toHaveBeenCalledWith({
      identifier: 'admin@atithisuite.com',
    });
    expect(component.message()).toBe('If the account is active, reset instructions have been queued.');
    expect(component.error()).toBeNull();
  });

  it('shows validation when identifier is missing', () => {
    component.form.setValue({ identifier: '' });
    component.submit();

    expect(component.error()).toBe('Enter your staff username or email.');
    expect(auth.requestStaffPasswordReset).not.toHaveBeenCalled();
  });

  it('shows a friendly backend unavailable message', () => {
    auth.requestStaffPasswordReset.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 0 })));

    component.form.setValue({ identifier: 'admin@atithisuite.com' });
    component.submit();

    expect(component.error()).toBe('Unable to reach the backend API. Start the API on http://localhost:5011 and try again.');
  });
});
