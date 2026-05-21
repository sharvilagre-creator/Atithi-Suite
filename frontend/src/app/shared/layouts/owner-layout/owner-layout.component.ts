import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/services/translation.service';
import { LeftMenuComponent, type LeftMenuItem } from '../../left-menu';
import { LanguageSelectorComponent } from '../../components/language-selector/language-selector.component';
import {
  buildCommunicationMenu,
  buildMastersSetupMenu,
  buildSettingsMenu,
  filterMenuByAccess,
  findActiveMenuGroup,
  findActiveMenuItem,
  isMenuItemActive,
} from '../../navigation/masters-setup-menu.config';
import type { MenuNode } from '../../navigation/masters-setup-menu.config';

@Component({
  selector: 'app-owner-layout',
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
export class OwnerLayoutComponent {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);
  readonly mastersMenu = filterMenuByAccess(buildMastersSetupMenu('owner'))!;
  readonly communicationMenu = filterMenuByAccess(buildCommunicationMenu('owner'))!;
  readonly settingsMenu = filterMenuByAccess(buildSettingsMenu('owner'))!;
  readonly navigationMenus = [this.mastersMenu, this.communicationMenu, this.settingsMenu];
  readonly topLevelMenuIds = this.navigationMenus.map(menu => menu.id);
  readonly openedNodes = signal<readonly string[]>([]);
  readonly closedNodes = signal<readonly string[]>([]);
  readonly navOpen = signal(false);
  readonly navExpanded = signal(true);
  readonly featureFlags = ['theme-preview'];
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
      return 'Owner User';
    }

    const firstLastName = [user.firstName, user.lastName].filter(Boolean).join(' ').trim();
    const fullName = user.fullName?.trim();
    const storedName = user.name?.trim();

    return firstLastName || fullName || (storedName && !this.isEmailLike(storedName) ? storedName : 'Owner User');
  }

  menuWidth() {
    return this.navExpanded() ? '268px' : '50px';
  }

  logout() {
    this.auth.logout().subscribe();
  }

  private buildLeftMenuItems(): readonly LeftMenuItem[] {
    return [
      {
        id: 'home',
        label: this.text('nav.home', 'Home'),
        route: '/owner/dashboard',
        iconClass: 'home',
        sequence: 1,
        accessScope: 'menu.home',
      },
      {
        id: 'dashboard',
        label: this.text('nav.dashboard', 'Dashboard'),
        route: '/owner/hotel-dashboard',
        iconClass: 'dashboard',
        sequence: 2,
        accessScope: 'menu.dashboard',
      },
      this.toLeftMenuItem(this.mastersMenu, 3),
      this.toLeftMenuItem(this.communicationMenu, 4),
      {
        id: 'reports',
        label: this.text('nav.reports', 'Reports'),
        route: '/owner/bookings',
        iconClass: 'reports',
        sequence: 5,
        accessScope: 'menu.reports',
      },
      this.toLeftMenuItem(this.settingsMenu, 6),
      {
        id: 'help',
        label: this.text('nav.help', 'Help'),
        route: '/owner/dashboard',
        iconClass: 'help',
        sequence: 7,
        accessScope: 'menu.help',
      },
    ];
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

  private isEmailLike(value: string) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
  }
}
