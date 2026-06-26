import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import type { BookingSource, SourceChannelLookups, UpsertBookingSourceRequest } from '../../core/models/source-channel.model';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { SourceChannelUnsavedChangesService } from './source-channel-unsaved-changes.service';

@Component({
  selector: 'app-booking-source-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar source-channel-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" [placeholder]="t('master.searchCodeOrName', 'Search code or name')" (keyup.enter)="load()" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">{{ t('sourceChannels.addBookingSource', 'Add Booking Source') }}</button>
        </section>
      </header>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('sourceChannels.unableToLoadBookingSources', 'Unable to load booking sources')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('sourceChannels.noBookingSourcesFound', 'No booking source records found')" [message]="t('sourceChannels.emptyBookingSources', 'Add a booking source or adjust the filters.')" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid">
              <thead>
                <tr>
                  <th>{{ t('sourceChannels.bookingSourceCode', 'Booking Source Code') }}</th>
                  <th>{{ t('sourceChannels.bookingSourceName', 'Booking Source Name') }}</th>
                  <th>{{ t('sourceChannels.sourceType', 'Source Type') }}</th>
                  <th>{{ t('sourceChannels.commissionApplicable', 'Commission Applicable') }}</th>
                  <th>{{ t('common.displayOrder', 'Display Order') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.bookingSourceCode }}</td>
                  <td>{{ row.bookingSourceName }}</td>
                  <td>{{ displayValue(row.sourceType) }}</td>
                  <td>{{ yesNo(row.commissionApplicable) }}</td>
                  <td>{{ row.displayOrder }}</td>
                  <td>{{ displayValue(row.status) }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button>
                    <button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section class="amenity-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ editingRow ? t('sourceChannels.editBookingSource', 'Edit Booking Source') : t('sourceChannels.addBookingSource', 'Add Booking Source') }}</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()" (input)="markDialogDirty()" (change)="markDialogDirty()">
              <section class="amenity-modal-body guest-form-grid">
                <label class="amenity-field"><span>{{ t('sourceChannels.bookingSourceCode', 'Booking Source Code') }} <b>*</b></span><input class="amenity-input" required name="bookingSourceCode" [(ngModel)]="draft.bookingSourceCode" /><small *ngIf="fieldError('bookingSourceCode')">{{ fieldError('bookingSourceCode') }}</small></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.bookingSourceName', 'Booking Source Name') }} <b>*</b></span><input class="amenity-input" required name="bookingSourceName" [(ngModel)]="draft.bookingSourceName" /><small *ngIf="fieldError('bookingSourceName')">{{ fieldError('bookingSourceName') }}</small></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.sourceType', 'Source Type') }} <b>*</b></span><select class="amenity-select" required name="sourceType" [(ngModel)]="draft.sourceType"><option *ngFor="let type of lookups.sourceTypes" [value]="type">{{ displayValue(type) }}</option></select><small *ngIf="fieldError('sourceType')">{{ fieldError('sourceType') }}</small></label>
                <label class="amenity-field checkbox-field"><span>{{ t('sourceChannels.commissionApplicable', 'Commission Applicable') }} <b>*</b></span><input type="checkbox" name="commissionApplicable" [(ngModel)]="draft.commissionApplicable" /></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.defaultCommissionType', 'Default Commission Type') }}</span><select class="amenity-select" name="defaultCommissionType" [(ngModel)]="draft.defaultCommissionType"><option *ngFor="let type of lookups.commissionTypes" [value]="type">{{ displayValue(type) }}</option></select></label>
                <label class="amenity-field"><span>{{ t('sourceChannels.defaultCommissionValue', 'Default Commission Value') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="defaultCommissionValue" [(ngModel)]="draft.defaultCommissionValue" /><small *ngIf="fieldError('defaultCommissionValue')">{{ fieldError('defaultCommissionValue') }}</small></label>
                <label class="amenity-field"><span>{{ t('common.displayOrder', 'Display Order') }}</span><input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                <label class="amenity-field"><span>{{ t('common.status', 'Status') }} <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option *ngFor="let item of lookups.statuses" [value]="item">{{ displayValue(item) }}</option></select></label>
                <label class="amenity-field span-2"><span>{{ t('sourceChannels.externalSourceCode', 'External Source Code') }}</span><input class="amenity-input" name="externalSourceCode" [(ngModel)]="draft.externalSourceCode" /></label>
              </section>
              <p class="amenity-error" *ngIf="saveError">{{ saveError }}</p>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">{{ t('common.cancel', 'Cancel') }}</button>
                <button class="amenity-primary-button" type="submit">{{ t('common.save', 'Save') }}</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
  styles: [
    `
      .source-channel-toolbar {
        grid-template-columns: minmax(280px, 1fr) auto;
        align-items: end;
        gap: 10px;
      }

      .source-channel-toolbar .amenity-toolbar-field {
        max-width: 520px;
      }

      @media (max-width: 900px) {
        .source-channel-toolbar {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class BookingSourcePageComponent implements OnInit, OnDestroy {
  private readonly service = inject(SourceChannelService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly unsavedChanges = inject(SourceChannelUnsavedChangesService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  rows: BookingSource[] = [];
  lookups: SourceChannelLookups = { sourceTypes: [], agentTypes: [], commissionTypes: [], statuses: ['Active', 'Inactive'], hotels: [] };
  loading = false;
  error = '';
  saveError = '';
  fieldErrors: Record<string, string[]> = {};
  search = '';
  sourceType = '';
  status = '';
  page = 1;
  size = 20;
  totalCount = 0;
  dialogOpen = false;
  dialogDirty = false;
  editingRow: BookingSource | null = null;
  draft: UpsertBookingSourceRequest = this.emptyDraft();

  ngOnInit() {
    this.applyQueryState();
    this.registerShellFilters();
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.registerShellFilters();
        this.load();
      },
      error: () => {
        this.error = this.t('master.lookupLoadError', 'Unable to load lookup values.');
        this.load();
      },
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    this.unsavedChanges.clear();
  }

  load() {
    this.syncQueryState();
    this.loading = true;
    this.error = '';
    this.service.listBookingSources({ page: this.page, size: this.size, search: this.search, sourceType: this.sourceType, status: this.status }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.page = result.page;
        this.size = result.pageSize || result.size;
        this.loading = false;
      },
      error: () => {
        this.error = this.t('sourceChannels.loadBookingSourcesError', 'Unable to load booking sources.');
        this.loading = false;
      },
    });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  openDialog() {
    this.editingRow = null;
    this.draft = this.emptyDraft();
    this.dialogDirty = false;
    this.syncUnsavedState();
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  edit(row: BookingSource) {
    this.editingRow = row;
    this.draft = { ...row };
    this.dialogDirty = false;
    this.syncUnsavedState();
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  closeDialog(checkDirty = false) {
    if (checkDirty && this.hasUnsavedChanges() && !confirm(this.t('common.discardUnsavedChanges', 'Discard unsaved changes?'))) return;
    this.dialogOpen = false;
    this.dialogDirty = false;
    this.syncUnsavedState();
  }

  save() {
    this.fieldErrors = {};
    this.saveError = '';
    const request = { ...this.draft };
    const onSaved = () => {
      this.dialogOpen = false;
      this.dialogDirty = false;
      this.syncUnsavedState();
      this.load();
    };
    if (this.editingRow) {
      this.service.updateBookingSource(this.editingRow.id, request).subscribe({
        next: onSaved,
        error: (error: HttpErrorResponse) => this.applyError(error),
      });
      return;
    }

    this.service.createBookingSource(request).subscribe({
      next: onSaved,
      error: (error: HttpErrorResponse) => this.applyError(error),
    });
  }

  remove(row: BookingSource) {
    if (!confirm(this.t('sourceChannels.deleteBookingSourceConfirm', 'Delete booking source {code}?', { code: row.bookingSourceCode }))) return;
    this.service.deleteBookingSource(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('sourceChannels.deleteBookingSourceError', 'Unable to delete booking source.')),
    });
  }

  fieldError(field: string) {
    return this.fieldErrors[field]?.[0] ?? '';
  }

  hasUnsavedChanges() {
    return this.dialogOpen && this.dialogDirty;
  }

  markDialogDirty() {
    this.dialogDirty = true;
    this.syncUnsavedState();
  }

  yesNo(value: boolean) {
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  displayValue(value: string | null | undefined) {
    if (!value) return '-';
    return this.t(`master.value.${this.valueKey(value)}`, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private applyError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? this.t('sourceChannels.saveBookingSourceError', 'Unable to save booking source.');
    this.fieldErrors = error.error?.errors ?? {};
    this.markDialogDirty();
  }

  private applyQueryState() {
    const params = this.route.snapshot.queryParamMap;
    this.search = params.get('search') ?? '';
    this.sourceType = params.get('sourceType') ?? '';
    this.status = params.get('status') ?? '';
    this.page = this.toPositiveNumber(params.get('page'), 1);
    this.size = this.toPositiveNumber(params.get('size'), 20);
  }

  private syncQueryState() {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        search: this.search.trim() || null,
        sourceType: this.sourceType || null,
        status: this.status || null,
        page: this.page === 1 ? null : this.page,
        size: this.size === 20 ? null : this.size,
      },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  private syncUnsavedState() {
    this.unsavedChanges.setDirty(this.hasUnsavedChanges());
  }

  private registerShellFilters(): void {
    const config = this.bookingSourceShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private bookingSourceShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'source-channels-booking-sources',
      title: this.t('sourceChannels.filtersTitle', 'Source channel filters'),
      fields: [
        {
          id: 'sourceType',
          label: this.t('sourceChannels.sourceType', 'Source Type'),
          type: 'select',
          options: this.sourceTypeOptions(),
          width: 'lg',
        },
        {
          id: 'status',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: this.statusOptions(),
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      sourceType: this.sourceType,
      status: this.status,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.sourceType = values['sourceType'] || '';
    this.status = values['status'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private sourceTypeOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('sourceChannels.allSourceTypes', 'All Source Types'), value: '' },
      ...this.lookups.sourceTypes.map(type => ({ label: this.displayValue(type), value: type })),
    ];
  }

  private statusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allStatus', 'All Status'), value: '' },
      ...this.lookups.statuses.map(status => ({ label: this.displayValue(status), value: status })),
    ];
  }

  private toPositiveNumber(value: string | null, fallback: number) {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed > 0 ? parsed : fallback;
  }

  private emptyDraft(): UpsertBookingSourceRequest {
    return {
      bookingSourceCode: '',
      bookingSourceName: '',
      sourceType: 'Direct',
      commissionApplicable: false,
      defaultCommissionType: 'None',
      defaultCommissionValue: 0,
      externalSourceCode: '',
      displayOrder: 0,
      status: 'Active',
    };
  }

  private valueKey(value: string) {
    return String(value)
      .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
      .replace(/[\s_/]+/g, '-')
      .toLowerCase();
  }
}
