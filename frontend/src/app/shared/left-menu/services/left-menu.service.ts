import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { of } from 'rxjs';
import { map, tap } from 'rxjs/operators';
import type {
  BackendLeftMenuItem,
  LeftMenuConfig,
  LeftMenuItem,
  LeftMenuViewport,
  LeftMenuVisibilityContext,
} from '../models/menu-item.model';
import {
  filterMenuItems,
  isLeftMenuConfig,
  mapBackendMenuItems,
  normalizeMenuItems,
} from '../utils/menu.utils';
import { LeftMenuEventsService } from './left-menu-events.service';

const DEFAULT_MENU_CONFIG_URL = '/assets/config/left-menu.sample.json';

@Injectable({ providedIn: 'root' })
export class LeftMenuService {
  private readonly http = inject(HttpClient, { optional: true });
  private readonly events = inject(LeftMenuEventsService);
  private readonly rawItems = signal<readonly LeftMenuItem[]>([]);
  private readonly permissionValues = signal<readonly string[]>([]);
  private readonly featureFlagValues = signal<readonly string[]>([]);
  private readonly viewportValue = signal<LeftMenuViewport>('desktop');

  readonly items = this.rawItems.asReadonly();
  readonly permissions = this.permissionValues.asReadonly();
  readonly featureFlags = this.featureFlagValues.asReadonly();
  readonly viewport = this.viewportValue.asReadonly();
  readonly context = computed<LeftMenuVisibilityContext>(() => ({
    permissions: this.permissionValues(),
    featureFlags: this.featureFlagValues(),
    viewport: this.viewportValue(),
  }));
  readonly visibleItems = computed(() => filterMenuItems(this.rawItems(), this.context()));

  loadMenu(configUrl = DEFAULT_MENU_CONFIG_URL) {
    if (!this.http) {
      return of<readonly LeftMenuItem[]>([]);
    }

    return this.http.get<LeftMenuConfig | readonly BackendLeftMenuItem[]>(configUrl).pipe(
      map(config => {
        if (isLeftMenuConfig(config)) {
          return normalizeMenuItems(config.items);
        }

        return mapBackendMenuItems(config);
      }),
      tap(items => {
        this.rawItems.set(items);
        this.events.emit({ type: 'configured', items });
      })
    );
  }

  setMenuItems(items: readonly LeftMenuItem[]): void {
    const normalized = normalizeMenuItems(items);
    this.rawItems.set(normalized);
    this.events.emit({ type: 'configured', items: normalized });
  }

  setPermissions(permissions: readonly string[]): void {
    this.permissionValues.set(permissions);
  }

  setFeatureFlags(featureFlags: readonly string[]): void {
    this.featureFlagValues.set(featureFlags);
  }

  setViewport(viewport: LeftMenuViewport): void {
    this.viewportValue.set(viewport);
  }
}
