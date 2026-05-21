import { Component, computed, input, signal } from '@angular/core';
import type { GalleryImage } from '../../../core/models/customer-hotel.model';

type GalleryCategory = GalleryImage['category'] | 'All';

@Component({
  selector: 'app-gallery-grid',
  standalone: true,
  template: `
    @if (showFilters()) {
      <div class="mb-7 flex gap-2 overflow-x-auto">
        @for (category of categories; track category) {
          <button
            type="button"
            (click)="activeCategory.set(category)"
            class="shrink-0 border px-4 py-2 text-xs font-black uppercase transition"
            [class]="activeCategory() === category ? 'border-[#ff8a2a] bg-[#ff8a2a] text-black' : 'border-[#d9cec2] bg-white text-[#4b4038] hover:border-[#ff8a2a]'"
          >
            {{ category }}
          </button>
        }
      </div>
    }

    <div class="columns-1 gap-5 sm:columns-2 lg:columns-3">
      @for (image of displayedImages(); track image.id) {
        <button
          type="button"
          (click)="selectedImage.set(image)"
          class="group mb-5 block w-full break-inside-avoid overflow-hidden bg-black text-left"
        >
          <img [src]="image.imageUrl" [alt]="image.alt" class="w-full object-cover transition duration-500 group-hover:scale-105" />
          <span class="block bg-[#15110e] px-4 py-3">
            <span class="block text-xs font-black uppercase text-[#ff8a2a]">{{ image.category }}</span>
            <span class="mt-1 block text-base font-black text-white">{{ image.title }}</span>
          </span>
        </button>
      } @empty {
        <div class="border border-dashed border-[#d9cec2] bg-[#fbf8f4] p-10 text-center">
          <p class="text-lg font-black text-[#1d1a17]">No gallery images found.</p>
          <p class="mt-2 text-sm text-[#62574f]">Choose another category to continue browsing.</p>
        </div>
      }
    </div>

    @if (selectedImage()) {
      <div class="fixed inset-0 z-[80] grid place-items-center bg-black/86 p-5" (click)="selectedImage.set(null)">
        <div class="max-h-[90vh] w-full max-w-5xl overflow-hidden bg-[#15110e]" (click)="$event.stopPropagation()">
          <img [src]="selectedImage()!.imageUrl" [alt]="selectedImage()!.alt" class="max-h-[76vh] w-full object-contain" />
          <div class="flex items-center justify-between gap-4 p-4 text-white">
            <div>
              <p class="text-xs font-black uppercase text-[#ff8a2a]">{{ selectedImage()!.category }}</p>
              <h3 class="text-xl font-black">{{ selectedImage()!.title }}</h3>
            </div>
            <button type="button" (click)="selectedImage.set(null)" class="border border-white/25 px-4 py-2 text-sm font-black uppercase hover:bg-white/10">
              Close
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class GalleryGridComponent {
  readonly images = input.required<GalleryImage[]>();
  readonly showFilters = input(true);
  readonly limit = input(0);
  readonly activeCategory = signal<GalleryCategory>('All');
  readonly selectedImage = signal<GalleryImage | null>(null);
  readonly categories: GalleryCategory[] = ['All', 'Rooms', 'Dining', 'Banquets', 'Gym', 'Wedding', 'Exterior'];

  readonly displayedImages = computed(() => {
    const filtered =
      this.activeCategory() === 'All'
        ? this.images()
        : this.images().filter(image => image.category === this.activeCategory());
    return this.limit() > 0 ? filtered.slice(0, this.limit()) : filtered;
  });
}
