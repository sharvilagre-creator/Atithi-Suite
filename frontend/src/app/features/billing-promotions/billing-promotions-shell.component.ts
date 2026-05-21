import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import {
  buildMastersSetupMenu,
  findActiveMenuItem,
  type MenuRoutePrefix,
} from '../../shared/navigation/masters-setup-menu.config';

@Component({
  selector: 'app-billing-promotions-shell',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>{{ pageTitle() }}</h3>
        <span>{{ pageDescription() }}</span>
      </section>

      <section class="legacy-client-panel room-setup-panel">
        <nav class="room-setup-tabs" [attr.aria-label]="tabsAriaLabel()">
          @for (item of navItems; track item.path) {
            <a [routerLink]="item.path" routerLinkActive="active">{{ tabLabel(item) }}</a>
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
export class BillingPromotionsShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'payment-methods', sequence: 1, label: 'Payment Method Master', translationKey: 'billingPromotions.paymentMethodMaster' },
    { path: 'promo-codes-discounts', sequence: 2, label: 'Promo Code / Discount Master', translationKey: 'billingPromotions.promoCodeDiscountMaster' },
  ];

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/property/billing-promotions/${item.path}`) || url.includes(`/property/billing-promotions/${item.path}/`));
  });

  readonly pageTitle = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    if (activeMenuItem) {
      return this.translations.translateOrDefault(activeMenuItem.translationKey, activeMenuItem.label);
    }

    const activeTab = this.activeTab();
    return activeTab
      ? this.translations.translateOrDefault(activeTab.translationKey, activeTab.label)
      : this.translations.translateOrDefault('billingPromotions.title', 'Billing & Promotions');
  });
  readonly pageDescription = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    return activeMenuItem
      ? this.translations.translateOrDefault(activeMenuItem.purposeTranslationKey, activeMenuItem.purpose ?? '')
      : this.translations.translateOrDefault('billingPromotions.description', 'Manage payment methods, promo codes, discounts, and applicability rules.');
  });
  readonly tabsAriaLabel = computed(() =>
    this.translations.translateOrDefault('billingPromotions.title', 'Billing & Promotions')
  );

  constructor() {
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
