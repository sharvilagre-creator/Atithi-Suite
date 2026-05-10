import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import {
  buildMastersSetupMenu,
  findActiveMenuItem,
  type MenuRoutePrefix,
} from '../../shared/navigation/masters-setup-menu.config';

@Component({
  selector: 'app-room-setup-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>{{ pageTitle() }}</h3>
        <span>{{ pageDescription() }}</span>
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
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'room-types', label: '1. Room Type Master' },
    { path: 'bed-types', label: '2. Bed Type Master' },
    { path: 'room-view-types', label: '3. Room View Type Master' },
    { path: 'rooms', label: '4. Room Master' },
    { path: 'bulk-create', label: '5. Bulk Room Creation' },
    { path: 'status-update', label: '6. Room Status Update' },
    { path: 'photo-upload', label: '7. Room Photo Upload' },
  ];

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/property/rooms/${item.path}`) || url.includes(`/property/rooms/${item.path}/`));
  });

  readonly pageTitle = computed(() => this.activeMenuItem()?.label ?? this.tabTitle(this.activeTab()?.label) ?? 'Room Setup');
  readonly pageDescription = computed(
    () => this.activeMenuItem()?.purpose ?? 'Manage physical rooms, setup masters, status, photos, and reports.'
  );

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(event => this.currentUrl.set(event.urlAfterRedirects));
  }

  private tabTitle(label?: string) {
    return label?.replace(/^\d+\.\s*/, '');
  }
}
