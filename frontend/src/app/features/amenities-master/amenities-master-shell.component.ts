import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-amenities-master-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <section class="mainTable-right amenities-master-surface">
      <section class="legacy-client-title-row amenities-master-title-row">
        <h3>AMENITIES MASTER</h3>
        <span>Manage amenity categories, master amenities, and assignment setup.</span>
      </section>

      <section class="legacy-client-panel amenities-master-panel">
        <nav class="amenities-master-tabs" aria-label="Amenities Master">
          @for (item of navItems; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active">{{ item.label }}</a>
          }
        </nav>

        <section class="amenities-master-body">
          <router-outlet />
        </section>
      </section>
    </section>
  `,
  styleUrl: './amenities-master-shell.component.css',
})
export class AmenitiesMasterShellComponent {
  readonly navItems = [
    { path: 'categories', label: 'Amenity Categories' },
    { path: 'amenities', label: 'Amenities' },
    { path: 'hotel-amenities', label: 'Hotel Amenities' },
    { path: 'room-type-amenities', label: 'Room Type Amenities' },
    { path: 'room-amenities', label: 'Room Amenities' },
  ];
}
