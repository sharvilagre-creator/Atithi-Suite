import { CommonModule } from '@angular/common';
import { Component, DestroyRef, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { type Observable, forkJoin } from 'rxjs';
import type {
  CorporateCustomer,
  CustomerType,
  DocumentType,
  GuestCategory,
  GuestCustomerLookup,
  GuestCustomerPagedResult,
  GuestType,
  UpsertCorporateCustomerRequest,
  UpsertCustomerTypeRequest,
  UpsertDocumentTypeRequest,
  UpsertGuestCategoryRequest,
  UpsertGuestTypeRequest,
} from '../../core/models/guest-customer.model';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterField,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

export type GuestCustomerPageKind =
  | 'customer-types'
  | 'guest-types'
  | 'guest-categories'
  | 'document-types'
  | 'corporate-customers';

type GuestCustomerRow = CustomerType | GuestType | GuestCategory | DocumentType | CorporateCustomer;

@Component({
  selector: 'app-guest-customer-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar guest-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" [placeholder]="searchPlaceholder()" (keyup.enter)="applySearch()" />
        </label>

        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ t('common.search', 'Search') }}</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">{{ addButtonLabel() }}</button>
        </section>
      </header>

      @if (loading) {
        <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="''"></app-pms-screen-loader>
      } @else if (error) {
        <app-amenity-empty-state [title]="t('master.unableToLoadRecords', 'Unable to load records')" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state [title]="emptyTitle()" [message]="t('master.emptyMessage', 'Add a record or adjust the filters.')" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll guest-table-scroll">
            <table class="amenity-grid room-setup-grid guest-grid">
              <thead>
                @switch (kind) {
                  @case ('customer-types') {
                    <tr><th>{{ t('guestCustomer.customerTypeCode', 'Customer Type Code') }}</th><th>{{ t('guestCustomer.customerTypeName', 'Customer Type Name') }}</th><th>{{ t('common.description', 'Description') }}</th><th>{{ t('common.displayOrder', 'Display Order') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('guest-types') {
                    <tr><th>{{ t('guestCustomer.guestTypeCode', 'Guest Type Code') }}</th><th>{{ t('guestCustomer.guestTypeName', 'Guest Type Name') }}</th><th>{{ t('common.displayOrder', 'Display Order') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('guest-categories') {
                    <tr><th>{{ t('guestCustomer.guestCategoryCode', 'Guest Category Code') }}</th><th>{{ t('guestCustomer.guestCategoryName', 'Guest Category Name') }}</th><th>{{ t('common.displayOrder', 'Display Order') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('document-types') {
                    <tr><th>{{ t('guestCustomer.documentTypeCode', 'Document Type Code') }}</th><th>{{ t('guestCustomer.documentTypeName', 'Document Type Name') }}</th><th>{{ t('guestCustomer.country', 'Country') }}</th><th>{{ t('guestCustomer.mandatory', 'Mandatory') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                  @case ('corporate-customers') {
                    <tr><th>{{ t('guestCustomer.corporateCode', 'Corporate Code') }}</th><th>{{ t('guestCustomer.companyName', 'Company Name') }}</th><th>{{ t('guestCustomer.contactPerson', 'Contact Person') }}</th><th>{{ t('guestCustomer.contactPhone', 'Contact Phone') }}</th><th>{{ t('guestCustomer.contactEmail', 'Contact Email') }}</th><th>{{ t('guestCustomer.creditLimit', 'Credit Limit') }}</th><th>{{ t('guestCustomer.paymentTermsDays', 'Payment Terms Days') }}</th><th>{{ t('guestCustomer.contractRatePlan', 'Contract Rate Plan') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                  }
                }
              </thead>
              <tbody>
                @for (row of rows; track rowId(row)) {
                  @switch (kind) {
                    @case ('customer-types') {
                      <tr><td>{{ asCustomerType(row).customerTypeCode }}</td><td>{{ asCustomerType(row).customerTypeName }}</td><td>{{ asCustomerType(row).description || '-' }}</td><td>{{ asCustomerType(row).displayOrder }}</td><td>{{ displayValue(asCustomerType(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td></tr>
                    }
                    @case ('guest-types') {
                      <tr><td>{{ asGuestType(row).guestTypeCode }}</td><td>{{ asGuestType(row).guestTypeName }}</td><td>{{ asGuestType(row).displayOrder }}</td><td>{{ displayValue(asGuestType(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td></tr>
                    }
                    @case ('guest-categories') {
                      <tr><td>{{ asGuestCategory(row).guestCategoryCode }}</td><td>{{ asGuestCategory(row).guestCategoryName }}</td><td>{{ asGuestCategory(row).displayOrder }}</td><td>{{ displayValue(asGuestCategory(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td></tr>
                    }
                    @case ('document-types') {
                      <tr><td>{{ asDocumentType(row).documentTypeCode }}</td><td>{{ asDocumentType(row).documentTypeName }}</td><td>{{ asDocumentType(row).country || '-' }}</td><td>{{ yesNo(asDocumentType(row).isMandatory) }}</td><td>{{ displayValue(asDocumentType(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td></tr>
                    }
                    @case ('corporate-customers') {
                      <tr><td>{{ asCorporate(row).corporateCode }}</td><td>{{ asCorporate(row).companyName }}</td><td>{{ asCorporate(row).contactPersonName || '-' }}</td><td>{{ asCorporate(row).contactPhone || '-' }}</td><td>{{ asCorporate(row).contactEmail || '-' }}</td><td>{{ money(asCorporate(row).creditLimit) }}</td><td>{{ asCorporate(row).paymentTermsDays ?? '-' }}</td><td>{{ asCorporate(row).contractRatePlanName || '-' }}</td><td>{{ displayValue(asCorporate(row).status) }}</td><td class="amenity-actions"><button class="amenity-row-action edit-icon-action" type="button" (click)="edit(row)">{{ t('common.edit', 'Edit') }}</button><button class="amenity-row-action warn delete-icon-action" type="button" (click)="remove(row)">{{ t('common.delete', 'Delete') }}</button></td></tr>
                    }
                  }
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section class="amenity-modal guest-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ dialogTitle() }}</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()">
              <section class="amenity-modal-body guest-form-grid">
                @switch (kind) {
                  @case ('customer-types') {
                    <label class="amenity-field"><span>{{ t('guestCustomer.customerTypeCode', 'Customer Type Code') }} <b>*</b></span><input class="amenity-input" required name="customerTypeCode" [(ngModel)]="draft.customerTypeCode" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.customerTypeName', 'Customer Type Name') }} <b>*</b></span><input class="amenity-input" required name="customerTypeName" [(ngModel)]="draft.customerTypeName" /></label>
                    <ng-container *ngTemplateOutlet="descriptionField"></ng-container>
                    <ng-container *ngTemplateOutlet="displayOrderField"></ng-container>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                  }
                  @case ('guest-types') {
                    <label class="amenity-field"><span>{{ t('guestCustomer.guestTypeCode', 'Guest Type Code') }} <b>*</b></span><input class="amenity-input" required name="guestTypeCode" [(ngModel)]="draft.guestTypeCode" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.guestTypeName', 'Guest Type Name') }} <b>*</b></span><input class="amenity-input" required name="guestTypeName" [(ngModel)]="draft.guestTypeName" /></label>
                    <ng-container *ngTemplateOutlet="descriptionField"></ng-container>
                    <ng-container *ngTemplateOutlet="displayOrderField"></ng-container>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                  }
                  @case ('guest-categories') {
                    <label class="amenity-field"><span>{{ t('guestCustomer.guestCategoryCode', 'Guest Category Code') }} <b>*</b></span><input class="amenity-input" required name="guestCategoryCode" [(ngModel)]="draft.guestCategoryCode" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.guestCategoryName', 'Guest Category Name') }} <b>*</b></span><input class="amenity-input" required name="guestCategoryName" [(ngModel)]="draft.guestCategoryName" /></label>
                    <ng-container *ngTemplateOutlet="descriptionField"></ng-container>
                    <ng-container *ngTemplateOutlet="displayOrderField"></ng-container>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                  }
                  @case ('document-types') {
                    <label class="amenity-field"><span>{{ t('guestCustomer.documentTypeCode', 'Document Type Code') }} <b>*</b></span><input class="amenity-input" required name="documentTypeCode" [(ngModel)]="draft.documentTypeCode" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.documentTypeName', 'Document Type Name') }} <b>*</b></span><input class="amenity-input" required name="documentTypeName" [(ngModel)]="draft.documentTypeName" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.country', 'Country') }}</span><input class="amenity-input" name="country" [(ngModel)]="draft.country" /></label>
                    <label class="amenity-field checkbox-field"><span>{{ t('guestCustomer.isMandatory', 'Is Mandatory') }}</span><input type="checkbox" name="isMandatory" [(ngModel)]="draft.isMandatory" /></label>
                    <ng-container *ngTemplateOutlet="displayOrderField"></ng-container>
                    <ng-container *ngTemplateOutlet="statusField"></ng-container>
                  }
                  @case ('corporate-customers') {
                    <label class="amenity-field"><span>{{ t('master.hotel', 'Hotel') }} <b>*</b></span><select class="amenity-select" required name="hotelId" [(ngModel)]="draft.hotelId" (ngModelChange)="draft.contractRatePlanId = ''"><option value="">{{ t('master.selectHotel', 'Select Hotel') }}</option><option *ngFor="let hotel of hotels" [value]="hotel.id">{{ hotel.name }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.corporateCode', 'Corporate Code') }} <b>*</b></span><input class="amenity-input" required name="corporateCode" [(ngModel)]="draft.corporateCode" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.companyName', 'Company Name') }} <b>*</b></span><input class="amenity-input" required name="companyName" [(ngModel)]="draft.companyName" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.contactPersonName', 'Contact Person Name') }} <b>*</b></span><input class="amenity-input" required name="contactPersonName" [(ngModel)]="draft.contactPersonName" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.contactEmail', 'Contact Email') }} <b>*</b></span><input class="amenity-input" required type="email" name="contactEmail" [(ngModel)]="draft.contactEmail" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.contactPhone', 'Contact Phone') }} <b>*</b></span><input class="amenity-input" required name="contactPhone" [(ngModel)]="draft.contactPhone" /></label>
                    <label class="amenity-field span-2"><span>{{ t('guestCustomer.billingAddress', 'Billing Address') }}</span><textarea class="amenity-input" name="billingAddress" [(ngModel)]="draft.billingAddress"></textarea></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.taxRegistrationNumber', 'Tax Registration Number') }}</span><input class="amenity-input" name="taxRegistrationNumber" [(ngModel)]="draft.taxRegistrationNumber" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.creditLimit', 'Credit Limit') }}</span><input class="amenity-input" type="number" min="0" step="0.01" name="creditLimit" [(ngModel)]="draft.creditLimit" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.paymentTermsDays', 'Payment Terms Days') }}</span><input class="amenity-input" type="number" min="0" name="paymentTermsDays" [(ngModel)]="draft.paymentTermsDays" /></label>
                    <label class="amenity-field"><span>{{ t('guestCustomer.contractRatePlan', 'Contract Rate Plan') }}</span><select class="amenity-select" name="contractRatePlanId" [(ngModel)]="draft.contractRatePlanId"><option value="">{{ t('master.selectRatePlan', 'Select Rate Plan') }}</option><option *ngFor="let ratePlan of filteredRatePlans(draft.hotelId)" [value]="ratePlan.id">{{ ratePlan.name }}</option></select></label>
                    <label class="amenity-field"><span>{{ t('common.status', 'Status') }} <b>*</b></span><select class="amenity-select" required name="corporateStatus" [(ngModel)]="draft.status"><option value="Active">{{ displayValue('Active') }}</option><option value="Inactive">{{ displayValue('Inactive') }}</option><option value="Blocked">{{ displayValue('Blocked') }}</option></select></label>
                    <label class="amenity-field span-2"><span>{{ t('master.remarks', 'Remarks') }}</span><textarea class="amenity-input" name="remarks" [(ngModel)]="draft.remarks"></textarea></label>
                  }
                }
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog(!!formRef.dirty)">{{ t('common.cancel', 'Cancel') }}</button>
                <button class="amenity-primary-button" type="submit">{{ t('common.save', 'Save') }}</button>
              </footer>
            </form>
          </section>
        </section>
      }

      <ng-template #descriptionField>
        <label class="amenity-field span-2"><span>{{ t('common.description', 'Description') }}</span><textarea class="amenity-input" name="description" [(ngModel)]="draft.description"></textarea></label>
      </ng-template>
      <ng-template #displayOrderField>
        <label class="amenity-field"><span>{{ t('common.displayOrder', 'Display Order') }}</span><input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="draft.displayOrder" /></label>
      </ng-template>
      <ng-template #statusField>
        <label class="amenity-field"><span>{{ t('common.status', 'Status') }} <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option value="Active">{{ displayValue('Active') }}</option><option value="Inactive">{{ displayValue('Inactive') }}</option></select></label>
      </ng-template>
    </section>
  `,
  styles: [
    `
      .guest-toolbar {
        grid-template-columns: minmax(280px, 1fr) auto;
        align-items: end;
        gap: 10px;
      }
      .guest-toolbar .amenity-toolbar-field {
        max-width: 520px;
      }
      .guest-table-scroll {
        overflow: auto;
      }
      .guest-grid {
        min-width: 900px;
      }
      .guest-modal {
        width: min(920px, calc(100vw - 28px));
      }
      .guest-form-grid {
        display: grid;
        grid-template-columns: repeat(3, minmax(0, 1fr));
        gap: 12px;
      }
      .guest-form-grid .span-2 {
        grid-column: span 2;
      }
      .checkbox-field input[type='checkbox'] {
        width: 18px;
        height: 18px;
      }
      @media (max-width: 900px) {
        .guest-toolbar {
          grid-template-columns: 1fr;
        }
        .guest-form-grid {
          grid-template-columns: 1fr;
        }
        .guest-form-grid .span-2 {
          grid-column: auto;
        }
      }
    `,
  ],
})
export class GuestCustomerPageComponent implements OnInit, OnDestroy {
  private readonly api = inject(GuestCustomerService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  kind: GuestCustomerPageKind = 'customer-types';
  rows: GuestCustomerRow[] = [];
  hotels: GuestCustomerLookup[] = [];
  ratePlans: GuestCustomerLookup[] = [];
  search = '';
  status = '';
  hotelId = '';
  companyName = '';
  corporateCode = '';
  contractRatePlanId = '';
  page = 1;
  size = 20;
  totalCount = 0;
  loading = false;
  error: string | null = null;
  dialogOpen = false;
  editingRow: GuestCustomerRow | null = null;
  draft: any = {};

  ngOnInit() {
    this.route.data.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(data => {
      this.kind = (data['kind'] as GuestCustomerPageKind | undefined) ?? 'customer-types';
      this.resetFilters();
      this.registerShellFilters();
      this.loadLookups();
      this.load();
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    this.loading = true;
    this.error = null;
    this.listRequest().subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.loading = false;
      },
      error: () => {
        this.error = this.t('guestCustomer.loadError', 'Could not load guest and customer records.');
        this.loading = false;
      },
    });
  }

  loadLookups() {
    if (this.kind !== 'corporate-customers') return;
    forkJoin({
      hotels: this.api.listHotels(),
      ratePlans: this.api.listRatePlans(),
    }).subscribe(result => {
      this.hotels = result.hotels;
      this.ratePlans = result.ratePlans;
      this.registerShellFilters();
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
    this.dialogOpen = true;
  }

  edit(row: GuestCustomerRow) {
    this.editingRow = row;
    this.draft = { ...row };
    this.dialogOpen = true;
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm(this.t('common.discardUnsavedChanges', 'Discard unsaved changes?'))) return;
    this.dialogOpen = false;
    this.editingRow = null;
    this.draft = {};
  }

  save() {
    const request = this.normalizedDraft();
    this.saveRequest(request).subscribe({
      next: () => {
        this.closeDialog(false);
        this.load();
      },
      error: (error: { error?: { message?: string } }) => window.alert(error.error?.message ?? this.t('common.saveFailedVerifyFields', 'Save failed. Please verify required fields.')),
    });
  }

  remove(row: GuestCustomerRow) {
    if (!window.confirm(this.t('common.deleteConfirm', 'Delete {name}?', { name: this.rowName(row) }))) return;
    this.deleteRequest(row).subscribe({
      next: () => this.load(),
      error: (error: { error?: { message?: string } }) => window.alert(error.error?.message ?? this.t('common.deleteFailed', 'Delete failed.')),
    });
  }

  filteredRatePlans(hotelId?: string) {
    return hotelId ? this.ratePlans.filter(ratePlan => ratePlan.parentId === hotelId) : this.ratePlans;
  }

  searchPlaceholder() {
    return this.kind === 'corporate-customers'
      ? this.t('guestCustomer.searchCorporateCustomers', 'Search corporate customers')
      : this.t('master.searchEntity', 'Search {name}', { name: this.addLabel() });
  }

  addLabel() {
    switch (this.kind) {
      case 'customer-types':
        return this.t('guestCustomer.customerType', 'Customer Type');
      case 'guest-types':
        return this.t('guestCustomer.guestType', 'Guest Type');
      case 'guest-categories':
        return this.t('guestCustomer.guestCategory', 'Guest Category');
      case 'document-types':
        return this.t('guestCustomer.documentType', 'Document Type');
      case 'corporate-customers':
        return this.t('guestCustomer.corporateCustomer', 'Corporate Customer');
    }
  }

  addButtonLabel() {
    return this.t('common.addEntity', 'Add {name}', { name: this.addLabel() });
  }

  dialogTitle() {
    return this.editingRow
      ? this.t('common.editEntity', 'Edit {name}', { name: this.addLabel() })
      : this.t('common.addEntity', 'Add {name}', { name: this.addLabel() });
  }

  emptyTitle() {
    return this.t('master.emptyTitle', 'No {name} records found', { name: this.addLabel() });
  }

  rowId(row: GuestCustomerRow) {
    return String((row as { id: string | number }).id);
  }

  rowName(row: GuestCustomerRow) {
    switch (this.kind) {
      case 'customer-types':
        return this.asCustomerType(row).customerTypeName;
      case 'guest-types':
        return this.asGuestType(row).guestTypeName;
      case 'guest-categories':
        return this.asGuestCategory(row).guestCategoryName;
      case 'document-types':
        return this.asDocumentType(row).documentTypeName;
      case 'corporate-customers':
        return this.asCorporate(row).companyName;
    }
  }

  yesNo(value: boolean) {
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  displayValue(value: string | null | undefined) {
    if (!value) return '-';
    const key = `master.value.${this.valueKey(value)}`;
    return this.t(key, value);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  money(value?: number | null) {
    if (value === null || value === undefined) return '-';
    return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 }).format(value);
  }

  asCustomerType(row: GuestCustomerRow) {
    return row as CustomerType;
  }

  asGuestType(row: GuestCustomerRow) {
    return row as GuestType;
  }

  asGuestCategory(row: GuestCustomerRow) {
    return row as GuestCategory;
  }

  asDocumentType(row: GuestCustomerRow) {
    return row as DocumentType;
  }

  asCorporate(row: GuestCustomerRow) {
    return row as CorporateCustomer;
  }

  private listRequest(): Observable<GuestCustomerPagedResult<any>> {
    const query = {
      page: this.page,
      size: this.size,
      search: this.search,
      status: this.status,
      hotelId: this.hotelId,
      companyName: this.companyName,
      corporateCode: this.corporateCode,
      contractRatePlanId: this.contractRatePlanId,
    };

    switch (this.kind) {
      case 'customer-types':
        return this.api.listCustomerTypes(query);
      case 'guest-types':
        return this.api.listGuestTypes(query);
      case 'guest-categories':
        return this.api.listGuestCategories(query);
      case 'document-types':
        return this.api.listDocumentTypes(query);
      case 'corporate-customers':
        return this.api.listCorporateCustomers(query);
    }
  }

  private saveRequest(request: any): Observable<unknown> {
    const id = this.editingRow ? this.rowId(this.editingRow) : null;
    switch (this.kind) {
      case 'customer-types':
        return id ? this.api.updateCustomerType(Number(id), request as UpsertCustomerTypeRequest) : this.api.createCustomerType(request as UpsertCustomerTypeRequest);
      case 'guest-types':
        return id ? this.api.updateGuestType(Number(id), request as UpsertGuestTypeRequest) : this.api.createGuestType(request as UpsertGuestTypeRequest);
      case 'guest-categories':
        return id ? this.api.updateGuestCategory(Number(id), request as UpsertGuestCategoryRequest) : this.api.createGuestCategory(request as UpsertGuestCategoryRequest);
      case 'document-types':
        return id ? this.api.updateDocumentType(Number(id), request as UpsertDocumentTypeRequest) : this.api.createDocumentType(request as UpsertDocumentTypeRequest);
      case 'corporate-customers':
        return id ? this.api.updateCorporateCustomer(id, request as UpsertCorporateCustomerRequest) : this.api.createCorporateCustomer(request as UpsertCorporateCustomerRequest);
    }
  }

  private deleteRequest(row: GuestCustomerRow): Observable<void> {
    const id = this.rowId(row);
    switch (this.kind) {
      case 'customer-types':
        return this.api.deleteCustomerType(Number(id));
      case 'guest-types':
        return this.api.deleteGuestType(Number(id));
      case 'guest-categories':
        return this.api.deleteGuestCategory(Number(id));
      case 'document-types':
        return this.api.deleteDocumentType(Number(id));
      case 'corporate-customers':
        return this.api.deleteCorporateCustomer(id);
    }
  }

  private registerShellFilters(): void {
    const config = this.guestCustomerShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private guestCustomerShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: `guest-customer-${this.kind}`,
      title: this.t('guestCustomer.filtersTitle', 'Guest and customer filters'),
      fields: this.guestCustomerFilterFields(),
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private guestCustomerFilterFields(): ShellTopFilterField[] {
    const fields: ShellTopFilterField[] = [];

    if (this.kind === 'corporate-customers') {
      fields.push(
        {
          id: 'companyName',
          label: this.t('guestCustomer.companyName', 'Company Name'),
          type: 'text',
          width: 'lg',
        },
        {
          id: 'corporateCode',
          label: this.t('guestCustomer.corporateCode', 'Corporate Code'),
          type: 'text',
        },
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
        },
        {
          id: 'contractRatePlanId',
          label: this.t('guestCustomer.contractRatePlan', 'Contract Rate Plan'),
          type: 'select',
          options: this.ratePlanOptions(),
          width: 'lg',
        }
      );
    }

    fields.push({
      id: 'status',
      label: this.t('common.status', 'Status'),
      type: 'select',
      options: this.statusOptions(),
    });

    return fields;
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      companyName: this.companyName,
      corporateCode: this.corporateCode,
      hotelId: this.hotelId,
      contractRatePlanId: this.contractRatePlanId,
      status: this.status,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.companyName = this.kind === 'corporate-customers' ? values['companyName'] || '' : '';
    this.corporateCode = this.kind === 'corporate-customers' ? values['corporateCode'] || '' : '';

    const nextHotelId = this.kind === 'corporate-customers' ? values['hotelId'] || '' : '';
    const hotelChanged = nextHotelId !== this.hotelId;
    this.hotelId = nextHotelId;
    this.contractRatePlanId = this.kind === 'corporate-customers' && !hotelChanged ? values['contractRatePlanId'] || '' : '';
    this.status = values['status'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allHotels', 'All Hotels'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
    ];
  }

  private ratePlanOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allRatePlans', 'All Rate Plans'), value: '' },
      ...this.filteredRatePlans(this.hotelId).map(ratePlan => ({ label: ratePlan.name, value: ratePlan.id })),
    ];
  }

  private statusOptions(): ShellTopFilterOption[] {
    const options: ShellTopFilterOption[] = [
      { label: this.t('master.allStatus', 'All Status'), value: '' },
      { label: this.displayValue('Active'), value: 'Active' },
      { label: this.displayValue('Inactive'), value: 'Inactive' },
    ];

    if (this.kind === 'corporate-customers') {
      options.push({ label: this.displayValue('Blocked'), value: 'Blocked' });
    }

    return options;
  }

  private emptyDraft() {
    const hotelId = this.hotelId || this.hotels[0]?.id || '';
    switch (this.kind) {
      case 'customer-types':
        return { customerTypeCode: '', customerTypeName: '', description: '', displayOrder: 0, status: 'Active' };
      case 'guest-types':
        return { guestTypeCode: '', guestTypeName: '', description: '', displayOrder: 0, status: 'Active' };
      case 'guest-categories':
        return { guestCategoryCode: '', guestCategoryName: '', description: '', displayOrder: 0, status: 'Active' };
      case 'document-types':
        return { documentTypeCode: '', documentTypeName: '', country: '', isMandatory: false, displayOrder: 0, status: 'Active' };
      case 'corporate-customers':
        return {
          hotelId,
          corporateCode: '',
          companyName: '',
          contactPersonName: '',
          contactEmail: '',
          contactPhone: '',
          billingAddress: '',
          taxRegistrationNumber: '',
          creditLimit: null,
          paymentTermsDays: null,
          contractRatePlanId: '',
          status: 'Active',
          remarks: '',
        };
    }
  }

  private normalizedDraft() {
    const emptyToNull = (value: unknown) => value === '' || value === undefined ? null : value;
    const numberOrNull = (value: unknown) => value === '' || value === null || value === undefined ? null : Number(value);
    const draft = { ...this.draft };

    for (const key of ['customerTypeCode', 'guestTypeCode', 'guestCategoryCode', 'documentTypeCode', 'corporateCode']) {
      if (key in draft) draft[key] = String(draft[key] ?? '').trim().toUpperCase();
    }
    for (const key of ['customerTypeName', 'guestTypeName', 'guestCategoryName', 'documentTypeName', 'companyName', 'contactPersonName', 'contactEmail', 'contactPhone']) {
      if (key in draft) draft[key] = String(draft[key] ?? '').trim();
    }
    for (const key of ['description', 'country', 'billingAddress', 'taxRegistrationNumber', 'contractRatePlanId', 'remarks']) {
      if (key in draft) draft[key] = emptyToNull(draft[key]);
    }
    if ('displayOrder' in draft) draft.displayOrder = Number(draft.displayOrder ?? 0);
    if ('creditLimit' in draft) draft.creditLimit = numberOrNull(draft.creditLimit);
    if ('paymentTermsDays' in draft) draft.paymentTermsDays = numberOrNull(draft.paymentTermsDays);

    return draft;
  }

  private resetFilters() {
    this.search = '';
    this.status = '';
    this.hotelId = '';
    this.companyName = '';
    this.corporateCode = '';
    this.contractRatePlanId = '';
    this.page = 1;
    this.totalCount = 0;
    this.rows = [];
    this.hotels = [];
    this.ratePlans = [];
  }

  private valueKey(value: string) {
    return String(value)
      .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
      .replace(/[\s_/]+/g, '-')
      .toLowerCase();
  }
}
