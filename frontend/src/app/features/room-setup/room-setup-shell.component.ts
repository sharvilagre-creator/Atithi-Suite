import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-room-setup-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>ROOM SETUP</h3>
        <span>Manage physical rooms, setup masters, status, photos, and reports.</span>
      </section>

      <section class="legacy-client-panel room-setup-panel">
        <nav class="room-setup-tabs" aria-label="Room Setup">
          @for (item of navItems; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active">{{ item.label }}</a>
          }
        </nav>

        <section class="room-setup-body">
          <router-outlet />
        </section>
      </section>
    </section>
  `,
  styleUrl: './room-setup-shell.component.css',
})
export class RoomSetupShellComponent {
  readonly navItems = [
    { path: 'bed-types', label: '1. Bed Type Master' },
    { path: 'room-view-types', label: '2. Room View Type Master' },
    { path: 'floors', label: '3. Floor Master' },
    { path: 'room-types', label: '4. Room Type Master' },
    { path: 'rooms', label: '5. Room Master' },
    { path: 'bulk-create', label: '6. Bulk Room Creation' },
    { path: 'status-update', label: '7. Room Status Update' },
    { path: 'photo-upload', label: '8. Room Photo Upload' },
  ];
}
