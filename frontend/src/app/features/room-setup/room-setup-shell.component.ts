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
  selector: 'app-room-setup-shell',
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
  styleUrl: './room-setup-shell.component.css',
})
export class RoomSetupShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems = [
    { path: 'room-types', sequence: 1, label: 'Room Type Master', translationKey: 'roomSetup.roomTypeMaster' },
    { path: 'bed-types', sequence: 2, label: 'Bed Type Master', translationKey: 'roomSetup.bedTypeMaster' },
    { path: 'room-view-types', sequence: 3, label: 'Room View Type Master', translationKey: 'roomSetup.roomViewTypeMaster' },
    { path: 'rooms', sequence: 4, label: 'Room Master', translationKey: 'roomSetup.roomMaster' },
    { path: 'bulk-create', sequence: 5, label: 'Bulk Room Creation', translationKey: 'roomSetup.bulkRoomCreation' },
    { path: 'import', sequence: 6, label: 'Room Import', translationKey: 'roomSetup.roomImport' },
    { path: 'status-update', sequence: 7, label: 'Room Status Update', translationKey: 'roomSetup.roomStatusUpdate' },
    { path: 'photo-upload', sequence: 8, label: 'Room Photo Upload', translationKey: 'roomSetup.roomPhotoUpload' },
    { path: 'amenities', sequence: 9, label: 'Room Amenities', translationKey: 'roomSetup.roomAmenities' },
    { path: 'reports', sequence: 10, label: 'Room Reports', translationKey: 'roomSetup.roomReports' },
    { path: 'status-history', sequence: 11, label: 'Room Status History', translationKey: 'roomSetup.roomStatusHistory' },
  ];

  private readonly activeMenuItem = computed(() => {
    const url = this.currentUrl();
    const prefix: MenuRoutePrefix = url.startsWith('/owner/') ? 'owner' : 'admin';
    return findActiveMenuItem(buildMastersSetupMenu(prefix), url);
  });

  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/property/rooms/${item.path}`) || url.includes(`/property/rooms/${item.path}/`));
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
      : this.translations.translateOrDefault('roomSetup.title', 'Room Setup');
  });
  readonly pageDescription = computed(() => {
    const activeMenuItem = this.activeMenuItem();
    if (activeMenuItem) {
      return this.translations.translateOrDefault(activeMenuItem.purposeTranslationKey, activeMenuItem.purpose ?? '');
    }

    return this.translations.translateOrDefault(
      'roomSetup.description',
      'Manage physical rooms, setup masters, status, photos, and reports.'
    );
  });

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () => this.navItems,
      tabId: item => `room-setup-${item.path}`,
      tabLabel: item => this.tabLabel(item),
      isActive: item => this.isActiveTab(item),
      select: item => {
        void this.router.navigateByUrl(`${this.portalPrefix()}/property/rooms/${item.path}`);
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

  isActiveTab(item: (typeof this.navItems)[number]) {
    return this.activeTab()?.path === item.path;
  }
}
