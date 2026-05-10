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
  selector: 'app-rate-inventory-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>{{ pageTitle() }}</h3>
        <span>{{ pageDescription() }}</span>
      </section>

      <section class="legacy-client-panel room-setup-panel">
        <nav class="room-setup-tabs" aria-label="Rate and Inventory Setup">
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
  styleUrl: '../room-setup/room-setup-shell.component.css',
})
export class RateInventoryShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'meal-plans', label: '1. Meal Plan Master' },
    { path: 'cancellation-policies', label: '2. Cancellation / No-show Policy Master' },
    { path: 'rate-plans', label: '3. Rate Plan Master' },
    { path: 'tax-profiles', label: '4. Tax Profile / Tax Master' },
    { path: 'room-rate-calendar', label: '5. Room Rate Calendar' },
    { path: 'room-inventory-calendar', label: '6. Room Inventory Calendar' },
  ];

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/property/rate-inventory/${item.path}`) || url.includes(`/property/rate-inventory/${item.path}/`));
  });

  readonly pageTitle = computed(() => this.activeMenuItem()?.label ?? this.tabTitle(this.activeTab()?.label) ?? 'Rate & Inventory Setup');
  readonly pageDescription = computed(
    () => this.activeMenuItem()?.purpose ?? 'Manage meal plans, rate plans, taxes, date-wise rates, and inventory.'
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
