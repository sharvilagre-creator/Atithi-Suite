import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import {
  buildMastersSetupMenu,
  findActiveMenuItem,
  type MenuRoutePrefix,
} from '../../shared/navigation/masters-setup-menu.config';
import { SourceChannelUnsavedChangesService } from './source-channel-unsaved-changes.service';

@Component({
  selector: 'app-source-channels-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>{{ pageTitle() }}</h3>
        <span>{{ pageDescription() }}</span>
      </section>

      <section class="legacy-client-panel room-setup-panel">
        <nav class="room-setup-tabs" aria-label="Source and Channels Setup">
          @for (item of navItems; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active" (click)="confirmTabNavigation($event)">{{ item.label }}</a>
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
export class SourceChannelsShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly unsavedChanges = inject(SourceChannelUnsavedChangesService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'booking-sources', label: '1. Booking Source Master' },
    { path: 'travel-agents-ota', label: '2. Travel Agent / OTA Master' },
  ];

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/property/source-channels/${item.path}`) || url.includes(`/property/source-channels/${item.path}/`));
  });

  readonly pageTitle = computed(() => this.activeMenuItem()?.label ?? this.tabTitle(this.activeTab()?.label) ?? 'Source & Channels');
  readonly pageDescription = computed(
    () => this.activeMenuItem()?.purpose ?? 'Manage booking sources, travel agents, OTAs, and external channel mappings.'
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

  confirmTabNavigation(event: MouseEvent) {
    if (!this.unsavedChanges.confirmDiscard()) {
      event.preventDefault();
      event.stopPropagation();
    }
  }
}
