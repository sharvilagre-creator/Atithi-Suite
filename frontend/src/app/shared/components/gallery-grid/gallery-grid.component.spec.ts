import { ComponentFixture, TestBed } from '@angular/core/testing';
import type { GalleryImage } from '../../../core/models/customer-hotel.model';
import { GalleryGridComponent } from './gallery-grid.component';

describe('GalleryGridComponent', () => {
  let fixture: ComponentFixture<GalleryGridComponent>;
  const images: GalleryImage[] = [
    { id: 'r1', category: 'Rooms', title: 'Room', alt: 'Room image', imageUrl: 'room.jpg' },
    { id: 'd1', category: 'Dining', title: 'Dining', alt: 'Dining image', imageUrl: 'dining.jpg' },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [GalleryGridComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(GalleryGridComponent);
    fixture.componentRef.setInput('images', images);
    fixture.detectChanges();
  });

  it('filters images by active category', () => {
    fixture.componentInstance.activeCategory.set('Rooms');
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Room');
    expect(text).not.toContain('Dining image');
  });

  it('opens and closes a lightbox preview', () => {
    fixture.componentInstance.selectedImage.set(images[0]);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Close');

    fixture.componentInstance.selectedImage.set(null);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).not.toContain('Close');
  });
});
