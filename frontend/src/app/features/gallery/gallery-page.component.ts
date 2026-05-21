import { Component, inject, signal } from '@angular/core';
import type { GalleryImage } from '../../core/models/customer-hotel.model';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { GalleryGridComponent } from '../../shared/components/gallery-grid/gallery-grid.component';

@Component({
  selector: 'app-gallery-page',
  standalone: true,
  imports: [GalleryGridComponent],
  template: `
    <section class="bg-[#15110e] px-5 pb-16 pt-32 text-white sm:px-8 lg:px-10 lg:pt-40">
      <div class="mx-auto max-w-[1420px]">
        <p class="text-sm font-black uppercase text-[#ff8a2a]">Gallery</p>
        <h1 class="mt-3 max-w-4xl text-4xl font-black uppercase leading-tight sm:text-6xl">Rooms, dining, weddings, and ocean light</h1>
      </div>
    </section>

    <section class="bg-[#f7f3ee] px-5 py-16 sm:px-8 lg:px-10">
      <div class="mx-auto max-w-[1420px]">
        @if (loading()) {
          <div class="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            @for (item of [1, 2, 3, 4, 5, 6]; track item) {
              <div class="h-80 animate-pulse bg-[#efe7de]"></div>
            }
          </div>
        } @else {
          <app-gallery-grid [images]="images()" />
        }
      </div>
    </section>
  `,
})
export class GalleryPageComponent {
  private readonly hotelService = inject(LuxuryHotelService);
  readonly images = signal<GalleryImage[]>([]);
  readonly loading = signal(true);

  constructor() {
    this.hotelService.getGallery().subscribe(items => {
      this.images.set(items);
      this.loading.set(false);
    });
  }
}
