import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-date-range-picker',
  standalone: true,
  template: `
    <div class="grid h-full min-w-0 grid-cols-1 gap-3 sm:grid-cols-2">
      <label class="grid min-w-0 gap-2 rounded-lg border border-slate-200 bg-slate-50/80 p-3 transition focus-within:border-teal-600 focus-within:bg-white focus-within:ring-4 focus-within:ring-teal-100">
        <span class="text-xs font-bold uppercase tracking-wide text-slate-500">Check-in</span>
        <input
          type="date"
          [value]="checkIn"
          [min]="min"
          (input)="checkInChange.emit(inputValue($event))"
          class="h-8 w-full min-w-0 border-0 bg-transparent p-0 text-sm font-bold text-slate-950 outline-none"
        />
      </label>
      <label class="grid min-w-0 gap-2 rounded-lg border border-slate-200 bg-slate-50/80 p-3 transition focus-within:border-teal-600 focus-within:bg-white focus-within:ring-4 focus-within:ring-teal-100">
        <span class="text-xs font-bold uppercase tracking-wide text-slate-500">Check-out</span>
        <input
          type="date"
          [value]="checkOut"
          [min]="checkIn || min"
          (input)="checkOutChange.emit(inputValue($event))"
          class="h-8 w-full min-w-0 border-0 bg-transparent p-0 text-sm font-bold text-slate-950 outline-none"
        />
      </label>
    </div>
  `,
})
export class DateRangePickerComponent {
  @Input() checkIn = '';
  @Input() checkOut = '';
  @Input() min = '';
  @Output() checkInChange = new EventEmitter<string>();
  @Output() checkOutChange = new EventEmitter<string>();

  inputValue(event: Event) {
    return (event.target as HTMLInputElement).value;
  }
}
