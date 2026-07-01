import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import { AuthService } from '../../core/auth/auth.service';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import {
  buildMastersSetupMenu,
  findActiveMenuItem,
  type MenuRoutePrefix,
} from '../../shared/navigation/masters-setup-menu.config';

const ADMIN_MANAGE_PERMISSION = ['admin.manage'] as const;
const DEMAND_CALENDAR_VIEW_PERMISSIONS = ['holiday-calendar.view', 'season.view'] as const;

@Component({
  selector: 'app-rate-inventory-shell',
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
export class RateInventoryShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly auth = inject(AuthService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'meal-plans', sequence: 1, label: 'Meal Plan Master', translationKey: 'rateInventory.mealPlanMaster', permissions: ADMIN_MANAGE_PERMISSION },
    { path: 'cancellation-policies', sequence: 2, label: 'Cancellation / No-show Policy Master', translationKey: 'rateInventory.cancellationPolicyMaster', permissions: ADMIN_MANAGE_PERMISSION },
    { path: 'rate-plans', sequence: 3, label: 'Rate Plan Master', translationKey: 'rateInventory.ratePlanMaster', permissions: ADMIN_MANAGE_PERMISSION },
    { path: 'tax-profiles', sequence: 4, label: 'Tax Profile / Tax Master', translationKey: 'rateInventory.taxProfileMaster', permissions: ADMIN_MANAGE_PERMISSION },
    { path: 'room-rate-calendar', sequence: 5, label: 'Room Rate Calendar', translationKey: 'rateInventory.roomRateCalendar', permissions: ADMIN_MANAGE_PERMISSION },
    { path: 'room-inventory-calendar', sequence: 6, label: 'Room Inventory Calendar', translationKey: 'rateInventory.roomInventoryCalendar', permissions: ADMIN_MANAGE_PERMISSION },
    { path: 'holiday-season-calendar', sequence: 7, label: 'Holiday / Season Calendar', translationKey: 'rateInventory.holidaySeasonCalendar', permissions: DEMAND_CALENDAR_VIEW_PERMISSIONS },
  ];

  readonly visibleNavItems = computed(() =>
    this.navItems.filter(item => this.auth.hasAnyPermission(item.permissions))
  );

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.visibleNavItems().find(item => url.endsWith(`/property/rate-inventory/${item.path}`) || url.includes(`/property/rate-inventory/${item.path}/`));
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
      : this.translations.translateOrDefault('rateInventory.title', 'Rate & Inventory Setup');
  });
  readonly pageDescription = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    return activeMenuItem
      ? this.translations.translateOrDefault(activeMenuItem.purposeTranslationKey, activeMenuItem.purpose ?? '')
      : this.translations.translateOrDefault('rateInventory.description', 'Manage meal plans, rate plans, taxes, date-wise rates, and inventory.');
  });

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () => this.visibleNavItems(),
      tabId: item => `rate-inventory-${item.path}`,
      tabLabel: item => this.tabLabel(item),
      isActive: item => this.activeTab()?.path === item.path,
      select: item => {
        void this.router.navigateByUrl(`${this.portalPrefix()}/property/rate-inventory/${item.path}`);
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
