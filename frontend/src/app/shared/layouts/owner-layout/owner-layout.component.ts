import { Component, OnInit, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TranslationService } from '../../../core/services/translation.service';
import { ThemeMasterService } from '../../../core/services/theme-master.service';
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
  imports: [RouterLink, RouterLinkActive, RouterOutlet, LanguageSelectorComponent],
  template: `
    <section class="hotel-erp-page">
      <section class="container">
        <section class="fullwidth bodyContainer">
          <section class="blueHeading-bg">
            <h3>{{ text('layout.welcome', 'Welcome') }} {{ auth.currentUser()?.email || auth.currentUser()?.name || 'owner' }}</h3>
            <section class="floatRight">
              <app-language-selector />
              <button type="button" class="logout-btn" (click)="logout()">{{ text('layout.logout', 'Logout') }}</button>
              <span class="setting-btn">&nbsp;</span>
            </section>
          </section>
          <section class="fullwidth mainTable-container">
            <section class="mainTable-left">
              <section class="leftPanel-wrapper" [class.nav-open]="navOpen()">
                <button
                  type="button"
                  class="legacy-menu-toggle"
                  (click)="toggleNav()"
                  [attr.aria-expanded]="navOpen()"
                  aria-label="Toggle navigation"
                >
                  <span></span>
                  <span></span>
                  <span></span>
                </button>
                <section class="navigation">
                  <ul>
                    <li><a routerLink="/owner/dashboard" routerLinkActive="active" class="home" (click)="closeNav()">{{ text('nav.home', 'Home') }}</a></li>
                    <li><a routerLink="/owner/hotel-dashboard" routerLinkActive="active" class="reports" data-menu-id="dashboard" (click)="closeNav()">{{ text('nav.dashboard', 'Dashboard') }}</a></li>
                    <li
                      class="has-sub"
                      [class.open]="isNodeOpen(mastersMenu.id)"
                      [class.active-branch]="isNodeActive(mastersMenu.id)"
                    >
                      <a
                        href="javascript:void(0)"
                        class="clients submenu-label"
                        [attr.data-menu-id]="mastersMenu.id"
                        (click)="toggleNode(mastersMenu.id)"
                      >
                        {{ menuLabel(mastersMenu) }}
                      </a>
                      <button
                        type="button"
                        class="legacy-sub-toggle"
                        [class.is-open]="isNodeOpen(mastersMenu.id)"
                        (click)="toggleNode(mastersMenu.id)"
                        [attr.aria-expanded]="isNodeOpen(mastersMenu.id)"
                        [attr.aria-label]="'Toggle ' + menuLabel(mastersMenu) + ' menu'"
                      ></button>
                      <ul class="children legacy-submenu">
                        @for (group of mastersMenu.children; track group.id) {
                          <li
                            class="has-sub legacy-nested-sub"
                            [class.open]="isNodeOpen(group.id)"
                            [class.active-branch]="isNodeActive(group.id)"
                          >
                            <a
                              href="javascript:void(0)"
                              class="submenu-label"
                              [attr.data-menu-id]="group.id"
                              (click)="toggleNode(group.id)"
                            >
                              {{ menuLabel(group) }}
                            </a>
                            <button
                              type="button"
                              class="legacy-sub-toggle legacy-nested-toggle"
                              [class.is-open]="isNodeOpen(group.id)"
                              (click)="toggleNode(group.id)"
                              [attr.aria-expanded]="isNodeOpen(group.id)"
                              [attr.aria-label]="'Toggle ' + menuLabel(group) + ' menu'"
                            ></button>
                            <ul class="children legacy-submenu legacy-nested-submenu">
                              @for (item of group.children; track item.id) {
                                <li [class.legacy-unavailable-item]="item.availability === 'future'">
                                  @if (item.route) {
                                    <a
                                      [routerLink]="item.route"
                                      [class.active]="isItemActive(item)"
                                      [attr.data-menu-id]="item.id"
                                      [attr.data-access-scope]="item.accessScope"
                                      (click)="closeNav()"
                                    >
                                      {{ menuLabel(item) }}
                                    </a>
                                  } @else {
                                    <span
                                      class="legacy-disabled-link"
                                      role="link"
                                      aria-disabled="true"
                                      tabindex="-1"
                                      [attr.data-menu-id]="item.id"
                                      [attr.data-access-scope]="item.accessScope"
                                      [attr.title]="menuPurpose(item)"
                                    >
                                      {{ menuLabel(item) }}
                                    </span>
                                  }
                                </li>
                              }
                            </ul>
                          </li>
                        }
                      </ul>
                    </li>
                    <li
                      class="has-sub"
                      [class.open]="isNodeOpen(communicationMenu.id)"
                      [class.active-branch]="isNodeActive(communicationMenu.id)"
                    >
                      <a
                        href="javascript:void(0)"
                        class="plans submenu-label"
                        [attr.data-menu-id]="communicationMenu.id"
                        (click)="toggleNode(communicationMenu.id)"
                      >
                        {{ menuLabel(communicationMenu) }}
                      </a>
                      <button
                        type="button"
                        class="legacy-sub-toggle"
                        [class.is-open]="isNodeOpen(communicationMenu.id)"
                        (click)="toggleNode(communicationMenu.id)"
                        [attr.aria-expanded]="isNodeOpen(communicationMenu.id)"
                        [attr.aria-label]="'Toggle ' + menuLabel(communicationMenu) + ' menu'"
                      ></button>
                      <ul class="children legacy-submenu">
                        @for (item of communicationMenu.children; track item.id) {
                          <li [class.legacy-unavailable-item]="item.availability === 'future'">
                            @if (item.route) {
                              <a
                                [routerLink]="item.route"
                                [class.active]="isItemActive(item)"
                                [attr.data-menu-id]="item.id"
                                [attr.data-access-scope]="item.accessScope"
                                (click)="closeNav()"
                              >
                                {{ menuLabel(item) }}
                              </a>
                            } @else {
                              <span
                                class="legacy-disabled-link"
                                role="link"
                                aria-disabled="true"
                                tabindex="-1"
                                [attr.data-menu-id]="item.id"
                                [attr.data-access-scope]="item.accessScope"
                                [attr.title]="menuPurpose(item)"
                              >
                                {{ menuLabel(item) }}
                              </span>
                            }
                          </li>
                        }
                      </ul>
                    </li>
                    <li class="has-sub"><a routerLink="/owner/bookings" class="plans" (click)="closeNav()">{{ text('nav.reports', 'Reports') }}</a></li>
                    <li
                      class="has-sub"
                      [class.open]="isNodeOpen(settingsMenu.id)"
                      [class.active-branch]="isNodeActive(settingsMenu.id)"
                    >
                      <a
                        href="javascript:void(0)"
                        class="settings submenu-label"
                        [attr.data-menu-id]="settingsMenu.id"
                        (click)="toggleNode(settingsMenu.id)"
                      >
                        {{ menuLabel(settingsMenu) }}
                      </a>
                      <button
                        type="button"
                        class="legacy-sub-toggle"
                        [class.is-open]="isNodeOpen(settingsMenu.id)"
                        (click)="toggleNode(settingsMenu.id)"
                        [attr.aria-expanded]="isNodeOpen(settingsMenu.id)"
                        [attr.aria-label]="'Toggle ' + menuLabel(settingsMenu) + ' menu'"
                      ></button>
                      <ul class="children legacy-submenu">
                        @for (item of settingsMenu.children; track item.id) {
                          <li [class.legacy-unavailable-item]="item.availability === 'future'">
                            @if (item.route) {
                              <a
                                [routerLink]="item.route"
                                [class.active]="isItemActive(item)"
                                [attr.data-menu-id]="item.id"
                                [attr.data-access-scope]="item.accessScope"
                                (click)="closeNav()"
                              >
                                {{ menuLabel(item) }}
                              </a>
                            } @else {
                              <span
                                class="legacy-disabled-link"
                                role="link"
                                aria-disabled="true"
                                tabindex="-1"
                                [attr.data-menu-id]="item.id"
                                [attr.data-access-scope]="item.accessScope"
                                [attr.title]="menuPurpose(item)"
                              >
                                {{ menuLabel(item) }}
                              </span>
                            }
                          </li>
                        }
                      </ul>
                    </li>
                    <li><a routerLink="/owner/dashboard" class="help" (click)="closeNav()">{{ text('nav.help', 'Help') }}</a></li>
                  </ul>
                </section>
              </section>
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
export class OwnerLayoutComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly themeMaster = inject(ThemeMasterService);
  private readonly translations = inject(TranslationService);
  readonly mastersMenu = filterMenuByAccess(buildMastersSetupMenu('owner'))!;
  readonly communicationMenu = filterMenuByAccess(buildCommunicationMenu('owner'))!;
  readonly settingsMenu = filterMenuByAccess(buildSettingsMenu('owner'))!;
  readonly navigationMenus = [this.mastersMenu, this.communicationMenu, this.settingsMenu];
  private readonly topLevelMenuIds = this.navigationMenus.map(menu => menu.id);
  readonly openedNodes = signal<readonly string[]>([]);
  readonly closedNodes = signal<readonly string[]>([]);
  readonly navOpen = signal(false);

  ngOnInit() {
    this.themeMaster.getCurrentTheme().subscribe({ error: () => undefined });
  }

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

  logout() {
    this.auth.logout().subscribe();
  }
}
