import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, forkJoin, switchMap, takeUntil } from 'rxjs';
import { AmenityMasterService } from '../../../core/services/amenity-master.service';
import { TranslationService } from '../../../core/services/translation.service';
import type { AmenityCategoryRow, AmenityForm, AmenityLevel, AmenityRow, ListQuery } from '../../../core/models/amenity.model';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../shared/amenity-toast.component';
import { parseListQuery, sortExpression, toQueryParams } from '../amenity-list-query';
import { apiErrorMessage } from '../amenity-form-errors';
import { AmenityDialogComponent } from './amenity-dialog.component';

type SortDirection = 'asc' | 'desc';

@Component({
  selector: 'app-amenity-list',
  standalone: true,
  imports: [TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, AmenityDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar amenity-master-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" #searchBox [placeholder]="'amenitiesMaster.searchAmenities' | t" [attr.aria-label]="'amenitiesMaster.searchAmenities' | t" [value]="query().search" (keyup.enter)="applySearch(searchBox.value)" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch(searchBox.value)">{{ 'common.search' | t }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">{{ 'amenitiesMaster.addAmenity' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'amenitiesMaster.loadingAmenities' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'amenitiesMaster.unableToLoadAmenities' | t" [message]="error()!" />
      } @else if (rows().length === 0) {
        <app-amenity-empty-state [title]="'amenitiesMaster.noAmenitiesFound' | t" [message]="'amenitiesMaster.emptyAmenities' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid amenity-master-grid">
              <thead>
                <tr>
                  <th scope="col" class="col-code" [attr.aria-sort]="ariaSort('amenityCode')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('amenityCode') === 'asc'"
                      [class.desc]="sortState('amenityCode') === 'desc'"
                      type="button"
                      (click)="changeSort('amenityCode')"
                    >
                      {{ 'amenitiesMaster.code' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-name" [attr.aria-sort]="ariaSort('name')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('name') === 'asc'"
                      [class.desc]="sortState('name') === 'desc'"
                      type="button"
                      (click)="changeSort('name')"
                    >
                      {{ 'amenitiesMaster.name' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-category" [attr.aria-sort]="ariaSort('category')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('category') === 'asc'"
                      [class.desc]="sortState('category') === 'desc'"
                      type="button"
                      (click)="changeSort('category')"
                    >
                      {{ 'amenitiesMaster.category' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-level" [attr.aria-sort]="ariaSort('amenityLevel')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('amenityLevel') === 'asc'"
                      [class.desc]="sortState('amenityLevel') === 'desc'"
                      type="button"
                      (click)="changeSort('amenityLevel')"
                    >
                      {{ 'amenitiesMaster.level' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-charge">{{ 'amenitiesMaster.charge' | t }}</th>
                  <th scope="col" class="col-order" [attr.aria-sort]="ariaSort('displayOrder')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('displayOrder') === 'asc'"
                      [class.desc]="sortState('displayOrder') === 'desc'"
                      type="button"
                      (click)="changeSort('displayOrder')"
                    >
                      {{ 'amenitiesMaster.order' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-status" [attr.aria-sort]="ariaSort('status')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('status') === 'asc'"
                      [class.desc]="sortState('status') === 'desc'"
                      type="button"
                      (click)="changeSort('status')"
                    >
                      {{ 'common.status' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-actions">{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows(); track row.amenityId) {
                  <tr>
                    <td>{{ row.amenityCode }}</td>
                    <td>{{ row.name }}</td>
                    <td>{{ row.amenityCategoryName || '-' }}</td>
                    <td>{{ levelKey(row.amenityLevel) | t }}</td>
                    <td>{{ row.isChargeable ? (row.defaultChargeAmount ?? 0) : ('amenitiesMaster.free' | t) }}</td>
                    <td>{{ row.displayOrder }}</td>
                    <td>{{ statusKey(row.status) | t }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="openDialog(row)">{{ 'common.edit' | t }}</button>
                      <button class="amenity-row-action warn delete-icon-action" type="button" (click)="deleteAmenity(row)">{{ 'common.delete' | t }}</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="totalCount()"
            [pageIndex]="query().page - 1"
            [pageSize]="query().size"
            [pageSizeOptions]="[8, 20, 50, 100]"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (dialogOpen()) {
        <app-amenity-dialog [amenity]="editingAmenity()" [categories]="categories()" (saved)="saveAmenity($event)" (cancel)="closeDialog()" />
      }
    </section>
  `,
  styles: [`
    .amenity-master-toolbar {
      grid-template-columns: minmax(280px, 1fr) auto;
      align-items: end;
    }

    .amenity-master-toolbar .amenity-toolbar-field {
      max-width: 520px;
    }

    @media (max-width: 900px) {
      .amenity-master-toolbar {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class AmenityListComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(AmenityMasterService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly destroy$ = new Subject<void>();
  private unregisterShellFilters: (() => void) | null = null;
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly rows = signal<AmenityRow[]>([]);
  readonly categories = signal<AmenityCategoryRow[]>([]);
  readonly totalCount = signal(0);
  readonly query = signal<ListQuery>({ page: 1, size: 8, sort: 'displayOrder:asc', search: '' });
  readonly levelFilter = signal<AmenityLevel | ''>('');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly dialogOpen = signal(false);
  readonly editingAmenity = signal<AmenityRow | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);

  ngOnInit() {
    this.route.queryParamMap
      .pipe(
        takeUntil(this.destroy$),
        switchMap(params => {
          const query = parseListQuery(params, { sort: 'displayOrder:asc' });
          const level = (params.get('level') ?? '') as AmenityLevel | '';
          this.query.set(query);
          this.levelFilter.set(level);
          this.registerShellFilters();
          this.loading.set(true);
          this.error.set(null);
          return forkJoin({
            amenities: this.service.listAmenities({ ...query, level }),
            categories: this.service.listCategories({ page: 1, size: 100, sort: 'categoryName:asc' }),
          });
        })
      )
      .subscribe({
        next: result => {
          this.rows.set(result.amenities.items);
          this.totalCount.set(result.amenities.totalCount);
          this.categories.set(result.categories.items);
          this.loading.set(false);
        },
        error: err => {
          this.error.set(apiErrorMessage(err, this.t('amenitiesMaster.amenitiesLoadFailed')));
          this.loading.set(false);
        },
      });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    this.destroy$.next();
    this.destroy$.complete();
    if (this.toastTimer) clearTimeout(this.toastTimer);
  }

  applySearch(search: string) {
    this.navigate({ ...this.query(), page: 1, search }, { level: this.levelFilter() || null });
  }

  applyLevel(level: AmenityLevel | '') {
    this.navigate({ ...this.query(), page: 1 }, { level: level || null });
  }

  changePage(event: AmenityPageEvent) {
    this.navigate({ ...this.query(), page: event.pageIndex + 1, size: event.pageSize }, { level: this.levelFilter() || null });
  }

  changeSort(column: string) {
    const currentDirection = this.sortState(column);
    const nextDirection = currentDirection === 'asc' ? 'desc' : currentDirection === 'desc' ? '' : 'asc';
    this.navigate(
      { ...this.query(), page: 1, sort: sortExpression(column, nextDirection) ?? 'displayOrder:asc' },
      { level: this.levelFilter() || null }
    );
  }

  sortState(column: string): SortDirection | '' {
    const [active, direction] = (this.query().sort ?? '').split(':');
    return active === column && (direction === 'asc' || direction === 'desc') ? direction : '';
  }

  ariaSort(column: string) {
    const direction = this.sortState(column);
    if (direction === 'asc') return 'ascending';
    if (direction === 'desc') return 'descending';
    return 'none';
  }

  levelKey(level: string) {
    if (level === 'Hotel') return 'amenitiesMaster.level.hotel';
    if (level === 'RoomType') return 'amenitiesMaster.level.roomType';
    return 'amenitiesMaster.level.both';
  }

  statusKey(status: string) {
    return status === 'Inactive' ? 'amenitiesMaster.status.inactive' : 'amenitiesMaster.status.active';
  }

  openDialog(amenity?: AmenityRow) {
    this.editingAmenity.set(amenity ?? null);
    this.dialogOpen.set(true);
  }

  closeDialog() {
    this.dialogOpen.set(false);
    this.editingAmenity.set(null);
  }

  saveAmenity(value: AmenityForm) {
    const amenity = this.editingAmenity();
    if (amenity) {
      this.service.updateAmenity(amenity.amenityId, value).subscribe({
        next: () => {
          this.closeDialog();
          this.afterSave();
        },
        error: (err: unknown) => this.showToast(apiErrorMessage(err, this.t('amenitiesMaster.amenitySaveFailed')), 'error', 4200),
      });
      return;
    }

    this.service.createAmenity(value).subscribe({
      next: () => {
        this.closeDialog();
        this.afterSave();
      },
      error: (err: unknown) => this.showToast(apiErrorMessage(err, this.t('amenitiesMaster.amenitySaveFailed')), 'error', 4200),
    });
  }

  private afterSave() {
    this.showToast(this.t('amenitiesMaster.amenitySaved'));
    this.reload();
  }

  deleteAmenity(amenity: AmenityRow) {
    if (!window.confirm(this.t('amenitiesMaster.deleteAmenityConfirm', { name: amenity.name }))) return;
    this.service.deleteAmenity(amenity.amenityId).subscribe({
      next: () => {
        this.showToast(this.t('amenitiesMaster.amenityDeleted'));
        this.reload();
      },
      error: err => this.showToast(apiErrorMessage(err, this.t('amenitiesMaster.amenityDeleteFailed')), 'error', 4200),
    });
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2400) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }

  private reload() {
    this.navigate(this.query(), { level: this.levelFilter() || null });
  }

  private registerShellFilters(): void {
    const config = this.amenityShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private amenityShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'amenities-master-amenities',
      title: this.td('amenitiesMaster.filtersTitle', 'Amenity filters'),
      fields: [
        {
          id: 'level',
          label: this.t('amenitiesMaster.level'),
          type: 'select',
          options: this.levelOptions(),
        },
      ],
      values: { level: this.levelFilter() },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private levelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('amenitiesMaster.allLevels'), value: '' },
      { label: this.t('amenitiesMaster.level.hotel'), value: 'Hotel' },
      { label: this.t('amenitiesMaster.level.roomType'), value: 'RoomType' },
      { label: this.t('amenitiesMaster.level.both'), value: 'Both' },
    ];
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.applyLevel((values['level'] || '') as AmenityLevel | '');
  }

  private navigate(query: ListQuery, extra: Record<string, string | null> = {}) {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams(query, extra),
    });
  }

  private t(key: string, params?: Record<string, string | number>) {
    return this.translations.translate(key, params);
  }

  private td(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
