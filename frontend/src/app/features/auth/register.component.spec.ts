import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { RegisterComponent } from './register.component';

describe('RegisterComponent', () => {
  let fixture: ComponentFixture<RegisterComponent>;
  let component: RegisterComponent;
  let auth: { currentUser: { set: ReturnType<typeof vi.fn> } };
  let router: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    auth = { currentUser: { set: vi.fn() } };
    router = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [RegisterComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: auth },
      ],
    }).compileComponents();

    TestBed.inject(Router).navigate = router.navigate as Router['navigate'];
    fixture = TestBed.createComponent(RegisterComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('renders the customer registration form', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Join Atithi Suite');
    expect(text).toContain('Full name');
    expect(text).toContain('Create account');
  });

  it('creates a demo customer session and opens my bookings', () => {
    component.submit({
      name: 'Raj Patel',
      phone: '+919876543210',
      email: 'raj@example.com',
      password: 'password123',
    });

    expect(auth.currentUser.set).toHaveBeenCalledWith(expect.objectContaining({
      email: 'raj@example.com',
      name: 'Raj Patel',
      role: 'Customer',
      userType: 'Customer',
    }));
    expect(router.navigate).toHaveBeenCalledWith(['/bookings/my']);
  });
});
