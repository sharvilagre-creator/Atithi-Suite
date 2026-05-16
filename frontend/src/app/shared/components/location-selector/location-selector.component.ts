import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-location-selector',
  standalone: true,
  template: `
    <div class="inline-flex items-center gap-2 rounded-full border border-white/20 bg-black/30 p-1 text-xs font-bold uppercase text-white backdrop-blur">
      <span class="px-3 text-white/60">Locations</span>
      @for (location of locations(); track location) {
        <button
          type="button"
          (click)="selectedChange.emit(location)"
          class="rounded-full px-4 py-2 transition hover:bg-white/10"
          [class]="selected() === location ? 'bg-[#ff8a2a] text-black' : 'text-white'"
        >
          {{ location }}
        </button>
      }
    </div>
  `,
})
export class LocationSelectorComponent {
  readonly locations = input.required<string[]>();
  readonly selected = input('Mumbai');
  readonly selectedChange = output<string>();
}
