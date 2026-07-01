import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';

@Component({
  selector: 'app-amenities-master-shell',
  standalone: true,
  imports: [RouterOutlet, TranslatePipe],
  template: `
    <section class="mainTable-right amenities-master-surface">
      <section class="legacy-client-title-row amenities-master-title-row">
        <h3>{{ 'amenitiesMaster.title' | t }}</h3>
        <span>{{ 'amenitiesMaster.description' | t }}</span>
      </section>

      <section class="legacy-client-panel amenities-master-panel">
        <section class="amenities-master-body">
          <router-outlet />
        </section>
      </section>
    </section>
  `,
  styleUrl: './amenities-master-shell.component.css',
})
export class AmenitiesMasterShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'categories', label: 'Amenity Categories', labelKey: 'amenitiesMaster.categories' },
    { path: 'amenities', label: 'Amenities', labelKey: 'amenitiesMaster.amenities' },
    { path: 'hotel-amenities', label: 'Hotel Amenities', labelKey: 'amenitiesMaster.hotelAmenities' },
    { path: 'room-type-amenities', label: 'Room Type Amenities', labelKey: 'amenitiesMaster.roomTypeAmenities' },
    { path: 'room-amenities', label: 'Room Amenities', labelKey: 'amenitiesMaster.roomAmenities' },
  ];

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/amenities-master/${item.path}`) || url.includes(`/amenities-master/${item.path}/`));
  });
  private readonly portalPrefix = computed(() => this.currentUrl().startsWith('/owner/') ? '/owner' : '/admin');

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () => this.navItems,
      tabId: item => `amenities-master-${item.path}`,
      tabLabel: item => this.translations.translateOrDefault(item.labelKey, item.label),
      isActive: item => this.activeTab()?.path === item.path,
      select: item => {
        void this.router.navigateByUrl(`${this.portalPrefix()}/amenities-master/${item.path}`);
      },
    });

    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(event => this.currentUrl.set(event.urlAfterRedirects));
  }
}
