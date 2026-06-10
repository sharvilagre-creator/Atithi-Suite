import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/services/translation.service';
import {
  findActiveMenuPath,
  findMenuItemById,
  isLeftMenuItemActive,
  LeftMenuComponent,
  type LeftMenuItem,
} from '../../left-menu';
import { LanguageSelectorComponent } from '../../components/language-selector/language-selector.component';
import { NotificationBellComponent } from '../../components/notification-bell/notification-bell.component';
import { ShellTopFilterDrawerComponent } from '../../components/shell-top-filter-drawer/shell-top-filter-drawer.component';
import { buildPortalLeftMenuItems } from '../../navigation/backend-navigation-menu';

@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [RouterOutlet, LeftMenuComponent, LanguageSelectorComponent, NotificationBellComponent, ShellTopFilterDrawerComponent],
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
              <app-notification-bell />
              <app-language-selector />
              <span class="header-user-chip" aria-label="Signed in user">
                <span class="header-user-icon" aria-hidden="true"></span>
                <span class="header-user-name">{{ headerUserName() }}</span>
              </span>
              <button type="button" class="logout-btn" (click)="logout()">{{ text('layout.logout', 'Logout') }}</button>
              <span class="setting-btn">&nbsp;</span>
            </section>
          </section>
          <app-shell-top-filter-drawer (openChange)="onFilterDrawerOpenChange($event)" />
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
                [accordionIds]="topLevelMenuIds()"
                [actionsDisabled]="filterDrawerOpen()"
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
  readonly openedNodes = signal<readonly string[]>([]);
  readonly closedNodes = signal<readonly string[]>([]);
  readonly navOpen = signal(false);
  readonly navExpanded = signal(false);
  readonly filterDrawerOpen = signal(false);
  readonly featureFlags = ['reports-dashboard', 'theme-preview'];
  readonly leftMenuItems = computed(() =>
    this.localizeMenuItems(buildPortalLeftMenuItems(this.auth.currentUser()?.menus, 'admin'))
  );
  readonly topLevelMenuIds = computed(() => this.leftMenuItems().map(menu => menu.id));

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
  }

  onFilterDrawerOpenChange(open: boolean) {
    this.filterDrawerOpen.set(open);

    if (open) {
      this.navOpen.set(false);
      this.navExpanded.set(false);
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

  menuWidth() {
    return '60px';
  }

  logout() {
    this.auth.logout().subscribe();
  }

  private activePath() {
    return findActiveMenuPath(this.leftMenuItems(), this.router.url);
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
