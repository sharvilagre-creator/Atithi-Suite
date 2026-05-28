import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { HeaderComponent } from './header.component';

describe('HeaderComponent', () => {
  let fixture: ComponentFixture<HeaderComponent>;
  let authState: { authenticated: boolean; customer: boolean };
  let auth: {
    isAuthenticated: () => boolean;
    isCustomer: () => boolean;
    defaultAuthenticatedUrl: () => string;
    logout: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    authState = { authenticated: false, customer: false };
    auth = {
      isAuthenticated: () => authState.authenticated,
      isCustomer: () => authState.customer,
      defaultAuthenticatedUrl: () => '/admin/dashboard',
      logout: vi.fn(() => of(undefined)),
    };

    await TestBed.configureTestingModule({
      imports: [HeaderComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(HeaderComponent);
    fixture.detectChanges();
  });

  it('renders the public hotel brand and booking CTA', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sai Dwarka Ashirwad');
    expect(text).toContain('Book Online');
    expect(text).toContain('Login');
    expect(text).toContain('Sign Up');
  });

  it('opens the mobile menu with required public links', () => {
    fixture.componentInstance.menuOpen.set(true);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Accommodation');
    expect(text).toContain('Food & Beverage');
    expect(text).toContain('Plan a Wedding');
    expect(text).toContain('Contact');
    expect(text).toContain('Login');
    expect(text).toContain('Sign Up');
  });

  it('shows customer links when a customer is signed in', () => {
    authState = { authenticated: true, customer: true };
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('My Bookings');
    expect(text).toContain('Logout');
    expect(text).not.toContain('Sign Up');
  });
});
