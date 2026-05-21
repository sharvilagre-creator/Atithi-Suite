import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import type { Hotel } from '../../core/models/customer-hotel.model';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { ContactPageComponent } from './contact-page.component';

describe('ContactPageComponent', () => {
  let fixture: ComponentFixture<ContactPageComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ContactPageComponent],
      providers: [{ provide: LuxuryHotelService, useValue: { getHotel: () => of(hotel()) } }],
    }).compileComponents();

    fixture = TestBed.createComponent(ContactPageComponent);
    fixture.detectChanges();
  });

  it('renders hotel contact details and map placeholder', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Speak with reservations');
    expect(text).toContain('Sai Dwarka Ashirwad');
    expect(text).toContain('Juhu Beach');
    expect(text).toContain('Map placeholder');
  });
});

function hotel(): Hotel {
  return {
    id: 'hotel-1',
    name: 'Sai Dwarka Ashirwad',
    shortName: 'Sai Dwarka Ashirwad',
    location: 'Juhu Beach, Mumbai',
    city: 'Mumbai',
    address: '39 Juhu Beach, Mumbai',
    phone: '+91 22 2620 1811',
    email: 'hotel@example.com',
    established: '1962',
    heroImageUrl: 'hero.jpg',
    logoText: 'Sai Dwarka Ashirwad',
    tagline: 'Small enough to listen, big enough to serve',
    description: 'Beach hotel',
    locations: ['Mumbai', 'Shirdi'],
    amenities: [],
  };
}
