import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import type { Observable } from 'rxjs';
import type {
  BillingPromotionsLookup,
  BillingPromotionsLookups,
  PromoCodeMaster,
  UpsertPromoCodeRequest,
} from '../../core/models/billing-promotions.model';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-promo-code-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar promo-toolbar">
        <label class="amenity-toolbar-field">
          <input class="amenity-input" type="search" [(ngModel)]="search" placeholder="Search promo code or name" (keyup.enter)="applySearch()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select [(ngModel)]="hotelId">
            <option value="">All Hotels</option>
            <option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option>
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Discount Type</span>
          <select [(ngModel)]="discountType">
            <option value="">All Types</option>
            <option *ngFor="let item of lookups.discountTypes" [value]="item">{{ item }}</option>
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
          <button class="amenity-primary-button" type="button" (click)="openDialog()">Add Promo Code</button>
        </section>
      </header>

      @if (loading) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading promo codes"></span></section>
      } @else if (error) {
        <app-amenity-empty-state title="Unable to load promo codes" [message]="error" />
      } @else if (rows.length === 0) {
        <app-amenity-empty-state title="No promo codes found" message="Add a promo code or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll promo-table-scroll">
            <table class="amenity-grid room-setup-grid promo-grid">
              <thead>
                <tr>
                  <th>Promo Code</th>
                  <th>Promo Name</th>
                  <th>Discount Type</th>
                  <th>Discount Value</th>
                  <th>Valid From</th>
                  <th>Valid To</th>
                  <th>Usage Limit</th>
                  <th>Used Count</th>
                  <th>Minimum Booking Amount</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of rows">
                  <td>{{ row.promoCode }}</td>
                  <td>
                    <strong>{{ row.promoName }}</strong>
                    <span class="promo-subtext">{{ row.hotelName }}</span>
                  </td>
                  <td>{{ row.discountType }}</td>
                  <td>{{ money(row.discountValue) }}</td>
                  <td>{{ dateOnly(row.validFrom) }}</td>
                  <td>{{ dateOnly(row.validTo) }}</td>
                  <td>{{ row.usageLimit ?? '-' }}</td>
                  <td>{{ row.usedCount }}</td>
                  <td>{{ moneyOrDash(row.minimumBookingAmount) }}</td>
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
          <section class="amenity-modal promo-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
            <h3 class="amenity-modal-title">{{ editingRow ? 'Edit' : 'Add' }} Promo Code / Discount</h3>
            <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="save()">
              <section class="amenity-modal-body promo-form-grid">
                <label class="amenity-field"><span>Hotel <b>*</b></span><select class="amenity-select" required name="hotelId" [disabled]="!!editingRow" [(ngModel)]="draft.hotelId" (ngModelChange)="draftHotelChanged()"><option value="">Select Hotel</option><option *ngFor="let hotel of lookups.hotels" [value]="hotel.id">{{ hotel.name }}</option></select><small *ngIf="fieldError('hotelId')">{{ fieldError('hotelId') }}</small></label>
                <label class="amenity-field"><span>Promo Code <b>*</b></span><input class="amenity-input" required maxlength="50" name="promoCode" [(ngModel)]="draft.promoCode" /><small *ngIf="fieldError('promoCode')">{{ fieldError('promoCode') }}</small></label>
                <label class="amenity-field"><span>Promo Name <b>*</b></span><input class="amenity-input" required maxlength="150" name="promoName" [(ngModel)]="draft.promoName" /><small *ngIf="fieldError('promoName')">{{ fieldError('promoName') }}</small></label>
                <label class="amenity-field"><span>Discount Type <b>*</b></span><select class="amenity-select" required name="discountType" [(ngModel)]="draft.discountType"><option *ngFor="let item of lookups.discountTypes" [value]="item">{{ item }}</option></select><small *ngIf="fieldError('discountType')">{{ fieldError('discountType') }}</small></label>
                <label class="amenity-field"><span>Discount Value <b>*</b></span><input class="amenity-input" required type="number" min="0" step="0.01" name="discountValue" [(ngModel)]="draft.discountValue" /><small *ngIf="fieldError('discountValue')">{{ fieldError('discountValue') }}</small></label>
                <label class="amenity-field"><span>Minimum Booking Amount</span><input class="amenity-input" type="number" min="0" step="0.01" name="minimumBookingAmount" [(ngModel)]="draft.minimumBookingAmount" /><small *ngIf="fieldError('minimumBookingAmount')">{{ fieldError('minimumBookingAmount') }}</small></label>
                <label class="amenity-field"><span>Maximum Discount Amount</span><input class="amenity-input" type="number" min="0.01" step="0.01" name="maximumDiscountAmount" [(ngModel)]="draft.maximumDiscountAmount" /><small *ngIf="fieldError('maximumDiscountAmount')">{{ fieldError('maximumDiscountAmount') }}</small></label>
                <label class="amenity-field"><span>Valid From <b>*</b></span><input class="amenity-input" required type="date" name="validFrom" [(ngModel)]="draft.validFrom" /><small *ngIf="fieldError('validFrom')">{{ fieldError('validFrom') }}</small></label>
                <label class="amenity-field"><span>Valid To <b>*</b></span><input class="amenity-input" required type="date" name="validTo" [(ngModel)]="draft.validTo" /><small *ngIf="fieldError('validTo')">{{ fieldError('validTo') }}</small></label>
                <label class="amenity-field"><span>Usage Limit</span><input class="amenity-input" type="number" min="0" name="usageLimit" [(ngModel)]="draft.usageLimit" /></label>
                <label class="amenity-field"><span>Per Customer Limit</span><input class="amenity-input" type="number" min="0" name="perCustomerLimit" [(ngModel)]="draft.perCustomerLimit" /></label>
                <label class="amenity-field"><span>Status <b>*</b></span><select class="amenity-select" required name="status" [(ngModel)]="draft.status"><option *ngFor="let item of lookups.statuses" [value]="item">{{ item }}</option></select></label>
                <label class="amenity-field span-2"><span>Applicable Room Types</span><select class="amenity-select multi-select" multiple name="applicableRoomTypeIds" [(ngModel)]="draft.applicableRoomTypeIds"><option *ngFor="let item of filteredRoomTypes()" [value]="item.id">{{ item.name }}</option></select></label>
                <label class="amenity-field span-2"><span>Applicable Rate Plans</span><select class="amenity-select multi-select" multiple name="applicableRatePlanIds" [(ngModel)]="draft.applicableRatePlanIds"><option *ngFor="let item of filteredRatePlans()" [value]="item.id">{{ item.name }}</option></select></label>
                <label class="amenity-field span-2"><span>Description</span><textarea class="amenity-input" rows="3" name="description" [(ngModel)]="draft.description"></textarea></label>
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
      .promo-toolbar {
        align-items: end;
      }
      .promo-table-scroll {
        overflow: auto;
      }
      .promo-grid {
        min-width: 1220px;
      }
      .promo-subtext {
        color: #667085;
        display: block;
        font-size: 12px;
        margin-top: 2px;
      }
      .promo-modal {
        width: min(980px, calc(100vw - 28px));
      }
      .promo-form-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(0, 1fr));
        gap: 12px;
      }
      .promo-form-grid .span-2 {
        grid-column: span 2;
      }
      .multi-select {
        min-height: 92px;
      }
      @media (max-width: 980px) {
        .promo-form-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }
      }
      @media (max-width: 680px) {
        .promo-form-grid {
          grid-template-columns: 1fr;
        }
        .promo-form-grid .span-2 {
          grid-column: auto;
        }
      }
    `,
  ],
})
export class PromoCodePageComponent implements OnInit {
  private readonly api = inject(BillingPromotionsService);

  rows: PromoCodeMaster[] = [];
  lookups: BillingPromotionsLookups = {
    hotels: [],
    roomTypes: [],
    ratePlans: [],
    discountTypes: ['Percentage', 'FixedAmount', 'FreeNight', 'PackageDiscount'],
    statuses: ['Active', 'Inactive', 'Expired'],
  };
  loading = false;
  error = '';
  saveError = '';
  fieldErrors: Record<string, string[]> = {};
  search = '';
  status = '';
  hotelId = '';
  discountType = '';
  page = 1;
  size = 20;
  totalCount = 0;
  dialogOpen = false;
  editingRow: PromoCodeMaster | null = null;
  draft: UpsertPromoCodeRequest = this.emptyDraft();

  ngOnInit() {
    this.api.getLookups().subscribe({
      next: lookups => {
        this.lookups = lookups;
        this.draft = this.emptyDraft();
        this.load();
      },
      error: () => {
        this.error = 'Unable to load lookup values.';
        this.load();
      },
    });
  }

  load() {
    this.loading = true;
    this.error = '';
    this.api.listPromoCodes({
      page: this.page,
      size: this.size,
      search: this.search,
      status: this.status,
      hotelId: this.hotelId,
      discountType: this.discountType,
    }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
        this.page = result.page;
        this.size = result.pageSize || result.size;
        this.loading = false;
      },
      error: () => {
        this.error = 'Unable to load promo codes.';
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

  edit(row: PromoCodeMaster) {
    this.editingRow = row;
    this.draft = {
      hotelId: row.hotelId,
      promoCode: row.promoCode,
      promoName: row.promoName,
      discountType: row.discountType,
      discountValue: row.discountValue,
      minimumBookingAmount: row.minimumBookingAmount,
      maximumDiscountAmount: row.maximumDiscountAmount,
      validFrom: this.dateOnly(row.validFrom),
      validTo: this.dateOnly(row.validTo),
      usageLimit: row.usageLimit,
      perCustomerLimit: row.perCustomerLimit,
      applicableRoomTypeIds: [...row.applicableRoomTypeIds],
      applicableRatePlanIds: [...row.applicableRatePlanIds],
      status: row.status,
      description: row.description,
    };
    this.fieldErrors = {};
    this.saveError = '';
    this.dialogOpen = true;
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm('Discard unsaved promo code changes?')) return;
    this.dialogOpen = false;
    this.editingRow = null;
    this.draft = this.emptyDraft();
  }

  save() {
    this.fieldErrors = {};
    this.saveError = '';
    const request = this.normalizedDraft();
    const validationMessage = this.validate(request);
    if (validationMessage) {
      this.saveError = validationMessage;
      return;
    }

    const request$: Observable<unknown> = this.editingRow
      ? this.api.updatePromoCode(this.editingRow.id, request)
      : this.api.createPromoCode(request);

    request$.subscribe({
      next: () => {
        this.closeDialog(false);
        this.load();
      },
      error: (error: HttpErrorResponse) => this.applyError(error),
    });
  }

  remove(row: PromoCodeMaster) {
    if (!window.confirm(`Delete promo code ${row.promoCode}?`)) return;
    this.api.deletePromoCode(row.id).subscribe({
      next: () => this.load(),
      error: () => (this.error = 'Unable to delete promo code.'),
    });
  }

  draftHotelChanged() {
    this.draft.applicableRoomTypeIds = [];
    this.draft.applicableRatePlanIds = [];
  }

  filteredRoomTypes(): BillingPromotionsLookup[] {
    const hotelId = this.draft.hotelId;
    return hotelId ? this.lookups.roomTypes.filter(item => item.parentId === hotelId) : this.lookups.roomTypes;
  }

  filteredRatePlans(): BillingPromotionsLookup[] {
    const hotelId = this.draft.hotelId;
    return hotelId ? this.lookups.ratePlans.filter(item => item.parentId === hotelId) : this.lookups.ratePlans;
  }

  fieldError(field: string) {
    return this.fieldErrors[field]?.[0] ?? '';
  }

  dateOnly(value: string) {
    return String(value ?? '').slice(0, 10);
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 }).format(Number(value ?? 0));
  }

  moneyOrDash(value?: number | null) {
    return value === null || value === undefined ? '-' : this.money(value);
  }

  private applyError(error: HttpErrorResponse) {
    this.saveError = error.error?.message ?? 'Unable to save promo code.';
    this.fieldErrors = error.error?.errors ?? {};
  }

  private normalizedDraft(): UpsertPromoCodeRequest {
    const numberOrNull = (value: unknown) => value === '' || value === null || value === undefined ? null : Number(value);
    const intOrNull = (value: unknown) => value === '' || value === null || value === undefined ? null : Math.max(0, Number(value));

    return {
      hotelId: String(this.draft.hotelId ?? ''),
      promoCode: String(this.draft.promoCode ?? '').trim().toUpperCase(),
      promoName: String(this.draft.promoName ?? '').trim(),
      discountType: this.draft.discountType || 'Percentage',
      discountValue: Number(this.draft.discountValue ?? 0),
      minimumBookingAmount: numberOrNull(this.draft.minimumBookingAmount),
      maximumDiscountAmount: numberOrNull(this.draft.maximumDiscountAmount),
      validFrom: this.draft.validFrom,
      validTo: this.draft.validTo,
      usageLimit: intOrNull(this.draft.usageLimit),
      perCustomerLimit: intOrNull(this.draft.perCustomerLimit),
      applicableRoomTypeIds: this.draft.applicableRoomTypeIds ?? [],
      applicableRatePlanIds: this.draft.applicableRatePlanIds ?? [],
      status: this.draft.status || 'Active',
      description: String(this.draft.description ?? '').trim() || null,
    };
  }

  private validate(request: UpsertPromoCodeRequest) {
    if (!request.hotelId) return 'Hotel is required.';
    if (!request.promoCode || !request.promoName) return 'Promo code and promo name are required.';
    if (request.discountType === 'Percentage' && (request.discountValue < 0 || request.discountValue > 100)) {
      return 'Percentage discount value must be between 0 and 100.';
    }
    if (request.maximumDiscountAmount !== null && request.maximumDiscountAmount !== undefined && request.maximumDiscountAmount <= 0) {
      return 'Maximum discount amount must be greater than 0.';
    }
    if (!request.validFrom || !request.validTo) return 'Valid from and valid to are required.';
    if (request.validTo < request.validFrom) return 'Valid to must be greater than or equal to valid from.';
    return null;
  }

  private emptyDraft(): UpsertPromoCodeRequest {
    const today = new Date().toISOString().slice(0, 10);
    const validTo = new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString().slice(0, 10);
    return {
      hotelId: this.hotelId || this.lookups.hotels[0]?.id || '',
      promoCode: '',
      promoName: '',
      discountType: this.lookups.discountTypes[0] ?? 'Percentage',
      discountValue: 0,
      minimumBookingAmount: null,
      maximumDiscountAmount: null,
      validFrom: today,
      validTo,
      usageLimit: null,
      perCustomerLimit: null,
      applicableRoomTypeIds: [],
      applicableRatePlanIds: [],
      status: 'Active',
      description: '',
    };
  }
}
