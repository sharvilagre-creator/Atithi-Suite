import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import {
  buildCommunicationMenu,
  buildMastersSetupMenu,
  findActiveMenuItem,
  type MenuRoutePrefix,
} from '../../shared/navigation/masters-setup-menu.config';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-communication-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface communication-surface">
      <section class="legacy-client-title-row room-setup-title-row communication-title-row">
        <h3>{{ pageTitle() }}</h3>
        <span>{{ pageDescription() }}</span>
      </section>

      <section class="legacy-client-panel room-setup-panel communication-panel">
        <nav class="room-setup-tabs communication-tabs" [attr.aria-label]="t('communication.tabs.aria', 'Communication Setup')">
          @for (item of navItems; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active">{{ t(item.translationKey, item.label) }}</a>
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
export class CommunicationShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'dashboard', label: 'Dashboard', translationKey: 'nav.communication-dashboard' },
    { path: 'inbox', label: 'Inbox', translationKey: 'nav.notification-inbox' },
    { path: 'templates', label: 'Templates', translationKey: 'nav.notification-templates' },
    { path: 'reminders', label: 'Reminders', translationKey: 'nav.notification-reminders' },
    { path: 'in-app-notifications', label: 'In-app Notifications', translationKey: 'nav.in-app-notifications' },
    { path: 'queue', label: 'Queue', translationKey: 'nav.notification-queue' },
    { path: 'logs', label: 'Logs', translationKey: 'nav.notification-logs' },
    { path: 'manual-send', label: 'Manual Send', translationKey: 'nav.manual-send' },
    { path: 'provider-settings', label: 'Provider Settings', translationKey: 'nav.provider-settings' },
    { path: 'push-devices', label: 'Push Devices', translationKey: 'nav.push-devices' },
    { path: 'rules', label: 'Rules', translationKey: 'nav.notification-rules' },
  ];

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildCommunicationMenu(prefix), url) ?? findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/property/communication/${item.path}`) || url.includes(`/property/communication/${item.path}/`));
  });

  readonly pageTitle = computed(() => {
    const item = this.activeMenuItem();
    if (item) {
      return this.t(item.translationKey, item.label);
    }

    const tab = this.activeTab();
    return tab ? this.t(tab.translationKey, tab.label) : this.t('nav.communication', 'Communication');
  });
  readonly pageDescription = computed(() => {
    const item = this.activeMenuItem();
    if (item) {
      return this.t(item.purposeTranslationKey, item.purpose ?? '');
    }

    return this.t('communication.description', 'Manage guest notification templates and delivery channel content.');
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(event => this.currentUrl.set(event.urlAfterRedirects));
  }

  t(key: string | undefined, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}
