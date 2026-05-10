import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import type { BookingSource, SourceChannelLookups, UpsertBookingSourceRequest } from '../../core/models/source-channel.model';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { SourceChannelUnsavedChangesService } from './source-channel-unsaved-changes.service';

@Component({
  selector: 'app-booking-source-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" placeholder="Search code or name" (keyup.enter)="load()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Source Type</span>
          <select [(ngModel)]="sourceType">
            <option value="">All Source Types</option>
            <option *ngFor="let type of lookups.sourceTypes" [value]="type">{{ type }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select [(ngModel)]="status">
            <option value="">All Status</option>
            <option *ngFor="let item of lookups.statuses" [value]="item">{{ item }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">Add Booking Source</button>
        </section>
      </header>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load booking sources" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No booking source records found" message="Add a booking source or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid">
              <thead>
                <tr>
                  <th>Booking Source Code</th>
                  <th>Booking Source Name</th>
                  <th>Source Type</th>
                  <th>Commission Applicable</th>
                  <th>Display Order</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.bookingSourceCode }}</td>
                  <td>{{ row.bookingSourceName }}</td>
                  <td>{{ row.sourceType }}</td>
                  <td>{{ row.commissionApplicable ? 'Yes' : 'No' }}</td>
                  <td>{{ row.displayOrder }}</td>
                  <td>{{ row.status }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action" type="button" (click)="edit(row)">Edit</button>
                    <button class="amenity-row-action warn" type="button" (click)="remove(row)">Delete</button>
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
            <h3 class="amenity-modal-title">{{ editingRow ? 'Edit' : 'Add' }} Booking Source</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()" (input)="markDialogDirty()" (change)="markDialogDirty()">
              <section class="amenity-modal-body guest-form-grid">
                <label class="amenity-field"><span>Booking Source Code <b>*</b></span><input class="amenity-input" required name="bookingSourceCode" [(ngModel)]="draft.bookingSourceCode" /><small *ngIf="fieldError('bookingSourceCode')">{{ fieldError('bookingSourceCode') }}</small></label>
                <label class="amenity-field"><span>Booking Source Name <b>*</b></span><input class="amenity-input" required name="bookingSourceName" [(ngModel)]="draft.bookingSourceName" /><small *ngIf="fieldError('bookingSourceName')">{{ fieldError('bookingSourceName') }}</small></label>
                <label class="amenity-field"><span>Source Type <b>*</b></span><select class="amenity-select" required name="sourceType" [(ngModel)]="draft.sourceType"><option *ngFor="let type of lookups.sourceTypes" [value]="type">{{ type }}</option></select><small *ngIf="fieldError('sourceType')">{{ fieldError('sourceType') }}</small></label>
                <label class="amenity-field checkbox-field"><span>Commission Applicable <b>*</b></span><input type="checkbox" name="commissionApplicable" [(ngModel)]="draft.commissionApplicable" /></label>
                <label class="amenity-field"><span>Default Commission Type</span><select class="amenity-select" name="defaultCommissionType" [(ngModel)]="draft.defaultCommissionType"><option *ngFor="let type of lookups.commissionTypes" [value]="type">{{ type }}</option></select></label>
                <label class="amenity-field"><span>Default Commission Value</span><input class="amenity-input" type="number" min="0" step="0.01" name="defaultCommissionValue" [(ngModel)]="draft.defaultCommissionValue" /><small *ngIf="fieldError('defaultCommissionValue')">{{ fieldError('defaultCommissionValue') }}</small></label>
                <label class="amenity-field"><span>Display Order</span><input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                <label class="amenity-field"><span>Status <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option *ngFor="let item of lookups.statuses" [value]="item">{{ item }}</option></select></label>
                <label class="amenity-field span-2"><span>External Source Code</span><input class="amenity-input" name="externalSourceCode" [(ngModel)]="draft.externalSourceCode" /></label>
              </section>
              <p class="amenity-error" *ngIf="saveError">{{ saveError }}</p>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">Cancel</button>
                <button class="amenity-primary-button" type="submit">Save</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class BookingSourcePageComponent implements OnInit, OnDestroy {
  private readonly service = inject(SourceChannelService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly unsavedChanges = inject(SourceChannelUnsavedChangesService);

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
    this.service.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.load();
      },
      error: () => {
        this.error = 'Unable to load lookup values.';
        this.load();
      },
    });
  }

  ngOnDestroy() {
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
        this.error = 'Unable to load booking sources.';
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
    if (checkDirty && this.hasUnsavedChanges() && !confirm('Discard unsaved changes?')) return;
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
    if (!confirm(`Delete booking source ${row.bookingSourceCode}?`)) return;
    this.service.deleteBookingSource(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = 'Unable to delete booking source.'),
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

  private applyError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? 'Unable to save booking source.';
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
}
