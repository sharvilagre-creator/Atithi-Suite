import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import type { Observable } from 'rxjs';
import type { PaymentMethodMaster, UpsertPaymentMethodRequest } from '../../core/models/billing-promotions.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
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

@Component({
  selector: 'app-payment-method-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar billing-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" [placeholder]="t('master.searchCodeOrName', 'Search code or name')" (keyup.enter)="applySearch()" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">{{ t('billingPromotions.addPaymentMethod', 'Add Payment Method') }}</button>
        </section>
      </header>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('billingPromotions.loadingPaymentMethods', 'Loading payment methods')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('billingPromotions.unableToLoadPaymentMethods', 'Unable to load payment methods')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="t('billingPromotions.noPaymentMethodsFound', 'No payment methods found')" [message]="t('billingPromotions.emptyPaymentMethods', 'Add a payment method or adjust the filters.')" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-setup-grid billing-grid">
              <thead>
                <tr>
                  <th>{{ t('billingPromotions.paymentMethodCode', 'Payment Method Code') }}</th>
                  <th>{{ t('billingPromotions.paymentMethodName', 'Payment Method Name') }}</th>
                  <th>{{ t('billingPromotions.requiresReference', 'Requires Reference') }}</th>
                  <th>{{ t('billingPromotions.online', 'Online') }}</th>
                  <th>{{ t('common.displayOrder', 'Display Order') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.paymentMethodCode }}</td>
                  <td>{{ row.paymentMethodName }}</td>
                  <td>{{ yesNo(row.requiresReferenceNumber) }}</td>
                  <td>{{ yesNo(row.isOnline) }}</td>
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
          <section class="amenity-modal billing-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ editingRow ? t('billingPromotions.editPaymentMethod', 'Edit Payment Method') : t('billingPromotions.addPaymentMethod', 'Add Payment Method') }}</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()">
              <section class="amenity-modal-body billing-form-grid">
                <label class="amenity-field"><span>{{ t('billingPromotions.paymentMethodCode', 'Payment Method Code') }} <b>*</b></span><input class="amenity-input" required maxlength="30" name="paymentMethodCode" [(ngModel)]="draft.paymentMethodCode" /><small *ngIf="fieldError('paymentMethodCode')">{{ fieldError('paymentMethodCode') }}</small></label>
                <label class="amenity-field"><span>{{ t('billingPromotions.paymentMethodName', 'Payment Method Name') }} <b>*</b></span><input class="amenity-input" required maxlength="100" name="paymentMethodName" [(ngModel)]="draft.paymentMethodName" /><small *ngIf="fieldError('paymentMethodName')">{{ fieldError('paymentMethodName') }}</small></label>
                <label class="amenity-field checkbox-field"><span>{{ t('billingPromotions.requiresReferenceNumber', 'Requires Reference Number') }} <b>*</b></span><input type="checkbox" name="requiresReferenceNumber" [(ngModel)]="draft.requiresReferenceNumber" /></label>
                <label class="amenity-field checkbox-field"><span>{{ t('billingPromotions.isOnline', 'Is Online') }} <b>*</b></span><input type="checkbox" name="isOnline" [(ngModel)]="draft.isOnline" /></label>
                <label class="amenity-field"><span>{{ t('common.displayOrder', 'Display Order') }}</span><input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
                <label class="amenity-field"><span>{{ t('common.status', 'Status') }} <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option value="Active">{{ displayValue('Active') }}</option><option value="Inactive">{{ displayValue('Inactive') }}</option></select></label>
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
      .billing-toolbar {
        grid-template-columns: minmax(280px, 1fr) auto;
        align-items: end;
        gap: 10px;
      }
      .billing-toolbar .amenity-toolbar-field {
        max-width: 520px;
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
        .billing-toolbar {
          grid-template-columns: 1fr;
        }
        .billing-form-grid {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class PaymentMethodPageComponent implements OnInit, OnDestroy {
  private readonly api = inject(BillingPromotionsService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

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
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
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
        this.error = this.t('billingPromotions.loadPaymentMethodsError', 'Unable to load payment methods.');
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
    if (dirty && !window.confirm(this.t('billingPromotions.discardPaymentMethodChanges', 'Discard unsaved payment method changes?'))) return;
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
    if (!window.confirm(this.t('billingPromotions.deletePaymentMethodConfirm', 'Delete payment method {code}?', { code: row.paymentMethodCode }))) return;
    this.api.deletePaymentMethod(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = this.t('billingPromotions.deletePaymentMethodError', 'Unable to delete payment method.')),
    });
  }

  fieldError(field: string) {
    return this.fieldErrors[field]?.[0] ?? '';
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
    this.saveError = error.error?.message ?? this.t('billingPromotions.savePaymentMethodError', 'Unable to save payment method.');
    this.fieldErrors = error.error?.errors ?? {};
  }

  private registerShellFilters(): void {
    const config = this.paymentMethodShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private paymentMethodShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'billing-promotions-payment-methods',
      title: this.t('billingPromotions.filtersTitle', 'Billing and promotion filters'),
      fields: [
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
      status: this.status,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.status = values['status'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private statusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allStatus', 'All Status'), value: '' },
      { label: this.displayValue('Active'), value: 'Active' },
      { label: this.displayValue('Inactive'), value: 'Inactive' },
    ];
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

  private valueKey(value: string) {
    return String(value)
      .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
      .replace(/[\s_/]+/g, '-')
      .toLowerCase();
  }
}
