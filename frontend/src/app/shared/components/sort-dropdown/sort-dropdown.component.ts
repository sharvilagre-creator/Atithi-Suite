import { Component, EventEmitter, Input, Output } from '@angular/core';
import type { HotelSort } from '../../../core/models/customer-booking.model';

@Component({
  selector: 'app-sort-dropdown',
  standalone: true,
  template: `
    <label class="flex items-center gap-2 text-sm font-semibold text-slate-600">
      Sort
      <select
        [value]="value"
        (change)="sortChange.emit(selectValue($event))"
        class="h-10 rounded-lg border border-slate-200 bg-white px-3 text-sm font-semibold text-slate-900 outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100"
      >
        <option value="popularity">Popularity</option>
        <option value="price-low">Price: low to high</option>
        <option value="price-high">Price: high to low</option>
        <option value="rating">Guest rating</option>
      </select>
    </label>
  `,
})
export class SortDropdownComponent {
  @Input() value: HotelSort = 'popularity';
  @Output() sortChange = new EventEmitter<HotelSort>();

  selectValue(event: Event) {
    return (event.target as HTMLSelectElement).value as HotelSort;
  }
}
