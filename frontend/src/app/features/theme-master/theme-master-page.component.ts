import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import type { CurrentTheme, ThemeDetail, ThemeListItem, ThemeLookups, UpsertThemeRequest } from '../../core/models/theme-master.model';
import { ThemeMasterService } from '../../core/services/theme-master.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { ThemeMasterDialogComponent } from './theme-master-dialog.component';
import { ThemePreviewComponent } from './theme-preview.component';

@Component({
  selector: 'app-theme-master-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, ThemeMasterDialogComponent, ThemePreviewComponent],
  template: `
    <section class="amenities-master-surface mainTable-right">
      <section class="amenity-panel">
        <header class="amenity-panel-toolbar theme-toolbar">
          <label class="amenity-toolbar-field">
            <input class="amenity-input" type="search" [(ngModel)]="search" placeholder="Search theme name or identifier" (keyup.enter)="load()" />
          </label>
          <label class="amenity-toolbar-field">
            <span>Status</span>
            <select class="amenity-select" [(ngModel)]="status">
              <option value="">All Status</option>
              <option *ngFor="let item of lookups.statuses" [value]="item">{{ item }}</option>
            </select>
          </label>
          <section class="toolbar-actions">
            <button class="amenity-secondary-button" type="button" (click)="clearFilters()">Clear</button>
            <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
            <button class="amenity-primary-button" type="button" (click)="openCreate()">Add Theme</button>
          </section>
        </header>

        @if (loading) {
          <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
        } @else if (error) {
          <app-amenity-empty-state title="Unable to load themes" [message]="error" />
        } @else if (rows.length === 0) {
          <app-amenity-empty-state title="No themes found" message="Add a theme or adjust the filters." />
        } @else {
          <section class="amenity-table-wrap">
            <section class="amenity-table-scroll">
              <table class="amenity-grid room-setup-grid">
                <thead>
                  <tr>
                    <th><button class="amenity-sort-button" type="button" (click)="sortBy('id')">Code</button></th>
                    <th><button class="amenity-sort-button" type="button" (click)="sortBy('name')">Name</button></th>
                    <th><button class="amenity-sort-button" type="button" (click)="sortBy('status')">Status</button></th>
                    <th>Current</th>
                    <th>Manage</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let row of rows">
                    <td>{{ row.id.slice(0, 8) }}</td>
                    <td>{{ row.themeName }}</td>
                    <td>{{ row.status }}</td>
                    <td>{{ row.isCurrent ? 'Yes' : 'No' }}</td>
                    <td class="amenity-actions theme-actions">
                      <button class="amenity-row-action" type="button" (click)="preview(row)">Preview</button>
                      <button class="amenity-row-action" type="button" (click)="edit(row)">Edit</button>
                      <button class="amenity-row-action" type="button" (click)="toggleStatus(row)">{{ row.status === 'Active' ? 'Deactivate' : 'Activate' }}</button>
                      <button class="amenity-row-action" type="button" [disabled]="row.isCurrent || row.status !== 'Active'" (click)="selectCurrent(row)">Set Current</button>
                      <button class="amenity-row-action warn" type="button" [disabled]="row.isCurrent" (click)="remove(row)">Delete</button>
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
              <h3 class="amenity-modal-title">Theme Preview</h3>
              <section class="amenity-modal-body">
                <app-theme-preview [theme]="previewTheme" />
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="previewOpen = false">Close</button>
              </footer>
            </section>
          </section>
        }
      </section>
    </section>
  `,
  styles: [
    `
      .theme-toolbar {
        grid-template-columns: minmax(280px, 1fr) 220px auto;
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
        .theme-toolbar {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class ThemeMasterPageComponent implements OnInit {
  private readonly service = inject(ThemeMasterService);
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
        this.error = 'Unable to load theme lookup values.';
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
        this.error = 'Unable to load themes.';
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
      error: () => (this.error = 'Unable to load theme details.'),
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

    this.service.createTheme(request).subscribe({
      next: created => {
        if (created.status === 'Active') {
          this.service.selectCurrentTheme(created.id).subscribe({
            next: () => onSaved(true),
            error: () => onSaved(false),
          });
          return;
        }

        onSaved(false);
      },
      error: onError,
    });
  }

  closeDialog(hasUnsavedChanges: boolean) {
    if (hasUnsavedChanges && !confirm('Discard unsaved changes?')) return;
    this.dialogOpen = false;
  }

  remove(row: ThemeListItem) {
    if (!confirm(`Delete theme ${row.themeName}?`)) return;
    this.service.deleteTheme(row.id).subscribe({
      next: () => this.load(),
      error: (error: HttpErrorResponse) => (this.error = error.error?.message ?? 'Unable to delete theme.'),
    });
  }

  toggleStatus(row: ThemeListItem) {
    const nextStatus = row.status === 'Active' ? 'Inactive' : 'Active';
    this.service.changeThemeStatus(row.id, nextStatus).subscribe({
      next: () => this.load(),
      error: (error: HttpErrorResponse) => (this.error = error.error?.message ?? 'Unable to change theme status.'),
    });
  }

  selectCurrent(row: ThemeListItem) {
    this.service.selectCurrentTheme(row.id).subscribe({
      next: () => {
        this.service.getCurrentTheme().subscribe();
        this.load();
      },
      error: (error: HttpErrorResponse) => (this.error = error.error?.message ?? 'Unable to select current theme.'),
    });
  }

  preview(row: ThemeListItem) {
    this.service.getThemePreview(row.id).subscribe({
      next: theme => {
        this.previewTheme = theme;
        this.previewOpen = true;
      },
      error: () => (this.error = 'Unable to preview theme.'),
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
    this.saveError = error.error?.message ?? 'Unable to save theme.';
    this.fieldErrors = error.error?.errors ?? {};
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
