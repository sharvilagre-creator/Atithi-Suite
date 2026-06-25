import { Component, inject, signal, OnInit } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { OwnerService } from '../../core/services/owner.service';
import type { HotelSummary } from '../../core/models/hotel.model';
import type { RoomType } from '../../core/models/room.model';

@Component({
  selector: 'app-owner-rooms',
  standalone: true,
  imports: [ReactiveFormsModule, InrCurrencyPipe],
  template: `
    <div>
      <div class="flex items-center justify-between mb-6">
        <h1 class="text-2xl font-bold text-gray-800">Room Types</h1>
        <button (click)="showForm.set(!showForm())"
          class="px-4 py-2 bg-primary text-white rounded-lg hover:bg-primary-dark transition-colors text-sm">
          @if (showForm()) { Cancel } @else { + Add Room Type }
        </button>
      </div>

      @if (showForm()) {
        <form [formGroup]="form" (ngSubmit)="submit()" class="bg-white rounded-xl p-6 shadow-sm mb-6 space-y-3">
          <h2 class="font-semibold text-gray-800 mb-2">New Room Type</h2>
          <select formControlName="hotelId"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary">
            <option value="">Select Hotel</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.name }}</option>
            }
          </select>
          <input formControlName="name" placeholder="Room Type Name"
            class="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary" />
          <div class="grid grid-cols-2 gap-3">
            <input formControlName="maxGuests" type="number" min="1" placeholder="Max Guests"
              class="border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary" />
            <input formControlName="basePricePerNight" type="number" min="0" placeholder="Price / Night"
              class="border border-gray-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-primary" />
          </div>
          @if (formError()) {
            <p class="text-red-500 text-xs">{{ formError() }}</p>
          }
          <button type="submit" [disabled]="saving()"
            class="px-4 py-2 bg-accent text-white rounded-lg text-sm disabled:opacity-60">
            @if (saving()) { Saving... } @else { Save Room Type }
          </button>
        </form>
      }

      <div class="space-y-3">
        @for (room of rooms(); track room.roomTypeId) {
          <div class="bg-white rounded-xl p-4 shadow-sm flex items-center justify-between">
            <div>
              <h3 class="font-semibold text-gray-800">{{ room.name }}</h3>
              <p class="text-gray-400 text-xs">Max {{ room.maxGuests }} guests</p>
            </div>
            <p class="font-bold text-primary">{{ room.basePricePerNight | inrCurrency }}<span class="text-gray-400 text-xs font-normal">/night</span></p>
          </div>
        } @empty {
          <p class="text-gray-500 text-center py-8">No room types yet.</p>
        }
      </div>
    </div>
  `,
})
export class OwnerRoomsComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly ownerService = inject(OwnerService);

  readonly hotels = signal<HotelSummary[]>([]);
  readonly rooms = signal<RoomType[]>([]);
  readonly showForm = signal(false);
  readonly saving = signal(false);
  readonly formError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    hotelId: ['', Validators.required],
    name: ['', Validators.required],
    maxGuests: [1, [Validators.required, Validators.min(1)]],
    basePricePerNight: [0, [Validators.required, Validators.min(0)]],
  });

  ngOnInit() {
    this.ownerService.getMyHotels().subscribe({
      next: res => {
        this.hotels.set(res.items);
        if (res.items.length > 0) {
          // load rooms from first hotel as default view
          // actual impl would load all rooms or per-hotel
        }
      },
    });
  }

  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const v = this.form.getRawValue();
    this.saving.set(true);
    this.ownerService.createRoomType(v.hotelId, {
      hotelId: v.hotelId,
      name: v.name,
      description: '',
      maxGuests: v.maxGuests,
      basePricePerNight: v.basePricePerNight,
    }).subscribe({
      next: room => { this.rooms.update(rs => [...rs, room]); this.showForm.set(false); this.form.reset(); this.saving.set(false); },
      error: err => { this.formError.set(err?.error?.message ?? 'Failed.'); this.saving.set(false); },
    });
  }
}
