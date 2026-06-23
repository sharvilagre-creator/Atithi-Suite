import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { GuestFolioService } from '../../core/services/guest-folio.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScrollColumnsComponent } from '../../shared/components/pms-scroll-columns/pms-scroll-columns.component';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import type { ChargeCategory, ChargeType, UpsertChargeTypeRequest } from '../../core/models/guest-folio.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';

@Component({
  selector: 'app-charge-type-master-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScrollColumnsComponent],
  template: `
    <section class="amenity-panel charge-type-panel billing-page-shell">
      <header class="billing-page-header">
        <section>
          <span>{{ t('billingPayments.moduleTitle', 'Billing & Payments') }}</span>
          <h1>{{ t('billingPayments.chargeTypesTitle', 'Charge Types') }}</h1>
        </section>
        <strong>{{ totalCount }} {{ t('common.records', 'records') }}</strong>
      </header>

      <section class="billing-page-toolbar-card">
        <header class="amenity-panel-toolbar charge-toolbar">
          <label class="amenity-toolbar-field">
            <input class="amenity-input" name="chargeSearch" [(ngModel)]="search" [placeholder]="t('master.searchCodeOrName', 'Search code or name')" (keyup.enter)="applySearch()" />
          </label>
          <section class="toolbar-actions">
            <button class="amenity-primary-button" type="button" (click)="applySearch()">{{ t('common.search', 'Search') }}</button>
            <button class="amenity-primary-button" type="button" [disabled]="!hotelId" (click)="openDialog()">{{ t('billingPayments.addChargeType', 'Add Charge Type') }}</button>
          </section>
        </header>
      </section>

      @if (errorMessage) {
        <app-amenity-empty-state [title]="t('billingPayments.chargeTypeMaster.unableToLoad', 'Unable to load charge types')" [message]="errorMessage" />
      } @else if (!items.length) {
        <app-amenity-empty-state [title]="t('billingPayments.chargeTypeMaster.noRows', 'No charge types found')" [message]="emptyMessage" />
      } @else {
        <section class="amenity-table-wrap billing-table-shell">
          <app-pms-scroll-columns title="Charge Types" />
          <section class="charge-table-scroll billing-table-scroll">
            <table class="amenity-grid charge-type-grid">
              <thead><tr><th>{{ t('billingPayments.chargeTypeCode', 'Charge Type Code') }}</th><th>{{ t('billingPayments.chargeTypeName', 'Charge Type Name') }}</th><th>{{ t('billingPayments.category', 'Category') }}</th><th>{{ t('billingPayments.defaultRate', 'Default Rate') }}</th><th>{{ t('billingPayments.taxable', 'Taxable') }}</th><th>{{ t('billingPayments.manualRate', 'Manual Rate') }}</th><th>{{ t('billingPayments.quantity', 'Quantity') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr></thead>
              <tbody>
                <tr *ngFor="let type of items">
                  <td><strong>{{ type.chargeTypeCode }}</strong></td>
                  <td>{{ type.chargeTypeName }}</td>
                  <td>{{ categoryLabel(type.chargeCategory) }}</td>
                  <td>{{ type.defaultRate || 0 | number: '1.2-2' }}</td>
                  <td>{{ yesNo(type.isTaxable) }}</td>
                  <td>{{ yesNo(type.allowManualRate) }}</td>
                  <td>{{ yesNo(type.requiresQuantity) }}</td>
                  <td>{{ statusLabel(type.status) }}</td>
                  <td class="amenity-actions">
                    <button class="amenity-row-action edit-icon-action" type="button" (click)="edit(type)">{{ t('common.edit', 'Edit') }}</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[8, 20, 50, 100]" [showScrollActions]="false" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog()">
          <section class="amenity-modal charge-type-modal" role="dialog" aria-modal="true" [attr.aria-label]="editingChargeTypeId ? t('billingPayments.editChargeType', 'Edit Charge Type') : t('billingPayments.addChargeType', 'Add Charge Type')" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ editingChargeTypeId ? t('billingPayments.editChargeType', 'Edit Charge Type') : t('billingPayments.addChargeType', 'Add Charge Type') }}</h3>
            <form class="amenity-dialog-form" (ngSubmit)="save()">
              <section class="amenity-modal-body charge-type-modal-body">
                <label class="amenity-field">
                  <span>{{ t('billingPayments.code', 'Code') }} <b>*</b></span>
                  <input class="amenity-input" name="chargeTypeCode" [(ngModel)]="draft.chargeTypeCode" required />
                </label>
                <label class="amenity-field">
                  <span>{{ t('billingPayments.name', 'Name') }} <b>*</b></span>
                  <input class="amenity-input" name="chargeTypeName" [(ngModel)]="draft.chargeTypeName" required />
                </label>
                <label class="amenity-field">
                  <span>{{ t('billingPayments.category', 'Category') }} <b>*</b></span>
                  <select class="amenity-select" name="chargeCategory" [(ngModel)]="draft.chargeCategory">
                    <option *ngFor="let category of categories" [value]="category">{{ categoryLabel(category) }}</option>
                  </select>
                </label>
                <label class="amenity-field">
                  <span>{{ t('billingPayments.defaultRate', 'Default Rate') }}</span>
                  <input class="amenity-input" name="defaultRate" type="number" min="0" step="0.01" [(ngModel)]="draft.defaultRate" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('common.displayOrder', 'Display Order') }}</span>
                  <input class="amenity-input" name="displayOrder" type="number" [(ngModel)]="draft.displayOrder" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('common.status', 'Status') }}</span>
                  <select class="amenity-select" name="status" [(ngModel)]="draft.status">
                    <option value="Active">{{ statusLabel('Active') }}</option>
                    <option value="Inactive">{{ statusLabel('Inactive') }}</option>
                  </select>
                </label>
                <label class="amenity-field span-3">
                  <span>{{ t('common.description', 'Description') }}</span>
                  <textarea class="amenity-input" name="description" [(ngModel)]="draft.description"></textarea>
                </label>
                <section class="charge-check-grid">
                  <label><input type="checkbox" name="isTaxable" [(ngModel)]="draft.isTaxable" /> {{ t('billingPayments.taxable', 'Taxable') }}</label>
                  <label><input type="checkbox" name="allowManualRate" [(ngModel)]="draft.allowManualRate" /> {{ t('billingPayments.manualRate', 'Manual rate') }}</label>
                  <label><input type="checkbox" name="requiresQuantity" [(ngModel)]="draft.requiresQuantity" /> {{ t('billingPayments.quantity', 'Quantity') }}</label>
                  <label><input type="checkbox" name="isRefundable" [(ngModel)]="draft.isRefundable" /> {{ t('billingPayments.refundable', 'Refundable') }}</label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog()">{{ t('common.cancel', 'Cancel') }}</button>
                <button class="amenity-primary-button" type="submit">{{ t('common.save', 'Save') }}</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`
    .charge-type-panel {
      --amenity-navy: #062c55;
      --amenity-navy-light: #0b3c70;
      --amenity-gold: #d9a441;
      --amenity-gold-dark: #b98422;
      --amenity-table-green: #062c55;
      --amenity-table-green-dark: #041f3f;
      --amenity-row-gray: #eeeeee;
      --amenity-row-gray-alt: #e0e0e0;
      --amenity-line: #a7a7a7;
      --amenity-soft-line: #d7d7d7;
      --atithi-grid-header-background-color: #062c55;
      --atithi-grid-row-background-color: #eeeeee;
      --atithi-grid-row-alt-background-color: #e0e0e0;
      gap: 14px;
      padding: 0 10px 14px;
      border: 1px solid #d7d7d7;
      background: #e0e0e0;
      color: #000;
      font-family: Raleway, Arial, sans-serif;
      align-content: start;
    }
    .charge-toolbar { grid-template-columns: minmax(280px, 1fr) auto; }
    .charge-toolbar .amenity-toolbar-field { max-width: 520px; }
    .charge-toolbar select, .charge-type-modal select { width: 100%; height: 38px; padding: 0 34px 0 10px; border: 1px solid #a9a9a9; border-radius: 0; background: #fff; color: #111827; font-family: Raleway, Arial, sans-serif; font-size: 13px; outline: 0; }
    .charge-type-panel .amenity-primary-button { border-bottom: 3px solid #b98422; background: #062c55; color: #fff; }
    .charge-type-panel .amenity-table-wrap { align-self: start; }
    .charge-type-modal { width: min(920px, calc(100vw - 48px)); }
    .charge-type-modal-body { display: grid; grid-template-columns: repeat(3, minmax(220px, 1fr)); gap: 14px 18px; }
    .charge-check-grid { grid-column: 1 / -1; display: grid; grid-template-columns: repeat(4, minmax(160px, 1fr)); gap: 10px 18px; }
    .charge-check-grid label { display: flex; align-items: center; gap: 8px; color: #111827; font-size: 13px; }
    .charge-table-scroll { overflow-x: auto; overflow-y: auto; background: var(--atithi-list-table-row-background-color); }
    .charge-type-grid { min-width: 1180px; }
    .charge-type-grid strong { display: block; font-weight: 700; }
    .charge-type-grid .amenity-actions { display: flex; gap: 8px; white-space: nowrap; }
    .amenity-field b { color: #b00020; }
    .span-3 { grid-column: 1 / -1; }
    @media (max-width: 900px) { .charge-type-modal-body, .charge-check-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 720px) { .charge-toolbar, .charge-type-modal-body, .charge-check-grid { grid-template-columns: 1fr; } }
  `],
})
export class ChargeTypeMasterPageComponent implements OnInit, OnDestroy {
  private readonly folioService = inject(GuestFolioService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  readonly categories: ChargeCategory[] = ['Room', 'FoodAndBeverage', 'Laundry', 'MiniBar', 'Transport', 'Spa', 'Parking', 'Damage', 'Service', 'Adjustment', 'Other'];
  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  search = '';
  items: ChargeType[] = [];
  page = 1;
  pageSize = 8;
  totalCount = 0;
  errorMessage = '';
  emptyMessage = this.t('billingPayments.loadingHotels', 'Loading hotels...');
  dialogOpen = false;
  editingChargeTypeId: number | null = null;
  draft: UpsertChargeTypeRequest = this.createDraft();

  ngOnInit() {
    this.registerShellFilters();
    this.rateInventory.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.registerShellFilters();
        this.emptyMessage = this.hotelId
          ? this.t('billingPayments.chargeTypeMaster.noRowsMessage', 'No charge types found.')
          : this.t('billingPayments.noHotelsFound', 'No hotels found.');
        this.load();
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.common.hotelsLoadFailed', 'Unable to load hotels.');
        this.emptyMessage = this.t('billingPayments.hotelLookupFailed', 'Hotel lookup failed.');
      },
    });
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    if (!this.hotelId.trim()) {
      this.items = [];
      this.totalCount = 0;
      return;
    }
    this.errorMessage = '';
    this.folioService.chargeTypes(this.hotelId.trim(), { search: this.search, page: this.page, pageSize: this.pageSize }).subscribe({
      next: response => {
        const responseItems = response.items ?? [];
        const hasServerPaging = Number.isFinite(response.totalCount);
        this.totalCount = hasServerPaging ? response.totalCount! : responseItems.length;
        this.items = hasServerPaging ? responseItems : this.paginateClientSide(responseItems);
        this.emptyMessage = this.t('billingPayments.chargeTypeMaster.noRowsMessage', 'No charge types found.');
      },
      error: () => {
        this.items = [];
        this.totalCount = 0;
        this.errorMessage = this.t('billingPayments.chargeTypeMaster.loadError', 'Unable to load charge types.');
        this.emptyMessage = this.t('billingPayments.chargeTypeMaster.loadingFailed', 'Charge type loading failed.');
      },
    });
  }

  private paginateClientSide(items: ChargeType[]) {
    const startIndex = (this.page - 1) * this.pageSize;
    return items.slice(startIndex, startIndex + this.pageSize);
  }

  applySearch() {
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  save() {
    if (!this.hotelId.trim()) return;
    const request: UpsertChargeTypeRequest = {
      ...this.draft,
      chargeTypeCode: this.draft.chargeTypeCode.trim().toUpperCase(),
      chargeTypeName: this.draft.chargeTypeName.trim(),
      description: this.draft.description?.trim() || null,
    };
    const afterSave = () => {
      this.closeDialog();
      this.load();
    };
    if (this.editingChargeTypeId) {
      this.folioService.updateChargeType(this.editingChargeTypeId, request).subscribe(afterSave);
      return;
    }
    this.folioService.createChargeType(this.hotelId.trim(), request).subscribe(afterSave);
  }

  openDialog() {
    this.editingChargeTypeId = null;
    this.draft = this.createDraft();
    this.dialogOpen = true;
  }

  edit(type: ChargeType) {
    this.editingChargeTypeId = type.id;
    this.draft = {
      chargeTypeCode: type.chargeTypeCode,
      chargeTypeName: type.chargeTypeName,
      chargeCategory: type.chargeCategory,
      defaultTaxProfileId: type.defaultTaxProfileId ?? null,
      defaultRate: type.defaultRate ?? null,
      isTaxable: type.isTaxable,
      allowManualRate: type.allowManualRate,
      requiresQuantity: type.requiresQuantity,
      isRefundable: type.isRefundable,
      displayOrder: type.displayOrder,
      status: type.status,
      description: type.description ?? null,
    };
    this.dialogOpen = true;
  }

  closeDialog() {
    this.dialogOpen = false;
    this.editingChargeTypeId = null;
    this.draft = this.createDraft();
  }

  categoryLabel(value: ChargeCategory) {
    return this.t(`billingPayments.chargeCategory.${enumKey(value)}`, value);
  }

  statusLabel(value: string | null | undefined) {
    if (!value) {
      return '--';
    }

    return this.t(`master.value.${dashKey(value)}`, value);
  }

  yesNo(value: boolean) {
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private registerShellFilters(): void {
    const config = this.chargeTypeShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private chargeTypeShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'billing-payments-charge-types',
      title: this.t('billingPayments.filtersTitle', 'Billing and payment filters'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
    ];
  }

  private createDraft(): UpsertChargeTypeRequest {
    return {
      chargeTypeCode: '',
      chargeTypeName: '',
      chargeCategory: 'Other' as ChargeCategory,
      defaultTaxProfileId: null,
      defaultRate: null as number | null,
      isTaxable: true,
      allowManualRate: true,
      requiresQuantity: true,
      isRefundable: false,
      displayOrder: 0,
      status: 'Active' as const,
      description: null,
    };
  }
}

function enumKey(value: string) {
  return value ? value.charAt(0).toLowerCase() + value.slice(1) : value;
}

function dashKey(value: string) {
  return value.replace(/([a-z0-9])([A-Z])/g, '$1-$2').toLowerCase();
}
