import { Component, input, computed } from '@angular/core';
import type { RoomAvailability } from '../../../core/models/room.model';

@Component({
  selector: 'app-availability-calendar',
  standalone: true,
  template: `
    <div class="grid grid-cols-7 gap-1 text-center text-xs">
      @for (label of dayLabels; track label) {
        <div class="text-gray-400 font-medium py-1">{{ label }}</div>
      }
      @for (day of calendarDays(); track day.date) {
        <div class="aspect-square flex items-center justify-center rounded-lg text-xs"
          [class]="dayClass(day)">
          {{ day.dayNum }}
        </div>
      }
    </div>
    <div class="flex gap-4 mt-3 text-xs text-gray-500">
      <span class="flex items-center gap-1"><span class="w-3 h-3 rounded bg-green-100 border border-green-300 inline-block"></span> Available</span>
      <span class="flex items-center gap-1"><span class="w-3 h-3 rounded bg-red-100 border border-red-300 inline-block"></span> Booked</span>
      <span class="flex items-center gap-1"><span class="w-3 h-3 rounded bg-gray-200 inline-block"></span> Blocked</span>
    </div>
  `,
})
export class AvailabilityCalendarComponent {
  readonly availability = input.required<RoomAvailability[]>();

  readonly dayLabels = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

  readonly calendarDays = computed(() => {
    const avMap = new Map(this.availability().map(a => [a.date, a]));
    return this.availability().map(a => ({
      date: a.date,
      dayNum: new Date(a.date).getDate(),
      isAvailable: a.isAvailable,
      isBlocked: a.blockedByOwner,
    }));
  });

  dayClass(day: { isAvailable: boolean; isBlocked: boolean }) {
    if (day.isBlocked) return 'bg-gray-200 text-gray-400';
    if (day.isAvailable) return 'bg-green-100 border border-green-300 text-green-800';
    return 'bg-red-100 border border-red-300 text-red-700';
  }
}
