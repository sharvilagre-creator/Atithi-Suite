import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import {
  buildMastersSetupMenu,
  findActiveMenuItem,
  type MenuRoutePrefix,
} from '../../shared/navigation/masters-setup-menu.config';

@Component({
  selector: 'app-guest-customer-shell',
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>{{ pageTitle() }}</h3>
        <span>{{ pageDescription() }}</span>
      </section>

      <section class="legacy-client-panel room-setup-panel">
        <section class="room-setup-body">
          <router-outlet />
        </section>
      </section>
    </section>
  `,
  styleUrl: '../room-setup/room-setup-shell.component.css',
})
export class GuestCustomerShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'customer-types', sequence: 1, label: 'Customer Type Master', translationKey: 'guestCustomer.customerTypeMaster' },
    { path: 'guest-types', sequence: 2, label: 'Guest Type Master', translationKey: 'guestCustomer.guestTypeMaster' },
    { path: 'guest-categories', sequence: 3, label: 'Guest Category Master', translationKey: 'guestCustomer.guestCategoryMaster' },
    { path: 'document-types', sequence: 4, label: 'Document Type Master', translationKey: 'guestCustomer.documentTypeMaster' },
    { path: 'corporate-customers', sequence: 5, label: 'Corporate Customer Master', translationKey: 'guestCustomer.corporateCustomerMaster' },
  ];

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/property/guest-customer/${item.path}`) || url.includes(`/property/guest-customer/${item.path}/`));
  });
  private readonly portalPrefix = computed(() => this.currentUrl().startsWith('/owner/') ? '/owner' : '/admin');

  readonly pageTitle = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    if (activeMenuItem) {
      return this.translations.translateOrDefault(activeMenuItem.translationKey, activeMenuItem.label);
    }

    const activeTab = this.activeTab();
    return activeTab
      ? this.translations.translateOrDefault(activeTab.translationKey, activeTab.label)
      : this.translations.translateOrDefault('guestCustomer.title', 'Guest & Customer Setup');
  });
  readonly pageDescription = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    return activeMenuItem
      ? this.translations.translateOrDefault(activeMenuItem.purposeTranslationKey, activeMenuItem.purpose ?? '')
      : this.translations.translateOrDefault('guestCustomer.description', 'Manage guest classifications, document types, and corporate customers.');
  });

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () => this.navItems,
      tabId: item => `guest-customer-${item.path}`,
      tabLabel: item => this.tabLabel(item),
      isActive: item => this.activeTab()?.path === item.path,
      select: item => {
        void this.router.navigateByUrl(`${this.portalPrefix()}/property/guest-customer/${item.path}`);
      },
    });

    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(event => this.currentUrl.set(event.urlAfterRedirects));
  }

  tabLabel(item: (typeof this.navItems)[number]) {
    return `${item.sequence}. ${this.translations.translateOrDefault(item.translationKey, item.label)}`;
  }
}
