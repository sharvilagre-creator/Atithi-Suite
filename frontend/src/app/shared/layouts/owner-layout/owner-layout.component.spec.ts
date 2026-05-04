import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { OwnerLayoutComponent } from './owner-layout.component';

describe('OwnerLayoutComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OwnerLayoutComponent],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            currentUser: () => ({ email: 'owner@example.com' }),
            logout: () => of(null),
          },
        },
      ],
    }).compileComponents();
  });

  it('shows Room Setup under Property Setup', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const link = Array.from(fixture.nativeElement.querySelectorAll('a')).find(
      item => (item as HTMLAnchorElement).textContent?.trim() === 'Room Setup'
    ) as HTMLAnchorElement | undefined;

    expect(link?.getAttribute('href')).toBe('/owner/property/rooms');
  });
});
