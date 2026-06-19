import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { ChartOfAccount, LedgerMapping, LedgerMappingType, SaveLedgerMappingRequest } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';
import {
  FINANCE_FILTER_TITLE,
  ShellTopFilterDrawerService,
  financeHotelFilterOptions,
  financeSelectOptions,
  upsertFinanceShellFilters,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../finance-shell-filter-options';

const MAPPING_TYPES: LedgerMappingType[] = ['Revenue', 'Tax', 'Payment', 'Receivable', 'Discount', 'Refund', 'Advance', 'Deposit', 'Clearing'];

@Component({
  selector: 'app-ledger-mappings-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Ledger Mappings</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="startNew()" [disabled]="!hotelId">New Mapping</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Mappings</span><strong>{{ mappings.length }}</strong></article>
        <article class="finance-kpi"><span>Accounts</span><strong>{{ accounts.length }}</strong></article>
        <article class="finance-kpi"><span>Active</span><strong>{{ activeMappings }}</strong></article>
      </section>

      <div class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </div>

      @if (showForm) {
        <form class="finance-form" (ngSubmit)="save()">
          <div class="finance-form-heading">
            <h2>{{ form.ledgerMappingId ? 'Edit Mapping' : 'New Mapping' }}</h2>
            <section class="finance-actions">
              <button type="button" class="finance-button secondary" (click)="cancelForm()">Cancel</button>
            </section>
          </div>
          <label class="finance-field">
            <span>Type</span>
            <select [(ngModel)]="form.mappingType" name="mappingType">
              @for (type of mappingTypes; track type) {
                <option [value]="type">{{ type }}</option>
              }
            </select>
          </label>
          <label class="finance-field">
            <span>Source Key</span>
            <input [(ngModel)]="form.sourceKey" name="sourceKey" required />
          </label>
          <label class="finance-field">
            <span>Source Name</span>
            <input [(ngModel)]="form.sourceName" name="sourceName" />
          </label>
          <label class="finance-field">
            <span>Ledger Account</span>
            <select [(ngModel)]="form.accountId" name="accountId" required>
              <option value="">Select</option>
              @for (account of accounts; track account.accountId) {
                <option [value]="account.accountId">{{ account.accountCode }} - {{ account.accountName }}</option>
              }
            </select>
          </label>
          <label class="finance-field">
            <span>Effective From</span>
            <input [(ngModel)]="form.effectiveFrom" name="effectiveFrom" type="date" />
          </label>
          <label class="finance-field">
            <span>Effective To</span>
            <input [(ngModel)]="form.effectiveTo" name="effectiveTo" type="date" />
          </label>
          <label class="finance-field">
            <span>Status</span>
            <select [(ngModel)]="form.status" name="status">
              <option value="Active">Active</option>
              <option value="Inactive">Inactive</option>
            </select>
          </label>
          <section class="finance-actions">
            <button type="submit" class="finance-button" [disabled]="saving || !canSave()">Save</button>
          </section>
        </form>
      }

      <div class="finance-table-wrap">
        <div class="finance-section-heading">
          <h2>Mappings</h2>
          <span class="finance-count">{{ mappings.length }} records</span>
        </div>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!mappings.length) {
          <div class="finance-empty">
            <p>No ledger mappings found.</p>
            <section class="finance-actions">
              <button type="button" class="finance-button" (click)="startNew()" [disabled]="!hotelId">New Mapping</button>
            </section>
          </div>
        } @else {
          <table class="finance-table">
            <thead>
              <tr><th>Type</th><th>Source</th><th>Ledger Account</th><th>Effective</th><th>Status</th><th></th></tr>
            </thead>
            <tbody>
              @for (mapping of mappings; track mapping.ledgerMappingId) {
                <tr>
                  <td>{{ mapping.mappingType }}</td>
                  <td>
                    <strong>{{ mapping.sourceKey }}</strong>
                    @if (mapping.sourceName) {
                      <span class="mapping-subtext">{{ mapping.sourceName }}</span>
                    }
                  </td>
                  <td>{{ mapping.accountCode }} - {{ mapping.accountName }}</td>
                  <td>{{ effectiveLabel(mapping) }}</td>
                  <td><span class="finance-status" [class.neutral]="mapping.status !== 'Active'">{{ mapping.status }}</span></td>
                  <td><button type="button" class="finance-button secondary" (click)="edit(mapping)">Edit</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </div>
    </section>
  `,
  styleUrls: ['./ledger-mappings-page.component.scss'],
})
export class LedgerMappingsPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceSetupService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  readonly mappingTypes = MAPPING_TYPES;
  hotels: UserHotel[] = [];
  hotelId = '';
  mappingType = '';
  status = 'Active';
  mappings: LedgerMapping[] = [];
  accounts: ChartOfAccount[] = [];
  saving = false;
  errorMessage = '';
  showForm = false;
  form: SaveLedgerMappingRequest = this.blankForm();

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get activeMappings() {
    return this.mappings.filter(mapping => mapping.status === 'Active').length;
  }

  ngOnInit() {
    this.loadHotelOptions();
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    if (!this.hotelId.trim()) {
      this.mappings = [];
      this.accounts = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'ledger mappings');
      return;
    }

    this.loadAccounts();
    this.service.ledgerMappings({ hotelId: this.hotelId, mappingType: this.mappingType, status: this.status }).subscribe({
      next: mappings => {
        this.mappings = mappings;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  save() {
    if (!this.canSave()) return;

    this.saving = true;
    const request: SaveLedgerMappingRequest = {
      ...this.form,
      hotelId: this.hotelId,
      sourceName: this.form.sourceName?.trim() || null,
      effectiveFrom: this.form.effectiveFrom || null,
      effectiveTo: this.form.effectiveTo || null,
    };
    this.service.saveLedgerMapping(request).subscribe({
      next: () => {
        this.saving = false;
        this.resetForm();
        this.showForm = false;
        this.load();
      },
      error: error => {
        this.saving = false;
        this.errorMessage = readError(error);
      },
    });
  }

  edit(mapping: LedgerMapping) {
    this.hotelId = mapping.hotelId;
    this.form = {
      ledgerMappingId: mapping.ledgerMappingId,
      hotelId: mapping.hotelId,
      mappingType: mapping.mappingType,
      sourceKey: mapping.sourceKey,
      sourceName: mapping.sourceName ?? '',
      accountId: mapping.accountId,
      effectiveFrom: mapping.effectiveFrom ?? '',
      effectiveTo: mapping.effectiveTo ?? '',
      status: mapping.status,
    };
    this.showForm = true;
  }

  startNew() {
    this.resetForm();
    this.showForm = true;
    if (this.hotelId.trim() && !this.accounts.length) {
      this.loadAccounts();
    }
  }

  cancelForm() {
    this.resetForm();
    this.showForm = false;
  }

  clearFilters() {
    this.mappingType = '';
    this.status = 'Active';
    this.registerShellFilters();
    this.load();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.accounts = [];
    this.resetForm();
    this.registerShellFilters();
    this.load();
  }

  canSave() {
    return Boolean(this.hotelId.trim() && this.form.sourceKey.trim() && this.form.accountId);
  }

  effectiveLabel(mapping: LedgerMapping) {
    if (mapping.effectiveFrom && mapping.effectiveTo) return `${mapping.effectiveFrom} to ${mapping.effectiveTo}`;
    if (mapping.effectiveFrom) return `From ${mapping.effectiveFrom}`;
    if (mapping.effectiveTo) return `Until ${mapping.effectiveTo}`;
    return 'Always';
  }

  private loadAccounts() {
    this.service.chartOfAccounts({ hotelId: this.hotelId, status: 'Active' }).subscribe({
      next: accounts => {
        this.accounts = accounts;
        if (!this.form.accountId || !accounts.some(account => account.accountId === this.form.accountId)) {
          this.form.accountId = accounts[0]?.accountId ?? '';
        }
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  private loadHotelOptions() {
    const user = this.auth.currentUser();
    this.hotels = financeHotelOptions(user);
    this.hotelId = selectFinanceHotelId(user, this.hotelId);
  }

  private registerShellFilters(): void {
    this.unregisterShellFilters = upsertFinanceShellFilters(
      this.shellFilters,
      this.unregisterShellFilters,
      this.ledgerMappingsShellFilterConfig()
    );
  }

  private ledgerMappingsShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-ledger-mappings',
      title: FINANCE_FILTER_TITLE,
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: financeHotelFilterOptions(this.hotels),
          disabled: !this.hotels.length,
          width: 'lg',
        },
        {
          id: 'mappingType',
          label: 'Type',
          type: 'select',
          options: financeSelectOptions('All types', this.mappingTypes),
        },
        {
          id: 'status',
          label: 'Status',
          type: 'select',
          options: financeSelectOptions('All statuses', ['Active', 'Inactive']),
          defaultValue: 'Active',
        },
      ],
      values: {
        hotelId: this.hotelId,
        mappingType: this.mappingType,
        status: this.status,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] ?? '';
    this.mappingType = values['mappingType'] ?? '';
    this.status = values['status'] ?? 'Active';
    if (this.hotelId !== previousHotelId) {
      this.accounts = [];
      this.resetForm();
    }
    this.registerShellFilters();
    this.load();
  }

  private resetForm() {
    this.form = this.blankForm();
    this.form.accountId = this.accounts[0]?.accountId ?? '';
  }

  private blankForm(): SaveLedgerMappingRequest {
    return {
      hotelId: this.hotelId,
      mappingType: 'Revenue',
      sourceKey: '',
      sourceName: '',
      accountId: '',
      effectiveFrom: '',
      effectiveTo: '',
      status: 'Active',
    };
  }
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
