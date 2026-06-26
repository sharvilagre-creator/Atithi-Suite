import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { CurrentTheme, ThemeDetail, ThemeListItem, ThemeLookups, UpsertThemeRequest } from '../../core/models/theme-master.model';
import { TranslationService } from '../../core/services/translation.service';
import { ThemeMasterService } from '../../core/services/theme-master.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { ThemeMasterDialogComponent } from './theme-master-dialog.component';
import { ThemePreviewComponent } from './theme-preview.component';

@Component({
  selector: 'app-theme-master-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, ThemeMasterDialogComponent, ThemePreviewComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenities-master-surface mainTable-right theme-master-surface">
      <section class="legacy-client-title-row theme-master-title-row">
        <section class="theme-master-heading">
          <h3>{{ t('nav.theme-master', 'Theme Master') }}</h3>
          <span>{{ t('themeMaster.subtitle', 'Manage PMS themes, activation status, and the current default look.') }}</span>
        </section>
        <strong class="theme-master-count">{{ t('themeMaster.totalThemes', '{count} themes', { count: totalCount || rows.length }) }}</strong>
      </section>

      <section class="amenity-panel theme-master-panel">
        <header class="amenity-panel-toolbar theme-toolbar">
          <label class="amenity-toolbar-field">
            <input class="amenity-input" type="search" [(ngModel)]="search" [placeholder]="t('themeMaster.searchPlaceholder', 'Search theme name or identifier')" (keyup.enter)="load()" />
          </label>
          <label class="amenity-toolbar-field">
            <span>{{ t('common.status', 'Status') }}</span>
            <select class="amenity-select" [(ngModel)]="status">
              <option value="">{{ t('master.allStatus', 'All Status') }}</option>
              <option *ngFor="let item of lookups.statuses" [value]="item">{{ statusLabel(item) }}</option>
            </select>
          </label>
          <section class="toolbar-actions">
            <button class="amenity-secondary-button" type="button" (click)="clearFilters()">{{ t('common.clear', 'Clear') }}</button>
            <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
            <button class="amenity-primary-button" type="button" (click)="openCreate()">{{ t('themeMaster.addTheme', 'Add Theme') }}</button>
          </section>
        </header>

        @if (loading) {
          <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
        } @else if (error) {
          <app-amenity-empty-state [title]="t('themeMaster.unableToLoadThemes', 'Unable to load themes')" [message]="error" />
        } @else if (rows.length === 0) {
          <app-amenity-empty-state [title]="t('themeMaster.noThemesFound', 'No themes found')" [message]="t('themeMaster.noThemesMessage', 'Add a theme or adjust the filters.')" />
        } @else {
          <section class="amenity-table-wrap">
            <section class="amenity-table-scroll">
              <table class="amenity-grid room-setup-grid">
                <thead>
                  <tr>
                    <th><button class="amenity-sort-button" type="button" (click)="sortBy('id')">{{ t('common.code', 'Code') }}</button></th>
                    <th><button class="amenity-sort-button" type="button" (click)="sortBy('name')">{{ t('common.name', 'Name') }}</button></th>
                    <th><button class="amenity-sort-button" type="button" (click)="sortBy('status')">{{ t('common.status', 'Status') }}</button></th>
                    <th>{{ t('themeMaster.current', 'Current') }}</th>
                    <th>{{ t('themeMaster.manage', 'Manage') }}</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let row of rows">
                    <td>{{ row.id.slice(0, 8) }}</td>
                    <td>{{ row.themeName }}</td>
                    <td>{{ statusLabel(row.status) }}</td>
                    <td>{{ row.isCurrent ? t('common.yes', 'Yes') : t('common.no', 'No') }}</td>
                    <td class="amenity-actions theme-actions">
                      <button class="amenity-row-action" type="button" (click)="preview(row)">{{ t('themeMaster.preview', 'Preview') }}</button>
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button>
                      <button class="amenity-row-action" type="button" (click)="toggleStatus(row)">{{ row.status === 'Active' ? t('themeMaster.deactivate', 'Deactivate') : t('themeMaster.activate', 'Activate') }}</button>
                      <button class="amenity-row-action" type="button" [disabled]="row.isCurrent || row.status !== 'Active'" (click)="selectCurrent(row)">{{ t('themeMaster.setCurrent', 'Set Current') }}</button>
                      <button *ngIf="canDelete(row)" class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </section>
            <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[20, 50, 100]" (page)="changePage($event)" />
          </section>
        }

        @if (dialogOpen) {
          <app-theme-master-dialog
            [theme]="editingTheme"
            [lookups]="lookups"
            [saveError]="saveError"
            [fieldErrors]="fieldErrors"
            [saving]="saving"
            (saveTheme)="save($event)"
            (cancel)="closeDialog($event)"
            (uploadAsset)="uploadAsset($event.assetKey, $event.file)"
          />
        }

        @if (previewOpen) {
          <section class="amenity-modal-backdrop" role="presentation" (click)="previewOpen = false">
            <section class="amenity-modal theme-preview-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
              <h3 class="amenity-modal-title">{{ t('themeMaster.previewTitle', 'Theme Preview') }}</h3>
              <section class="amenity-modal-body">
                <app-theme-preview [theme]="previewTheme" />
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="previewOpen = false">{{ t('common.close', 'Close') }}</button>
              </footer>
            </section>
          </section>
        }
      </section>
    </section>
  `,
  styles: [
    `
      .theme-master-surface {
        min-height: calc(100vh - var(--erp-topbar-height, 60px));
        padding: 12px 14px 24px;
        background: #eef3f7;
        color: #13263b;
        font-family: Raleway, Arial, sans-serif;
      }

      .theme-master-title-row {
        align-items: end;
        margin: 0 0 12px;
        padding: 10px 12px;
        border: 1px solid var(--atithi-list-table-border-color);
        background: #fff;
      }

      .theme-master-heading {
        display: grid;
        gap: 4px;
        min-width: 0;
      }

      .theme-master-title-row h3 {
        margin: 0;
        color: #0f172a;
        font-size: 20px;
        font-weight: 850;
        letter-spacing: 0;
      }

      .theme-master-title-row span {
        color: #5f7384;
        font-size: 12px;
        font-weight: 700;
        line-height: 1.35;
      }

      .theme-master-count {
        display: inline-flex;
        align-items: center;
        min-height: 30px;
        border: 1px solid var(--atithi-list-table-border-color);
        background: #f8fbfe;
        color: #42596f;
        font-size: 12px;
        font-weight: 800;
        padding: 0 10px;
        white-space: nowrap;
      }

      .theme-master-panel {
        gap: 12px;
        border: 1px solid var(--atithi-list-table-border-color);
        background: #fff;
        padding: 12px;
        box-shadow: 0 1px 2px rgba(18, 38, 63, 0.04);
      }

      .theme-toolbar {
        grid-template-columns: minmax(280px, 1fr) 220px auto;
        gap: 12px;
        padding: 0 0 12px;
        border-bottom: 1px solid var(--atithi-list-table-cell-border-color);
      }

      .theme-master-panel .amenity-table-wrap {
        margin-top: 0;
        border: 1px solid var(--atithi-list-table-border-color);
        border-top: 2px solid var(--atithi-list-table-accent-color);
        background: var(--atithi-list-table-row-background-color);
      }

      .theme-master-panel .amenity-table-scroll {
        background: var(--atithi-list-table-row-background-color);
      }

      .theme-master-panel app-amenity-pager {
        display: block;
        border-top: 1px solid var(--atithi-list-table-cell-border-color);
      }

      .theme-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 4px;
      }

      .theme-actions button:disabled {
        cursor: default;
        opacity: 0.45;
      }

      .theme-preview-modal {
        width: min(1040px, calc(100vw - 48px));
      }

      @media (max-width: 900px) {
        .theme-master-title-row {
          align-items: flex-start;
          flex-direction: column;
        }

        .theme-toolbar {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class ThemeMasterPageComponent implements OnInit {
  private static readonly defaultThemeId = '11111111-1111-1111-1111-111111111115';
  private readonly service = inject(ThemeMasterService);
  private readonly translations = inject(TranslationService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  rows: ThemeListItem[] = [];
  lookups: ThemeLookups = { statuses: ['Active', 'Inactive'], fontFamilies: [], fontWeights: [], fontSizes: [], settingGuidance: [] };
  loading = false;
  saving = false;
  error = '';
  saveError = '';
  fieldErrors: Record<string, string[]> = {};
  search = '';
  status = '';
  sort = 'name';
  page = 1;
  size = 20;
  totalCount = 0;
  dialogOpen = false;
  editingTheme: ThemeDetail | null = null;
  previewOpen = false;
  previewTheme: CurrentTheme | null = null;

  ngOnInit() {
    this.applyQueryState();
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.load();
      },
      error: () => {
        this.error = this.t('themeMaster.unableToLoadLookups', 'Unable to load theme lookup values.');
        this.load();
      },
    });
  }

  load() {
    this.syncQueryState();
    this.loading = true;
    this.error = '';
    this.service.listThemes({ page: this.page, size: this.size, search: this.search, status: this.status, sort: this.sort }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.page = result.page;
        this.size = result.pageSize || result.size;
        this.loading = false;
      },
      error: () => {
        this.error = this.t('themeMaster.unableToLoadThemesMessage', 'Unable to load themes.');
        this.loading = false;
      },
    });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  clearFilters() {
    this.search = '';
    this.status = '';
    this.sort = 'name';
    this.page = 1;
    this.load();
  }

  sortBy(field: string) {
    this.sort = field;
    this.page = 1;
    this.load();
  }

  openCreate() {
    this.editingTheme = null;
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  edit(row: ThemeListItem) {
    this.fieldErrors = {};
    this.saveError = '';
    this.service.getTheme(row.id).subscribe({
      next: theme => {
        this.editingTheme = theme;
        this.dialogOpen = true;
      },
      error: () => (this.error = this.t('themeMaster.unableToLoadDetails', 'Unable to load theme details.')),
    });
  }

  save(request: UpsertThemeRequest) {
    this.saving = true;
    this.saveError = '';
    this.fieldErrors = {};
    const onSaved = (refreshCurrentTheme = false) => {
      this.saving = false;
      this.dialogOpen = false;
      if (refreshCurrentTheme) {
        this.service.getCurrentTheme().subscribe({ next: () => this.load(), error: () => this.load() });
        return;
      }
      this.load();
    };
    const onError = (error: HttpErrorResponse) => {
      this.saving = false;
      this.applySaveError(error);
    };

    if (this.editingTheme) {
      const wasCurrent = this.editingTheme.isCurrent;
      this.service.updateTheme(this.editingTheme.id, request).subscribe({ next: () => onSaved(wasCurrent), error: onError });
      return;
    }

    this.service.createTheme(request).subscribe({ next: () => onSaved(false), error: onError });
  }

  closeDialog(hasUnsavedChanges: boolean) {
    if (hasUnsavedChanges && !confirm(this.t('themeMaster.discardChanges', 'Discard unsaved changes?'))) return;
    this.dialogOpen = false;
  }

  remove(row: ThemeListItem) {
    if (!this.canDelete(row)) return;
    if (!confirm(this.t('themeMaster.deleteConfirm', 'Delete theme {name}?', { name: row.themeName }))) return;
    this.service.deleteTheme(row.id).subscribe({
      next: () => this.load(),
      error: (error: HttpErrorResponse) => (this.error = error.error?.message ?? this.t('themeMaster.unableToDelete', 'Unable to delete theme.')),
    });
  }

  canDelete(row: ThemeListItem) {
    return !row.isCurrent && row.id.toLowerCase() !== ThemeMasterPageComponent.defaultThemeId;
  }

  toggleStatus(row: ThemeListItem) {
    const nextStatus = row.status === 'Active' ? 'Inactive' : 'Active';
    this.service.changeThemeStatus(row.id, nextStatus).subscribe({
      next: () => this.load(),
      error: (error: HttpErrorResponse) => (this.error = error.error?.message ?? this.t('themeMaster.unableToChangeStatus', 'Unable to change theme status.')),
    });
  }

  selectCurrent(row: ThemeListItem) {
    this.service.selectCurrentTheme(row.id).subscribe({
      next: () => {
        this.service.getCurrentTheme().subscribe();
        this.load();
      },
      error: (error: HttpErrorResponse) => (this.error = error.error?.message ?? this.t('themeMaster.unableToSelectCurrent', 'Unable to select current theme.')),
    });
  }

  preview(row: ThemeListItem) {
    this.service.getThemePreview(row.id).subscribe({
      next: theme => {
        this.previewTheme = theme;
        this.previewOpen = true;
      },
      error: () => (this.error = this.t('themeMaster.unableToPreview', 'Unable to preview theme.')),
    });
  }

  uploadAsset(assetKey: string, file: File) {
    if (!this.editingTheme) return;
    this.service.uploadThemeAsset(this.editingTheme.id, assetKey, file).subscribe({
      next: () => this.edit(this.editingTheme!),
      error: (error: HttpErrorResponse) => this.applySaveError(error),
    });
  }

  private applySaveError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? this.t('themeMaster.unableToSave', 'Unable to save theme.');
    this.fieldErrors = error.error?.errors ?? {};
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  statusLabel(status: string | null | undefined) {
    if (!status) return '-';
    const normalized = status.trim().toLowerCase();
    if (normalized === 'active') return this.t('master.value.active', 'Active');
    if (normalized === 'inactive') return this.t('master.value.inactive', 'Inactive');
    return this.t(`themeMaster.status.${normalized}`, status);
  }

  private applyQueryState() {
    const params = this.route.snapshot.queryParamMap;
    this.search = params.get('search') ?? '';
    this.status = params.get('status') ?? '';
    this.sort = params.get('sort') ?? 'name';
    this.page = this.toPositiveNumber(params.get('page'), 1);
    this.size = this.toPositiveNumber(params.get('size'), 20);
  }

  private syncQueryState() {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        search: this.search.trim() || null,
        status: this.status || null,
        sort: this.sort === 'name' ? null : this.sort,
        page: this.page === 1 ? null : this.page,
        size: this.size === 20 ? null : this.size,
      },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  private toPositiveNumber(value: string | null, fallback: number) {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed > 0 ? parsed : fallback;
  }
}
