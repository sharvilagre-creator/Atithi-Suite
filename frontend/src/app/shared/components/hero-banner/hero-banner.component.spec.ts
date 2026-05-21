import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { Hotel } from '../../../core/models/customer-hotel.model';
import { HeroBannerComponent } from './hero-banner.component';

describe('HeroBannerComponent', () => {
  let fixture: ComponentFixture<HeroBannerComponent>;
  const hotel: Hotel = {
    id: 'hotel-1',
    name: 'Sai Dwarka Ashirwad',
    shortName: 'Sai Dwarka Ashirwad',
    location: 'Juhu Beach, Mumbai',
    city: 'Mumbai',
    address: 'Juhu',
    phone: '123',
    email: 'hotel@example.com',
    established: '1962',
    heroImageUrl: 'hero.jpg',
    logoText: 'Sai Dwarka Ashirwad',
    tagline: 'Small enough to listen, big enough to serve',
    description: 'Beach hotel',
    locations: ['Mumbai', 'Shirdi'],
    amenities: [],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HeroBannerComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(HeroBannerComponent);
    fixture.componentRef.setInput('hotel', hotel);
    fixture.componentRef.setInput('selectedLocation', 'Mumbai');
    fixture.detectChanges();
  });

  it('renders brand, location, and booking calls to action', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sai Dwarka Ashirwad');
    expect(text).toContain('Juhu Beach, Mumbai');
    expect(text).toContain('Book Online');
    expect(text).toContain('View Rooms');
  });

  it('emits selected location changes', () => {
    const emitted = vi.fn();
    fixture.componentInstance.selectedLocationChange.subscribe(emitted);
    fixture.componentInstance.selectedLocationChange.emit('Shirdi');

    expect(emitted).toHaveBeenCalledWith('Shirdi');
  });
});
