import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-property-management-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  styleUrl: './property-management-shell.component.css',
  template: `
    <section class="mainTable-right room-setup-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>PROPERTY MANAGEMENT</h3>
        <span>Manage hotels, setup defaults, contacts, operations, and access.</span>
      </section>

      <section class="legacy-client-panel room-setup-panel">
        <nav class="room-setup-tabs" aria-label="Property Management">
          <a routerLink="./" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">
            Hotels / Properties
          </a>
        </nav>

        <section class="room-setup-body">
          <router-outlet />
        </section>
      </section>
    </section>
  `,
})
export class PropertyManagementShellComponent {}
