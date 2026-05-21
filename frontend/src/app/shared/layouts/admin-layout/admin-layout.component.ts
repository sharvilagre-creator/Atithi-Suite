import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/services/translation.service';
import { LeftMenuComponent, type LeftMenuItem } from '../../left-menu';
import { LanguageSelectorComponent } from '../../components/language-selector/language-selector.component';
import {
  buildAdminOperationMenus,
  buildCommunicationMenu,
  buildMastersSetupMenu,
  buildSettingsMenu,
  filterMenuByAccess,
  findActiveMenuGroup,
  findActiveMenuItem,
  isMenuItemActive,
} from '../../navigation/masters-setup-menu.config';
import type { MenuAccessRule, MenuNode } from '../../navigation/masters-setup-menu.config';

@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [RouterOutlet, LeftMenuComponent, LanguageSelectorComponent],
  template: `
    <section
      class="hotel-erp-page"
      [class.left-menu-expanded]="navExpanded()"
      [style.--legacy-sidebar-width]="menuWidth()"
      [style.--legacy-sidebar-width-compact]="menuWidth()"
    >
      <section class="container">
        <section class="fullwidth bodyContainer">
          <section class="blueHeading-bg">
            <span class="compact-topbar-brand">
              <img src="/assets/hotelerp/images/logo.png" alt="" aria-hidden="true" />
              <strong>Atithi suite</strong>
            </span>
            <section class="floatRight">
              <app-language-selector />
              <span class="header-user-chip" aria-label="Signed in user">
                <span class="header-user-icon" aria-hidden="true"></span>
                <span class="header-user-name">{{ headerUserName() }}</span>
              </span>
              <button type="button" class="logout-btn" (click)="logout()">{{ text('layout.logout', 'Logout') }}</button>
              <span class="setting-btn">&nbsp;</span>
            </section>
          </section>
          <section class="fullwidth mainTable-container">
            <section class="mainTable-left">
              <app-left-menu
                productName="Atithi suite"
                logoSrc="/assets/hotelerp/images/logo.png"
                [items]="leftMenuItems()"
                [permissions]="auth.currentUser()?.permissions ?? []"
                [featureFlags]="featureFlags"
                [expanded]="navExpanded()"
                (expandedChange)="navExpanded.set($event)"
                [open]="navOpen()"
                (openChange)="navOpen.set($event)"
                [openIds]="openedNodes()"
                (openIdsChange)="openedNodes.set($event)"
                [closedIds]="closedNodes()"
                (closedIdsChange)="closedNodes.set($event)"
                [accordionIds]="topLevelMenuIds"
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
export class AdminLayoutComponent {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);
  readonly mastersMenu = filterMenuByAccess(buildMastersSetupMenu('admin'))!;
  readonly communicationMenu = filterMenuByAccess(buildCommunicationMenu('admin'))!;
  readonly operationMenus = this.buildOperationMenus();
  readonly settingsMenu = filterMenuByAccess(buildSettingsMenu('admin'))!;
  readonly navigationMenus = [this.mastersMenu, ...this.operationMenus, this.settingsMenu];
  readonly topLevelMenuIds = this.navigationMenus.map(menu => menu.id);
  readonly openedNodes = signal<readonly string[]>([]);
  readonly closedNodes = signal<readonly string[]>([]);
  readonly navOpen = signal(false);
  readonly navExpanded = signal(true);
  readonly featureFlags = ['reports-dashboard', 'theme-preview'];
  readonly leftMenuItems = computed(() => this.buildLeftMenuItems());

  isNodeOpen(nodeId: string) {
    return this.openedNodes().includes(nodeId) || (!this.closedNodes().includes(nodeId) && this.isNodeActive(nodeId));
  }

  isNodeActive(nodeId: string) {
    return this.navigationMenus.some(menu => {
      if (menu.id === nodeId) {
        return Boolean(findActiveMenuItem(menu, this.router.url));
      }

      const child = menu.children?.find(item => item.id === nodeId);
      if (child?.level === 'item') {
        return isMenuItemActive(child, this.router.url);
      }

      return findActiveMenuGroup(menu, this.router.url)?.id === nodeId;
    });
  }

  isItemActive(item: MenuNode) {
    return isMenuItemActive(item, this.router.url);
  }

  menuLabel(node: MenuNode) {
    return this.translations.translateOrDefault(node.translationKey, node.label);
  }

  menuPurpose(node: MenuNode) {
    return this.translations.translateOrDefault(node.purposeTranslationKey, node.purpose ?? '');
  }

  text(key: string, defaultValue: string) {
    return this.translations.translateOrDefault(key, defaultValue);
  }

  canShowSecurity() {
    return this.auth.hasAnyPermission(['user.view', 'role.manage', 'permission.manage']);
  }

  toggleNode(nodeId: string) {
    if (this.isNodeOpen(nodeId)) {
      this.openedNodes.update(nodes => nodes.filter(item => item !== nodeId));
      this.closedNodes.update(nodes => (nodes.includes(nodeId) ? nodes : [...nodes, nodeId]));
      return;
    }

    if (this.topLevelMenuIds.includes(nodeId)) {
      const siblingMenuIds = this.topLevelMenuIds.filter(item => item !== nodeId);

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

  menuWidth() {
    return this.navExpanded() ? '268px' : '50px';
  }

  logout() {
    this.auth.logout().subscribe();
  }

  private buildLeftMenuItems(): readonly LeftMenuItem[] {
    const items: LeftMenuItem[] = [
      {
        id: 'home',
        label: this.text('nav.home', 'Home'),
        route: '/admin/overview',
        iconClass: 'home',
        sequence: 1,
        accessScope: 'menu.home',
      },
    ];

    if (this.canShowSecurity()) {
      items.push({
        id: 'identity-access',
        label: this.text('nav.user-security', 'User & Security'),
        route: '/admin/identity-access',
        iconClass: 'security',
        sequence: 3,
        accessScope: 'menu.identity-access',
        permissions: ['user.view', 'role.manage', 'permission.manage'],
        permissionMode: 'any',
      });
    }

    items.push(
      this.toLeftMenuItem(this.mastersMenu, 4),
      ...this.operationMenus.map(menu => this.toLeftMenuItem(menu, menu.sequence + 10)),
      this.toLeftMenuItem(this.settingsMenu, 90),
      {
        id: 'help',
        label: this.text('nav.help', 'Help'),
        route: '/admin/overview',
        iconClass: 'help',
        sequence: 100,
        accessScope: 'menu.help',
      }
    );

    return items;
  }

  private toLeftMenuItem(node: MenuNode, sequence = node.sequence): LeftMenuItem {
    return {
      id: node.id,
      label: this.menuLabel(node),
      route: node.route,
      activeMatchRoutes: node.activeMatchRoutes,
      iconClass: node.iconClass,
      sequence,
      accessScope: node.accessScope,
      disabled: node.availability === 'future',
      description: this.menuPurpose(node) || undefined,
      children: node.children?.map(child => this.toLeftMenuItem(child)),
    };
  }

  private buildOperationMenus() {
    return [...buildAdminOperationMenus(), this.communicationMenu]
      .map(menu => filterMenuByAccess(menu, this.operationMenuRules()))
      .filter((menu): menu is MenuNode => menu !== null);
  }

  private operationMenuRules(): readonly MenuAccessRule[] {
    const rules: MenuAccessRule[] = [];

    for (const [targetId, permissions] of Object.entries(DASHBOARD_MENU_ACCESS)) {
      if (!this.auth.hasAnyPermission(permissions)) {
        rules.push({ targetId, allowed: false });
      }
    }

    for (const [targetId, permissions] of Object.entries(REPORT_MENU_ACCESS)) {
      if (!this.auth.hasAnyPermission(permissions)) {
        rules.push({ targetId, allowed: false });
      }
    }

    return rules;
  }

  private isEmailLike(value: string) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
  }
}

const DASHBOARD_MENU_ACCESS: Record<string, readonly string[]> = {
  'dashboard-management': ['report.occupancy.view'],
  'dashboard-revenue': ['report.revenue.view'],
};

const REPORT_MENU_ACCESS: Record<string, readonly string[]> = {
  'reports-reservation-report': ['report.booking.view'],
  'reports-arrival-report': ['report.booking.view'],
  'reports-departure-report': ['report.booking.view'],
  'reports-cancellation-report': ['report.booking.view'],
  'reports-no-show-report': ['report.booking.view'],
  'reports-occupancy-report': ['report.occupancy.view'],
  'reports-revenue-report': ['report.revenue.view'],
  'reports-payment-report': ['report.payment.view'],
  'reports-tax-report': ['report.tax.view'],
  'reports-balance-due-report': ['report.payment.view'],
  'reports-housekeeping-task-report': ['report.housekeeping.view'],
  'reports-maintenance-request-report': ['report.housekeeping.view'],
};
