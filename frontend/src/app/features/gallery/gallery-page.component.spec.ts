import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import type { GalleryImage } from '../../core/models/customer-hotel.model';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { GalleryPageComponent } from './gallery-page.component';

describe('GalleryPageComponent', () => {
  let fixture: ComponentFixture<GalleryPageComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [GalleryPageComponent],
      providers: [{ provide: LuxuryHotelService, useValue: { getGallery: () => of(images()) } }],
    }).compileComponents();

    fixture = TestBed.createComponent(GalleryPageComponent);
    fixture.detectChanges();
  });

  it('renders gallery categories and images', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Gallery');
    expect(text).toContain('Rooms');
    expect(text).toContain('Dining');
    expect(text).toContain('Premier Room');
  });
});

function images(): GalleryImage[] {
  return [
    { id: 'g1', category: 'Rooms', title: 'Premier Room', alt: 'Room', imageUrl: 'room.jpg' },
    { id: 'g2', category: 'Dining', title: 'Aqua', alt: 'Dining', imageUrl: 'dining.jpg' },
  ];
}
