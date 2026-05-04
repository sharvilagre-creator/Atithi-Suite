import { Component, inject, signal, OnInit } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { OwnerService } from '../../core/services/owner.service';
import type { HotelSummary } from '../../core/models/hotel.model';

@Component({
  selector: 'app-owner-hotels',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div>
      <div class="flex items-center justify-between mb-6">
        <h1 class="text-2xl font-bold text-gray-800">My Hotels</h1>
        <button (click)="showForm.set(!showForm())"
          class="px-4 py-2 bg-primary text-white rounded-lg hover:bg-primary-dark transition-colors text-sm">
          @if (showForm()) { Cancel } @else { + Add Hotel }
        </button>
      </div>

      @if (showForm()) {
        <form [formGroup]="form" (ngSubmit)="submit()" class="bg-white rounded-xl p-6 shadow-sm mb-6 space-y-3">
          <h2 class="font-semibold text-gray-800 mb-2">New Hotel</h2>
          <input formControlName="name" placeholder="Hotel Name"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary" />
          <textarea formControlName="description" placeholder="Description" rows="2"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary"></textarea>
          <div class="grid grid-cols-2 gap-3">
            <input formControlName="city" placeholder="City"
              class="border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary" />
            <input formControlName="state" placeholder="State"
              class="border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary" />
          </div>
          @if (formError()) {
            <p class="text-red-500 text-xs">{{ formError() }}</p>
          }
          <button type="submit" [disabled]="saving()"
            class="px-4 py-2 bg-accent text-white rounded-lg hover:bg-accent-dark text-sm disabled:opacity-60">
            @if (saving()) { Saving… } @else { Save Hotel }
          </button>
        </form>
      }

      <div class="space-y-3">
        @for (hotel of hotels(); track hotel.hotelId) {
          <div class="bg-white rounded-xl p-4 shadow-sm flex items-center justify-between">
            <div>
              <h3 class="font-semibold text-gray-800">{{ hotel.name }}</h3>
              <p class="text-gray-500 text-sm">{{ hotel.city }}, {{ hotel.state }}</p>
            </div>
            <div class="flex gap-2">
              <button (click)="deleteHotel(hotel.hotelId)"
                class="px-3 py-1 text-red-500 border border-red-200 rounded-lg text-xs hover:bg-red-50 transition-colors">
                Delete
              </button>
            </div>
          </div>
        } @empty {
          <p class="text-gray-500 text-center py-8">No hotels yet. Add your first hotel.</p>
        }
      </div>
    </div>
  `,
})
export class OwnerHotelsComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly ownerService = inject(OwnerService);

  readonly hotels = signal<HotelSummary[]>([]);
  readonly showForm = signal(false);
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    description: [''],
    city: ['', Validators.required],
    state: ['', Validators.required],
  });

  ngOnInit() {
    this.ownerService.getMyHotels().subscribe({
      next: res => this.hotels.set(res.items),
    });
  }

  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    this.saving.set(true);
    this.ownerService.createHotel({
      name: v.name,
      description: v.description,
      starRating: 3,
      checkInTime: '14:00:00',
      checkOutTime: '11:00:00',
      addressLine1: '',
      city: v.city,
      state: v.state,
      pincode: '',
      amenityIds: [],
    }).subscribe({
      next: () => {
        this.showForm.set(false);
        this.form.reset();
        this.saving.set(false);
        this.ownerService.getMyHotels().subscribe(res => this.hotels.set(res.items));
      },
      error: err => { this.formError.set(err?.error?.message ?? 'Failed to create hotel.'); this.saving.set(false); },
    });
  }

  deleteHotel(id: string) {
    this.ownerService.deleteHotel(id).subscribe({
      next: () => this.hotels.update(hs => hs.filter(h => h.hotelId !== id)),
    });
  }
}
