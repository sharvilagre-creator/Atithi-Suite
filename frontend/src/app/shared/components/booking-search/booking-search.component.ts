import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import type { BookingSearchQuery } from '../../../core/models/customer-hotel.model';

@Component({
  selector: 'app-booking-search',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <form
      [formGroup]="form"
      (ngSubmit)="submit()"
      class="grid gap-3 border border-[#e6ddd4] bg-white p-4 shadow-[0_24px_70px_rgba(32,22,16,.12)] lg:grid-cols-[1.15fr_1fr_1fr_.75fr_.75fr_1fr_auto] lg:items-end"
    >
      <label class="grid gap-2">
        <span class="text-xs font-black uppercase text-[#73685e]">Destination</span>
        <select formControlName="destination" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 text-sm font-bold text-[#1d1a17] outline-none focus:border-[#ff8a2a]">
          @for (location of destinations; track location) {
            <option [value]="location">{{ location }}</option>
          }
        </select>
      </label>

      <label class="grid gap-2">
        <span class="text-xs font-black uppercase text-[#73685e]">Check-in</span>
        <input formControlName="checkIn" [min]="minDate" type="date" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 text-sm font-bold text-[#1d1a17] outline-none focus:border-[#ff8a2a]" />
      </label>

      <label class="grid gap-2">
        <span class="text-xs font-black uppercase text-[#73685e]">Check-out</span>
        <input formControlName="checkOut" [min]="form.controls.checkIn.value" type="date" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 text-sm font-bold text-[#1d1a17] outline-none focus:border-[#ff8a2a]" />
      </label>

      <label class="grid gap-2">
        <span class="text-xs font-black uppercase text-[#73685e]">Guests</span>
        <input formControlName="guests" min="1" max="8" type="number" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 text-sm font-bold text-[#1d1a17] outline-none focus:border-[#ff8a2a]" />
      </label>

      <label class="grid gap-2">
        <span class="text-xs font-black uppercase text-[#73685e]">Rooms</span>
        <input formControlName="rooms" min="1" max="4" type="number" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 text-sm font-bold text-[#1d1a17] outline-none focus:border-[#ff8a2a]" />
      </label>

      <label class="grid gap-2">
        <span class="text-xs font-black uppercase text-[#73685e]">Promo code</span>
        <input formControlName="promoCode" type="text" placeholder="SUNSET10" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 text-sm font-bold uppercase text-[#1d1a17] outline-none placeholder:text-[#a79a8e] focus:border-[#ff8a2a]" />
      </label>

      <button type="submit" class="h-12 bg-[#ff8a2a] px-6 text-sm font-black uppercase text-black transition hover:bg-[#ffa051]">
        Search Availability
      </button>

      @if (showErrors) {
        <div class="lg:col-span-7">
          @if (form.invalid) {
            <p class="text-sm font-bold text-red-700">Please complete destination, dates, guests, and rooms.</p>
          } @else if (!validDateRange()) {
            <p class="text-sm font-bold text-red-700">Check-out must be after check-in.</p>
          }
        </div>
      }
    </form>
  `,
})
export class BookingSearchComponent implements OnChanges {
  private readonly fb = inject(FormBuilder);

  @Input() initialQuery: Partial<BookingSearchQuery> | null = null;
  @Output() search = new EventEmitter<BookingSearchQuery>();

  readonly destinations = ['Mumbai', 'Shirdi'];
  readonly minDate = toDateInput(new Date());
  showErrors = false;

  readonly form = this.fb.nonNullable.group({
    destination: ['Mumbai', Validators.required],
    checkIn: [toDateInput(addDays(new Date(), 7)), Validators.required],
    checkOut: [toDateInput(addDays(new Date(), 10)), Validators.required],
    guests: [2, [Validators.required, Validators.min(1), Validators.max(8)]],
    rooms: [1, [Validators.required, Validators.min(1), Validators.max(4)]],
    promoCode: [''],
  });

  ngOnChanges(changes: SimpleChanges) {
    if (changes['initialQuery'] && this.initialQuery) {
      this.form.patchValue({
        destination: this.initialQuery.destination ?? this.form.controls.destination.value,
        checkIn: this.initialQuery.checkIn ?? this.form.controls.checkIn.value,
        checkOut: this.initialQuery.checkOut ?? this.form.controls.checkOut.value,
        guests: this.initialQuery.guests ?? this.form.controls.guests.value,
        rooms: this.initialQuery.rooms ?? this.form.controls.rooms.value,
        promoCode: this.initialQuery.promoCode ?? this.form.controls.promoCode.value,
      });
    }
  }

  validDateRange() {
    const value = this.form.getRawValue();
    return value.checkOut > value.checkIn;
  }

  submit() {
    this.showErrors = true;
    if (this.form.invalid || !this.validDateRange()) {
      this.form.markAllAsTouched();
      return;
    }

    this.search.emit(this.form.getRawValue());
  }
}

function addDays(date: Date, days: number) {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

function toDateInput(date: Date) {
  return date.toISOString().slice(0, 10);
}
