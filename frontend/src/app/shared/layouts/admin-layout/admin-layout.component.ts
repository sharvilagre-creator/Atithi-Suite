import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/services/translation.service';
import { UserSettingsService } from '../../../core/services/user-settings.service';
import {
  findActiveMenuPath,
  findMenuItemById,
  isLeftMenuItemActive,
  LeftMenuComponent,
  type LeftMenuItem,
} from '../../left-menu';
import { NotificationBellComponent } from '../../components/notification-bell/notification-bell.component';
import { HeaderOperationNotificationComponent } from '../../components/header-operation-notification.component';
import { ShellTabStripService } from '../../components/shell-tab-strip.service';
import { ShellTopFilterDrawerComponent } from '../../components/shell-top-filter-drawer/shell-top-filter-drawer.component';
import { buildPortalLeftMenuItems } from '../../navigation/backend-navigation-menu';
import { PmsShellStylesService } from '../pms-shell/pms-shell-styles.service';
import { resolveCurrentHotelName } from '../../../core/auth/hotel-context.util';

@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [RouterOutlet, LeftMenuComponent, HeaderOperationNotificationComponent, NotificationBellComponent, ShellTopFilterDrawerComponent],
  template: `
    <section
      class="hotel-erp-page pms-page pms-shell"
      [class.left-menu-expanded]="navExpanded()"
      [class.left-menu-rail-hidden]="navRailHidden()"
      [class.dashboard-shell-divider-only]="isDashboardRoute()"
      [style.--legacy-sidebar-width]="menuWidth()"
      [style.--legacy-sidebar-width-compact]="menuWidth()"
    >
      <section class="container">
        <section class="fullwidth bodyContainer">
          <section class="blueHeading-bg pms-shell-topbar">
            <span class="compact-topbar-brand">
              <img src="/assets/hotelerp/shell%20tabs%20icon/key_tag.svg" alt="" aria-hidden="true" />
              <strong>{{ text('layout.productName', 'Atithi suite') }}</strong>
            </span>
            @if (currentHotelName()) {
              <span
                class="pms-topbar-hotel"
                [attr.aria-label]="text('layout.currentHotel', 'Current hotel') + ': ' + currentHotelName()"
                [title]="currentHotelName()"
              >
                <span class="pms-topbar-hotel-label">{{ text('layout.hotel', 'Hotel') }}</span>
                <strong class="pms-topbar-hotel-name">{{ currentHotelName() }}</strong>
              </span>
            }
            <app-header-operation-notification />
            <section class="floatRight pms-shell-topbar-actions">
              <app-notification-bell />
              <button
                type="button"
                class="pms-header-action pms-header-action--recent"
                [attr.aria-label]="text('layout.recentActivity', 'Recent Activity')"
                [title]="text('layout.recentActivity', 'Recent Activity')"
              >
                <span class="pms-header-icon pms-header-icon--recent" aria-hidden="true"></span>
                <span>{{ text('layout.recentActivity', 'Recent Activity') }}</span>
              </button>
              <button
                type="button"
                class="help-btn pms-header-action pms-header-action--help"
                [attr.aria-label]="text('layout.helpCenter', 'Help Center')"
                [title]="text('layout.helpCenter', 'Help Center')"
                (click)="openHelpCenter()"
              >
                <span class="pms-header-icon pms-header-icon--help" aria-hidden="true"></span>
                <span>{{ text('layout.help', 'Help') }}</span>
              </button>
              <button
                type="button"
                class="pms-header-action pms-header-action--new-tab"
                [attr.aria-label]="text('layout.newTab', 'New tab')"
                [title]="text('layout.newTab', 'New tab')"
                (click)="openNewTab()"
              >
                <span class="pms-header-icon pms-header-icon--plus" aria-hidden="true"></span>
                <span>{{ text('layout.newTab', 'New tab') }}</span>
              </button>
              <span class="header-user-chip" [attr.aria-label]="text('layout.signedInUser', 'Signed in user')">
                <span class="header-user-name">{{ headerUserName() }}</span>
              </span>
              <section class="account-menu">
                <button
                  type="button"
                  class="setting-btn"
                  [attr.aria-label]="text('layout.accountMenu', 'Account menu')"
                  [attr.aria-expanded]="accountMenuOpen()"
                  aria-haspopup="menu"
                  (click)="toggleAccountMenu()"
                  (keydown.escape)="closeAccountMenu()"
                >
                  {{ headerUserInitials() }}
                </button>
                @if (accountMenuOpen()) {
                  <section class="account-menu-panel" role="menu" (keydown.escape)="closeAccountMenu()">
                    <button type="button" class="account-menu-item user-settings" role="menuitem" (click)="openUserSettings()">
                      <span class="account-menu-icon account-menu-settings-icon" aria-hidden="true"></span>
                      <span>{{ text('layout.userSettings', 'User Settings') }}</span>
                    </button>
                    <button type="button" class="account-menu-item logout" role="menuitem" (click)="logout()">
                      <span class="account-menu-icon account-menu-logout-icon" aria-hidden="true"></span>
                      <span>{{ text('layout.logout', 'Logout') }}</span>
                    </button>
                  </section>
                }
              </section>
            </section>
            @if (!isDashboardRoute()) {
              <nav class="pms-shell-tab-strip" [attr.aria-label]="text('layout.openModule', 'Open module')">
                <button
                  type="button"
                  class="pms-shell-tab"
                  [class.active]="!hasActiveShellContext()"
                  [attr.aria-label]="primaryShellTabAriaLabel()"
                  [title]="primaryShellTabLabel()"
                  (click)="openPrimaryShellTab()"
                >
                  {{ primaryShellTabLabel() }}
                </button>
                @for (tab of shellTabs(); track tab.id) {
                  <button
                    type="button"
                    class="pms-shell-context-tab"
                    [class.active]="tab.active"
                    [disabled]="tab.disabled"
                    (click)="tab.select()"
                  >
                    {{ tab.label }}
                  </button>
                }
              </nav>
            }
          </section>
          <app-shell-top-filter-drawer (openChange)="onFilterDrawerOpenChange($event)" />
          <section class="fullwidth mainTable-container pms-shell-main">
            <section class="mainTable-left pms-shell-nav">
              <app-left-menu
                [productName]="text('layout.productName', 'Atithi suite')"
                logoSrc="/assets/hotelerp/images/logo.png"
                [items]="leftMenuItems()"
                [permissions]="auth.currentUser()?.permissions ?? []"
                [featureFlags]="featureFlags"
                [expanded]="navExpanded()"
                (expandedChange)="onNavExpandedChange($event)"
                [open]="navOpen()"
                (openChange)="onNavOpenChange($event)"
                [openIds]="openedNodes()"
                (openIdsChange)="openedNodes.set($event)"
                [closedIds]="closedNodes()"
                (closedIdsChange)="closedNodes.set($event)"
                [accordionIds]="topLevelMenuIds()"
                [actionsDisabled]="filterDrawerOpen()"
                [railHidden]="navRailHidden()"
                (itemSelected)="closeNav()"
              />
            </section>
            <router-outlet />
          </section>
          <footer class="fullwidth layoutFooter"></footer>
          <section class="clear"></section>
        </section>
      </section>
    </section>
  `,
})
export class AdminLayoutComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly pmsShellStyles = inject(PmsShellStylesService);
  private readonly translations = inject(TranslationService);
  private readonly userSettings = inject(UserSettingsService);
  readonly shellTabs = this.shellTabStrip.tabs;
  readonly openedNodes = signal<readonly string[]>([]);
  readonly closedNodes = signal<readonly string[]>([]);
  readonly navOpen = signal(false);
  readonly navExpanded = signal(false);
  readonly navRailHidden = signal(false);
  readonly navRailAutoHide = signal(false);
  readonly filterDrawerOpen = signal(false);
  readonly accountMenuOpen = signal(false);
  readonly featureFlags = ['reports-dashboard', 'theme-preview'];
  readonly leftMenuItems = computed(() =>
    this.localizeMenuItems(buildPortalLeftMenuItems(this.auth.currentUser()?.menus, 'admin'))
  );
  readonly currentHotelName = computed(() => resolveCurrentHotelName(this.auth.currentUser()));
  readonly topLevelMenuIds = computed(() => this.leftMenuItems().map(menu => menu.id));
  readonly hasActiveShellContext = computed(() => this.shellTabs().some(tab => tab.active));

  ngOnInit() {
    this.pmsShellStyles.ensureLoaded();
    this.userSettings.getPreferences().subscribe({ error: () => undefined });
  }

  get mastersMenu(): LeftMenuItem {
    return this.menuItemById('masters-setup')!;
  }

  get settingsMenu(): LeftMenuItem {
    return this.menuItemById('settings')!;
  }

  get operationMenus() {
    return ['dashboards', 'front-office', 'billing-payments', 'housekeeping', 'reports', 'communication']
      .map(menuId => this.menuItemById(menuId))
      .filter((menu): menu is LeftMenuItem => menu !== undefined);
  }

  isNodeOpen(nodeId: string) {
    return this.openedNodes().includes(nodeId) || (!this.closedNodes().includes(nodeId) && this.isNodeActive(nodeId));
  }

  isNodeActive(nodeId: string) {
    return this.activePath().some(item => item.id === nodeId);
  }

  isItemActive(item: LeftMenuItem | undefined) {
    return Boolean(item && isLeftMenuItemActive(item, this.router.url));
  }

  isDashboardRoute() {
    const path = this.router.url.split(/[?#]/, 1)[0].toLowerCase();
    return path === '/admin/dashboard' || path === '/admin/dashboards' || path.startsWith('/admin/dashboards/');
  }

  menuItemById(itemId: string) {
    return findMenuItemById(this.leftMenuItems(), itemId);
  }

  text(key: string, defaultValue: string) {
    return this.translations.translateOrDefault(key, defaultValue);
  }

  toggleNode(nodeId: string) {
    if (this.isNodeOpen(nodeId)) {
      this.openedNodes.update(nodes => nodes.filter(item => item !== nodeId));
      this.closedNodes.update(nodes => (nodes.includes(nodeId) ? nodes : [...nodes, nodeId]));
      return;
    }

    const topLevelMenuIds = this.topLevelMenuIds();
    if (topLevelMenuIds.includes(nodeId)) {
      const siblingMenuIds = topLevelMenuIds.filter(item => item !== nodeId);

      this.openedNodes.update(nodes => [
        ...nodes.filter(item => item !== nodeId && !siblingMenuIds.includes(item)),
        nodeId,
      ]);
      this.closedNodes.update(nodes => {
        const nextNodes = nodes.filter(item => item !== nodeId);

        for (const siblingMenuId of siblingMenuIds) {
          if (!nextNodes.includes(siblingMenuId)) {
            nextNodes.push(siblingMenuId);
          }
        }

        return nextNodes;
      });
      return;
    }

    this.openedNodes.update(nodes => (nodes.includes(nodeId) ? nodes : [...nodes, nodeId]));
    this.closedNodes.update(nodes => nodes.filter(item => item !== nodeId));
  }

  toggleNav() {
    this.navOpen.update(open => !open);
  }

  closeNav() {
    this.navOpen.set(false);
    this.navExpanded.set(false);
    this.navRailAutoHide.set(true);
    this.navRailHidden.set(true);
  }

  onNavExpandedChange(expanded: boolean) {
    this.navExpanded.set(expanded);
    this.navRailHidden.set(!expanded && this.navRailAutoHide());
  }

  onNavOpenChange(open: boolean) {
    this.navOpen.set(open);

    if (open) {
      this.navRailHidden.set(false);
    } else if (this.navRailAutoHide()) {
      this.navRailHidden.set(true);
    }
  }

  onFilterDrawerOpenChange(open: boolean) {
    this.filterDrawerOpen.set(open);

    if (open) {
      this.navOpen.set(false);
      this.navExpanded.set(false);
      this.navRailHidden.set(false);
    }
  }

  headerUserName() {
    const user = this.auth.currentUser();
    if (!user) {
      return 'Admin User';
    }

    const firstLastName = [user.firstName, user.lastName].filter(Boolean).join(' ').trim();
    const fullName = user.fullName?.trim();
    const storedName = user.name?.trim();

    return firstLastName || fullName || (storedName && !this.isEmailLike(storedName) ? storedName : 'Admin User');
  }

  headerUserInitials() {
    const name = this.headerUserName();
    const initials = name
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map(part => part[0]?.toUpperCase())
      .join('');

    return initials || 'AU';
  }

  menuWidth() {
    return '60px';
  }

  toggleAccountMenu() {
    this.accountMenuOpen.update(open => !open);
  }

  closeAccountMenu() {
    this.accountMenuOpen.set(false);
  }

  logout() {
    this.closeAccountMenu();

    if (window.confirm(this.text('layout.logoutConfirm', 'Are you sure you want to logout?'))) {
      this.auth.logout().subscribe();
    }
  }

  openUserSettings() {
    this.closeAccountMenu();
    this.router.navigate(['/admin/user-settings']);
  }

  openHelpCenter() {
    this.closeAccountMenu();
    this.router.navigate(['/admin/help']);
  }

  openPrimaryShellTab() {
    this.closeAccountMenu();
    this.router.navigateByUrl(this.primaryShellTabRoute());
  }

  openNewTab() {
    window.open(this.router.url, '_blank', 'noopener');
  }

  private activePath() {
    return findActiveMenuPath(this.leftMenuItems(), this.router.url);
  }

  private primaryShellTabRoute() {
    if (this.isCommunicationRoute()) {
      return '/admin/property/communication/dashboard';
    }

    if (this.isUserSettingsRoute()) {
      return '/admin/user-settings';
    }

    const topLevelItem = this.currentShellRootItem();

    if (!topLevelItem) {
      return '/admin/front-office/bookings';
    }

    if (topLevelItem.id === 'front-office') {
      return '/admin/front-office/bookings';
    }

    return this.firstNavigableRoute(topLevelItem) ?? '/admin/front-office/bookings';
  }

  primaryShellTabLabel() {
    if (this.isCommunicationRoute()) {
      return this.text('nav.communication', 'Communication');
    }

    if (this.isUserSettingsRoute()) {
      return this.text('layout.userSettings', 'User Settings');
    }

    return this.currentShellRootItem()?.label ?? this.text('nav.front-office', 'Front Office');
  }

  primaryShellTabAriaLabel() {
    return `${this.text('layout.openModule', 'Open module')}: ${this.primaryShellTabLabel()}`;
  }

  private firstNavigableRoute(item: LeftMenuItem): string | null {
    if (item.route) {
      return item.route;
    }

    for (const child of item.children ?? []) {
      const route = this.firstNavigableRoute(child);
      if (route) {
        return route;
      }
    }

    return null;
  }

  private currentShellRootItem(): LeftMenuItem | undefined {
    const matches = this.leftMenuItems().filter(item => this.menuTreeMatches(item, this.router.url));
    return matches.find(item => item.id !== 'home') ?? matches[0];
  }

  private isCommunicationRoute() {
    return /\/property\/communication(?:\/|$)/i.test(this.router.url);
  }

  private isUserSettingsRoute() {
    return /\/user-settings(?:\/|$)/i.test(this.router.url);
  }

  private menuTreeMatches(item: LeftMenuItem, url: string): boolean {
    return isLeftMenuItemActive(item, url) || (item.children?.some(child => this.menuTreeMatches(child, url)) ?? false);
  }

  private localizeMenuItems(items: readonly LeftMenuItem[]): readonly LeftMenuItem[] {
    return items.map(item => ({
      ...item,
      label: this.text(`nav.${item.id}`, item.label),
      description: item.description ? this.text(`nav.${item.id}.purpose`, item.description) : item.description,
      children: item.children ? this.localizeMenuItems(item.children) : undefined,
    }));
  }

  private isEmailLike(value: string) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
  }
}
