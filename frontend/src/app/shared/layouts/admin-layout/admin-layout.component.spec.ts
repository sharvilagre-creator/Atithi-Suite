import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { AdminLayoutComponent } from './admin-layout.component';

describe('AdminLayoutComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminLayoutComponent],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            currentUser: () => ({ email: 'admin@example.com' }),
            logout: () => of(null),
          },
        },
      ],
    }).compileComponents();
  });

  it('shows Room Setup under Property Setup', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const link = Array.from(fixture.nativeElement.querySelectorAll('a')).find(
      item => (item as HTMLAnchorElement).textContent?.trim() === 'Room Setup'
    ) as HTMLAnchorElement | undefined;

    expect(link?.getAttribute('href')).toBe('/admin/property/rooms');
  });
});
