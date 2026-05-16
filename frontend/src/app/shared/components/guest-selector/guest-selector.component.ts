import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-guest-selector',
  standalone: true,
  template: `
    <div class="grid h-full min-w-0 gap-2 rounded-lg border border-slate-200 bg-slate-50/80 p-3">
      <span class="text-xs font-bold uppercase tracking-wide text-slate-500">Guests & rooms</span>
      <div class="grid min-w-0 grid-cols-1 gap-2 sm:grid-cols-3">
        <div class="min-w-0 rounded-lg bg-white p-2 ring-1 ring-slate-200">
          <p class="truncate text-[11px] font-bold text-slate-600">Adults</p>
          <div class="mt-1 flex items-center justify-start gap-3 sm:justify-between sm:gap-1">
            <button type="button" (click)="changeAdults(-1)" class="grid h-7 w-7 shrink-0 place-items-center rounded-full border border-slate-200 text-base leading-none text-slate-600 transition hover:border-teal-600 hover:text-teal-700" aria-label="Decrease adults">-</button>
            <span class="min-w-5 text-center text-sm font-black text-slate-950">{{ adults }}</span>
            <button type="button" (click)="changeAdults(1)" class="grid h-7 w-7 shrink-0 place-items-center rounded-full border border-slate-200 text-base leading-none text-slate-600 transition hover:border-teal-600 hover:text-teal-700" aria-label="Increase adults">+</button>
          </div>
        </div>
        <div class="min-w-0 rounded-lg bg-white p-2 ring-1 ring-slate-200">
          <p class="truncate text-[11px] font-bold text-slate-600">Children</p>
          <div class="mt-1 flex items-center justify-start gap-3 sm:justify-between sm:gap-1">
            <button type="button" (click)="changeChildren(-1)" class="grid h-7 w-7 shrink-0 place-items-center rounded-full border border-slate-200 text-base leading-none text-slate-600 transition hover:border-teal-600 hover:text-teal-700" aria-label="Decrease children">-</button>
            <span class="min-w-5 text-center text-sm font-black text-slate-950">{{ children }}</span>
            <button type="button" (click)="changeChildren(1)" class="grid h-7 w-7 shrink-0 place-items-center rounded-full border border-slate-200 text-base leading-none text-slate-600 transition hover:border-teal-600 hover:text-teal-700" aria-label="Increase children">+</button>
          </div>
        </div>
        <div class="min-w-0 rounded-lg bg-white p-2 ring-1 ring-slate-200">
          <p class="truncate text-[11px] font-bold text-slate-600">Rooms</p>
          <div class="mt-1 flex items-center justify-start gap-3 sm:justify-between sm:gap-1">
            <button type="button" (click)="changeRooms(-1)" class="grid h-7 w-7 shrink-0 place-items-center rounded-full border border-slate-200 text-base leading-none text-slate-600 transition hover:border-teal-600 hover:text-teal-700" aria-label="Decrease rooms">-</button>
            <span class="min-w-5 text-center text-sm font-black text-slate-950">{{ rooms }}</span>
            <button type="button" (click)="changeRooms(1)" class="grid h-7 w-7 shrink-0 place-items-center rounded-full border border-slate-200 text-base leading-none text-slate-600 transition hover:border-teal-600 hover:text-teal-700" aria-label="Increase rooms">+</button>
          </div>
        </div>
      </div>
    </div>
  `,
})
export class GuestSelectorComponent {
  @Input() adults = 2;
  @Input() children = 0;
  @Input() rooms = 1;
  @Output() adultsChange = new EventEmitter<number>();
  @Output() childrenChange = new EventEmitter<number>();
  @Output() roomsChange = new EventEmitter<number>();

  changeAdults(delta: number) {
    this.adultsChange.emit(clamp(this.adults + delta, 1, 12));
  }

  changeChildren(delta: number) {
    this.childrenChange.emit(clamp(this.children + delta, 0, 8));
  }

  changeRooms(delta: number) {
    this.roomsChange.emit(clamp(this.rooms + delta, 1, 6));
  }
}

function clamp(value: number, min: number, max: number) {
  return Math.min(max, Math.max(min, value));
}
