import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import type { Observable } from 'rxjs';
import type { PaymentMethodMaster, UpsertPaymentMethodRequest } from '../../core/models/billing-promotions.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-payment-method-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar billing-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" placeholder="Search code or name" (keyup.enter)="applySearch()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select [(ngModel)]="status">
            <option value="">All Status</option>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">Add Payment Method</button>
        </section>
      </header>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading payment methods"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load payment methods" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No payment methods found" message="Add a payment method or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid billing-grid">
              <thead>
                <tr>
                  <th>Payment Method Code</th>
                  <th>Payment Method Name</th>
                  <th>Requires Reference</th>
                  <th>Online</th>
                  <th>Display Order</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.paymentMethodCode }}</td>
                  <td>{{ row.paymentMethodName }}</td>
                  <td>{{ yesNo(row.requiresReferenceNumber) }}</td>
                  <td>{{ yesNo(row.isOnline) }}</td>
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
          <section class="amenity-modal billing-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ editingRow ? 'Edit' : 'Add' }} Payment Method</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()">
              <section class="amenity-modal-body billing-form-grid">
                <label class="amenity-field"><span>Payment Method Code <b>*</b></span><input class="amenity-input" required maxlength="30" name="paymentMethodCode" [(ngModel)]="draft.paymentMethodCode" /><small *ngIf="fieldError('paymentMethodCode')">{{ fieldError('paymentMethodCode') }}</small></label>
                <label class="amenity-field"><span>Payment Method Name <b>*</b></span><input class="amenity-input" required maxlength="100" name="paymentMethodName" [(ngModel)]="draft.paymentMethodName" /><small *ngIf="fieldError('paymentMethodName')">{{ fieldError('paymentMethodName') }}</small></label>
                <label class="amenity-field checkbox-field"><span>Requires Reference Number <b>*</b></span><input type="checkbox" name="requiresReferenceNumber" [(ngModel)]="draft.requiresReferenceNumber" /></label>
                <label class="amenity-field checkbox-field"><span>Is Online <b>*</b></span><input type="checkbox" name="isOnline" [(ngModel)]="draft.isOnline" /></label>
                <label class="amenity-field"><span>Display Order</span><input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                <label class="amenity-field"><span>Status <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option>Active</option><option>Inactive</option></select></label>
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
  styles: [
    `
      .billing-toolbar {
        align-items: end;
      }
      .billing-grid {
        min-width: 860px;
      }
      .billing-modal {
        width: min(760px, calc(100vw - 28px));
      }
      .billing-form-grid {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 12px;
      }
      .checkbox-field input[type='checkbox'] {
        width: 18px;
        height: 18px;
      }
      @media (max-width: 760px) {
        .billing-form-grid {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class PaymentMethodPageComponent implements OnInit {
  private readonly api = inject(BillingPromotionsService);

  rows: PaymentMethodMaster[] = [];
  loading = false;
  error = '';
  saveError = '';
  fieldErrors: Record<string, string[]> = {};
  search = '';
  status = '';
  page = 1;
  size = 20;
  totalCount = 0;
  dialogOpen = false;
  editingRow: PaymentMethodMaster | null = null;
  draft: UpsertPaymentMethodRequest = this.emptyDraft();

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading = true;
    this.error = '';
    this.api.listPaymentMethods({ page: this.page, size: this.size, search: this.search, status: this.status }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.page = result.page;
        this.size = result.pageSize || result.size;
        this.loading = false;
      },
      error: () => {
        this.error = 'Unable to load payment methods.';
        this.loading = false;
      },
    });
  }

  applySearch() {
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  openDialog() {
    this.editingRow = null;
    this.draft = this.emptyDraft();
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  edit(row: PaymentMethodMaster) {
    this.editingRow = row;
    this.draft = { ...row };
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm('Discard unsaved payment method changes?')) return;
    this.dialogOpen = false;
    this.editingRow = null;
    this.draft = this.emptyDraft();
  }

  save() {
    this.fieldErrors = {};
    this.saveError = '';
    const request = this.normalizedDraft();
    const request$: Observable<unknown> = this.editingRow
      ? this.api.updatePaymentMethod(this.editingRow.id, request)
      : this.api.createPaymentMethod(request);

    request$.subscribe({
      next: () => {
        this.closeDialog(false);
        this.load();
      },
      error: (error: HttpErrorResponse) => this.applyError(error),
    });
  }

  remove(row: PaymentMethodMaster) {
    if (!window.confirm(`Delete payment method ${row.paymentMethodCode}?`)) return;
    this.api.deletePaymentMethod(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = 'Unable to delete payment method.'),
    });
  }

  fieldError(field: string) {
    return this.fieldErrors[field]?.[0] ?? '';
  }

  yesNo(value: boolean) {
    return value ? 'Yes' : 'No';
  }

  private applyError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? 'Unable to save payment method.';
    this.fieldErrors = error.error?.errors ?? {};
  }

  private normalizedDraft(): UpsertPaymentMethodRequest {
    return {
      paymentMethodCode: String(this.draft.paymentMethodCode ?? '').trim().toUpperCase(),
      paymentMethodName: String(this.draft.paymentMethodName ?? '').trim(),
      requiresReferenceNumber: Boolean(this.draft.requiresReferenceNumber),
      isOnline: Boolean(this.draft.isOnline),
      displayOrder: Math.max(0, Number(this.draft.displayOrder ?? 0)),
      status: this.draft.status === 'Inactive' ? 'Inactive' : 'Active',
    };
  }

  private emptyDraft(): UpsertPaymentMethodRequest {
    return {
      paymentMethodCode: '',
      paymentMethodName: '',
      requiresReferenceNumber: false,
      isOnline: false,
      displayOrder: this.rows.length ? Math.max(...this.rows.map(row => Number(row.displayOrder ?? 0))) + 1 : 0,
      status: 'Active',
    };
  }
}
