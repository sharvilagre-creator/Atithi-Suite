import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import {
  buildMastersSetupMenu,
  findActiveMenuItem,
  type MenuRoutePrefix,
} from '../../shared/navigation/masters-setup-menu.config';

@Component({
  selector: 'app-property-management-shell',
  standalone: true,
  imports: [RouterOutlet],
  styleUrl: './property-management-shell.component.css',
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
})
export class PropertyManagementShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly currentUrl = signal(this.router.url);

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  readonly pageTitle = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    return activeMenuItem
      ? this.translations.translateOrDefault(activeMenuItem.translationKey, activeMenuItem.label)
      : this.translations.translateOrDefault('propertySetup.title', 'Property Management');
  });
  readonly pageDescription = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    return activeMenuItem
      ? this.translations.translateOrDefault(activeMenuItem.purposeTranslationKey, activeMenuItem.purpose ?? '')
      : this.translations.translateOrDefault('propertySetup.description', 'Manage hotels, setup defaults, contacts, operations, and access.');
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(event => this.currentUrl.set(event.urlAfterRedirects));
  }
}
