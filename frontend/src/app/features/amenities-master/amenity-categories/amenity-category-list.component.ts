import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, switchMap, takeUntil } from 'rxjs';
import { AmenityMasterService } from '../../../core/services/amenity-master.service';
import { TranslationService } from '../../../core/services/translation.service';
import type { AmenityCategoryForm, AmenityCategoryRow, ListQuery } from '../../../core/models/amenity.model';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
} from '../../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../shared/amenity-toast.component';
import { parseListQuery, sortExpression, toQueryParams } from '../amenity-list-query';
import { apiErrorMessage } from '../amenity-form-errors';
import { AmenityCategoryDialogComponent } from './amenity-category-dialog.component';

type SortDirection = 'asc' | 'desc';

@Component({
  selector: 'app-amenity-category-list',
  standalone: true,
  imports: [TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, AmenityCategoryDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar amenity-category-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" #searchBox [placeholder]="'amenitiesMaster.searchCategories' | t" [attr.aria-label]="'amenitiesMaster.searchCategories' | t" [value]="query().search" (keyup.enter)="applySearch(searchBox.value)" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch(searchBox.value)">{{ 'common.search' | t }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">{{ 'amenitiesMaster.addCategory' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'amenitiesMaster.loadingCategories' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'amenitiesMaster.unableToLoadCategories' | t" [message]="error()!" />
      } @else if (rows().length === 0) {
        <app-amenity-empty-state [title]="'amenitiesMaster.noCategoriesFound' | t" [message]="'amenitiesMaster.emptyCategories' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid amenity-category-grid">
              <thead>
                <tr>
                  <th scope="col" class="col-code" [attr.aria-sort]="ariaSort('categoryCode')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('categoryCode') === 'asc'"
                      [class.desc]="sortState('categoryCode') === 'desc'"
                      type="button"
                      (click)="changeSort('categoryCode')"
                    >
                      {{ 'amenitiesMaster.code' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-name" [attr.aria-sort]="ariaSort('categoryName')">
                    <button
                      class="amenity-sort-button"
                      [class.asc]="sortState('categoryName') === 'asc'"
                      [class.desc]="sortState('categoryName') === 'desc'"
                      type="button"
                      (click)="changeSort('categoryName')"
                    >
                      {{ 'amenitiesMaster.name' | t }}
                    </button>
                  </th>
                  <th scope="col" class="col-description">{{ 'common.description' | t }}</th>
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
                @for (row of rows(); track row.id) {
                  <tr>
                    <td>{{ row.categoryCode }}</td>
                    <td>{{ row.categoryName }}</td>
                    <td>{{ row.description || '-' }}</td>
                    <td>{{ row.displayOrder }}</td>
                    <td>{{ statusKey(row.status) | t }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="openDialog(row)">{{ 'common.edit' | t }}</button>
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
        <app-amenity-category-dialog [category]="editingCategory()" (saved)="saveCategory($event)" (cancel)="closeDialog()" />
      }
    </section>
  `,
  styles: [`
    .amenity-category-toolbar {
      grid-template-columns: minmax(280px, 1fr) auto;
      align-items: end;
    }

    .amenity-category-toolbar .amenity-toolbar-field {
      max-width: 520px;
    }

    @media (max-width: 900px) {
      .amenity-category-toolbar {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class AmenityCategoryListComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(AmenityMasterService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly destroy$ = new Subject<void>();
  private unregisterShellFilters: (() => void) | null = null;
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly rows = signal<AmenityCategoryRow[]>([]);
  readonly totalCount = signal(0);
  readonly query = signal<ListQuery>({ page: 1, size: 8, sort: 'displayOrder:asc', search: '' });
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly dialogOpen = signal(false);
  readonly editingCategory = signal<AmenityCategoryRow | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);

  ngOnInit() {
    this.registerShellFilters();
    this.route.queryParamMap
      .pipe(
        takeUntil(this.destroy$),
        switchMap(params => {
          const query = parseListQuery(params, { sort: 'displayOrder:asc' });
          this.query.set(query);
          this.loading.set(true);
          this.error.set(null);
          return this.service.listCategories(query);
        })
      )
      .subscribe({
        next: result => {
          this.rows.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: err => {
          this.error.set(apiErrorMessage(err, this.t('amenitiesMaster.categoriesLoadFailed')));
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
    this.navigate({ ...this.query(), page: 1, search });
  }

  changePage(event: AmenityPageEvent) {
    this.navigate({ ...this.query(), page: event.pageIndex + 1, size: event.pageSize });
  }

  changeSort(column: string) {
    const currentDirection = this.sortState(column);
    const nextDirection = currentDirection === 'asc' ? 'desc' : currentDirection === 'desc' ? '' : 'asc';
    this.navigate({ ...this.query(), page: 1, sort: sortExpression(column, nextDirection) ?? 'displayOrder:asc' });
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

  statusKey(status: string) {
    return status === 'Inactive' ? 'amenitiesMaster.status.inactive' : 'amenitiesMaster.status.active';
  }

  openDialog(category?: AmenityCategoryRow) {
    this.editingCategory.set(category ?? null);
    this.dialogOpen.set(true);
  }

  closeDialog() {
    this.dialogOpen.set(false);
    this.editingCategory.set(null);
  }

  saveCategory(value: AmenityCategoryForm) {
    const category = this.editingCategory();
    if (category) {
      this.service.updateCategory(category.id, value).subscribe({
        next: () => {
          this.closeDialog();
          this.afterSave();
        },
        error: (err: unknown) => this.showToast(apiErrorMessage(err, this.t('amenitiesMaster.categorySaveFailed')), 'error', 4200),
      });
      return;
    }

    this.service.createCategory(value).subscribe({
      next: () => {
        this.closeDialog();
        this.afterSave();
      },
      error: (err: unknown) => this.showToast(apiErrorMessage(err, this.t('amenitiesMaster.categorySaveFailed')), 'error', 4200),
    });
  }

  private afterSave() {
    this.showToast(this.t('amenitiesMaster.categorySaved'));
    this.reload();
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
    this.navigate(this.query());
  }

  private registerShellFilters(): void {
    const config: ShellTopFilterConfig = {
      screenId: 'amenities-master-categories',
      title: this.translations.translateOrDefault('amenitiesMaster.filtersTitle', 'Amenity filters'),
      fields: [],
      values: {},
    };
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private navigate(query: ListQuery) {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams(query),
    });
  }

  private t(key: string, params?: Record<string, string | number>) {
    return this.translations.translate(key, params);
  }
}
