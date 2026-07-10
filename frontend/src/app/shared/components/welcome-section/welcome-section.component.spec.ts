import { ComponentFixture, TestBed } from '@angular/core/testing';
import type { Hotel } from '../../../core/models/customer-hotel.model';
import { WelcomeSectionComponent } from './welcome-section.component';

describe('WelcomeSectionComponent', () => {
  let fixture: ComponentFixture<WelcomeSectionComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [WelcomeSectionComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(WelcomeSectionComponent);
    fixture.componentRef.setInput('hotel', {
      id: 'hotel-1',
      name: 'Sai Dwarka',
      shortName: 'Sai Dwarka',
      location: 'Sai Mandir Road, Shirdi',
      city: 'Mumbai',
      address: 'Juhu',
      phone: '123',
      email: 'hotel@example.com',
      established: '1962',
      heroImageUrl: 'hero.jpg',
      logoText: 'Sai Dwarka',
      tagline: 'Small enough to listen, big enough to serve',
      description: 'A premium beachfront hotel.',
      locations: ['Shirdi'],
      amenities: [],
    } satisfies Hotel);
    fixture.detectChanges();
  });

  it('renders welcome typography and hotel introduction', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Welcome');
    expect(text).toContain('Sai Dwarka');
      expect(text).toContain('Sai Mandir Road, Shirdi');
    expect(text).toContain('A premium beachfront hotel.');
  });
});
