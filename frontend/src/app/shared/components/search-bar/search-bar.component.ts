import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DateRangePickerComponent } from '../date-range-picker/date-range-picker.component';
import { GuestSelectorComponent } from '../guest-selector/guest-selector.component';
import type { CustomerSearchQuery } from '../../../core/models/customer-booking.model';

@Component({
  selector: 'app-search-bar',
  standalone: true,
  imports: [ReactiveFormsModule, DateRangePickerComponent, GuestSelectorComponent],
  template: `
    <form
      [formGroup]="form"
      (ngSubmit)="submit()"
      class="grid w-full min-w-0 gap-3 rounded-lg border border-white/80 bg-white/95 p-3 shadow-2xl shadow-slate-950/20 ring-1 ring-slate-900/5 backdrop-blur lg:grid-cols-[minmax(230px,1.15fr)_minmax(330px,1.1fr)_minmax(330px,1fr)_140px] lg:items-stretch"
    >
      <label class="grid min-w-0 gap-2 rounded-lg border border-slate-200 bg-slate-50/80 p-3 transition focus-within:border-teal-600 focus-within:bg-white focus-within:ring-4 focus-within:ring-teal-100">
        <span class="text-xs font-bold uppercase tracking-wide text-slate-500">Destination</span>
        <input
          formControlName="destination"
          type="text"
          placeholder="City, area, or hotel"
          class="h-8 w-full min-w-0 border-0 bg-transparent p-0 text-sm font-bold text-slate-950 outline-none placeholder:text-slate-400"
        />
        @if (form.controls.destination.invalid && form.controls.destination.touched) {
          <p class="mt-1 text-xs font-medium text-rose-600">Enter a destination to search.</p>
        }
      </label>

      <app-date-range-picker
        [checkIn]="form.controls.checkIn.value"
        [checkOut]="form.controls.checkOut.value"
        [min]="minDate"
        (checkInChange)="setCheckIn($event)"
        (checkOutChange)="setCheckOut($event)"
      />

      <app-guest-selector
        [adults]="form.controls.adults.value"
        [children]="form.controls.children.value"
        [rooms]="form.controls.rooms.value"
        (adultsChange)="form.controls.adults.setValue($event)"
        (childrenChange)="form.controls.children.setValue($event)"
        (roomsChange)="form.controls.rooms.setValue($event)"
      />

      <button
        type="submit"
        class="min-h-20 rounded-lg bg-teal-600 px-6 text-sm font-black text-white shadow-lg shadow-teal-700/25 transition hover:-translate-y-0.5 hover:bg-teal-700 focus:outline-none focus:ring-4 focus:ring-teal-200 lg:h-full"
      >
        Search
      </button>

      @if (dateError()) {
        <p class="lg:col-span-4 text-xs font-semibold text-rose-600">{{ dateError() }}</p>
      }

      <div class="grid gap-2 border-t border-slate-100 pt-2 text-xs font-bold text-slate-500 sm:flex sm:flex-wrap sm:items-center sm:gap-x-4 sm:gap-y-2 lg:col-span-4">
        <span class="text-teal-700">Secure checkout</span>
        <span>Instant confirmation</span>
        <span>Transparent taxes and fees</span>
      </div>
    </form>
  `,
})
export class SearchBarComponent implements OnChanges {
  private readonly fb = inject(FormBuilder);

  @Input() compact = false;
  @Input() initialQuery: Partial<CustomerSearchQuery> | null = null;
  @Output() search = new EventEmitter<CustomerSearchQuery>();

  readonly minDate = toDateInput(new Date());
  readonly dateError = signal<string | null>(null);
  readonly form = this.fb.nonNullable.group({
    destination: ['Goa', Validators.required],
    checkIn: [toDateInput(addDays(new Date(), 7)), Validators.required],
    checkOut: [toDateInput(addDays(new Date(), 10)), Validators.required],
    adults: [2, [Validators.required, Validators.min(1)]],
    children: [0, [Validators.required, Validators.min(0)]],
    rooms: [1, [Validators.required, Validators.min(1)]],
  });

  ngOnChanges(changes: SimpleChanges) {
    if (changes['initialQuery'] && this.initialQuery) {
      this.form.patchValue({
        destination: this.initialQuery.destination ?? this.form.controls.destination.value,
        checkIn: this.initialQuery.checkIn ?? this.form.controls.checkIn.value,
        checkOut: this.initialQuery.checkOut ?? this.form.controls.checkOut.value,
        adults: this.initialQuery.adults ?? this.form.controls.adults.value,
        children: this.initialQuery.children ?? this.form.controls.children.value,
        rooms: this.initialQuery.rooms ?? this.form.controls.rooms.value,
      });
    }
  }

  setCheckIn(value: string) {
    this.form.controls.checkIn.setValue(value);
    if (this.form.controls.checkOut.value <= value) {
      this.form.controls.checkOut.setValue(toDateInput(addDays(new Date(`${value}T00:00:00`), 1)));
    }
  }

  setCheckOut(value: string) {
    this.form.controls.checkOut.setValue(value);
  }

  submit() {
    this.dateError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    if (value.checkOut <= value.checkIn) {
      this.dateError.set('Check-out must be after check-in.');
      return;
    }

    this.search.emit(value);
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
