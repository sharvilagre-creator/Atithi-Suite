import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';

@Component({
  selector: 'app-amenities-master-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, TranslatePipe],
  template: `
    <section class="mainTable-right amenities-master-surface">
      <section class="legacy-client-title-row amenities-master-title-row">
        <h3>{{ 'amenitiesMaster.title' | t }}</h3>
        <span>{{ 'amenitiesMaster.description' | t }}</span>
      </section>

      <section class="legacy-client-panel amenities-master-panel">
        <nav class="amenities-master-tabs" [attr.aria-label]="'amenitiesMaster.title' | t">
          @for (item of navItems; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active">{{ item.labelKey | t }}</a>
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
    { path: 'categories', labelKey: 'amenitiesMaster.categories' },
    { path: 'amenities', labelKey: 'amenitiesMaster.amenities' },
    { path: 'hotel-amenities', labelKey: 'amenitiesMaster.hotelAmenities' },
    { path: 'room-type-amenities', labelKey: 'amenitiesMaster.roomTypeAmenities' },
    { path: 'room-amenities', labelKey: 'amenitiesMaster.roomAmenities' },
  ];
}
