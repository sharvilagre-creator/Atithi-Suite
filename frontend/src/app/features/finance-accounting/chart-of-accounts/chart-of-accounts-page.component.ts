import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { AccountGroup, ChartOfAccount, SaveChartOfAccountRequest } from '../../../core/models/finance.model';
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

@Component({
  selector: 'app-chart-of-accounts-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Chart of Accounts</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="startNew()">New Account</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Accounts</span><strong>{{ accounts.length }}</strong></article>
        <article class="finance-kpi"><span>Groups</span><strong>{{ groups.length }}</strong></article>
        <article class="finance-kpi"><span>Control</span><strong>{{ controlAccounts }}</strong></article>
      </section>

      <div class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="loadAccounts()">Refresh</button>
        </section>
      </div>

      @if (showForm) {
        <form class="finance-form" (ngSubmit)="save()">
          <div class="finance-form-heading">
            <h2>{{ form.accountId ? 'Edit Account' : 'New Account' }}</h2>
            <section class="finance-actions">
              <button type="button" class="finance-button secondary" (click)="cancelForm()">Cancel</button>
            </section>
          </div>
          <label class="finance-field">
            <span>Group</span>
            <select [(ngModel)]="form.accountGroupId" name="accountGroupId" required>
              <option value="">Select</option>
              @for (group of groups; track group.accountGroupId) {
                <option [value]="group.accountGroupId">{{ group.groupCode }} - {{ group.groupName }}</option>
              }
            </select>
          </label>
          <label class="finance-field">
            <span>Code</span>
            <input [(ngModel)]="form.accountCode" name="accountCode" required />
          </label>
          <label class="finance-field">
            <span>Name</span>
            <input [(ngModel)]="form.accountName" name="accountName" required />
          </label>
          <label class="finance-field">
            <span>Type</span>
            <select [(ngModel)]="form.accountType" name="accountType">
              <option value="Asset">Asset</option>
              <option value="Liability">Liability</option>
              <option value="Equity">Equity</option>
              <option value="Income">Income</option>
              <option value="Expense">Expense</option>
            </select>
          </label>
          <label class="finance-field">
            <span>Normal Balance</span>
            <select [(ngModel)]="form.normalBalance" name="normalBalance">
              <option value="Debit">Debit</option>
              <option value="Credit">Credit</option>
            </select>
          </label>
          <label class="finance-field">
            <span>Status</span>
            <select [(ngModel)]="form.status" name="status">
              <option value="Active">Active</option>
              <option value="Inactive">Inactive</option>
            </select>
          </label>
          <label class="finance-field">
            <span>Manual</span>
            <select [(ngModel)]="manualPosting" name="manualPosting">
              <option [ngValue]="true">Allowed</option>
              <option [ngValue]="false">Blocked</option>
            </select>
          </label>
          <label class="finance-field">
            <span>Control</span>
            <select [(ngModel)]="controlAccount" name="controlAccount">
              <option [ngValue]="false">No</option>
              <option [ngValue]="true">Yes</option>
            </select>
          </label>
          <section class="finance-actions">
            <button type="submit" class="finance-button" [disabled]="saving || !canSave()">Save</button>
          </section>
        </form>
      }

      <div class="finance-table-wrap">
        <div class="finance-section-heading">
          <h2>Accounts</h2>
          <span class="finance-count">{{ accounts.length }} records</span>
        </div>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!accounts.length) {
          <div class="finance-empty">
            <p>No accounts found.</p>
            <section class="finance-actions">
              <button type="button" class="finance-button" (click)="startNew()">New Account</button>
            </section>
          </div>
        } @else {
          <table class="finance-table">
            <thead>
              <tr><th>Code</th><th>Name</th><th>Type</th><th>Balance</th><th>Flags</th><th>Status</th><th></th></tr>
            </thead>
            <tbody>
              @for (account of accounts; track account.accountId) {
                <tr>
                  <td>{{ account.accountCode }}</td>
                  <td>{{ account.accountName }}</td>
                  <td>{{ account.accountType }}</td>
                  <td>{{ account.normalBalance }}</td>
                  <td>{{ account.isControlAccount ? 'Control' : 'Posting' }}</td>
                  <td><span class="finance-status" [class.neutral]="account.status !== 'Active'">{{ account.status }}</span></td>
                  <td><button type="button" class="finance-button secondary" (click)="edit(account)">Edit</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </div>
    </section>
  `,
  styleUrls: ['./chart-of-accounts-page.component.scss'],
})
export class ChartOfAccountsPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceSetupService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  accountType = '';
  status = 'Active';
  groups: AccountGroup[] = [];
  accounts: ChartOfAccount[] = [];
  saving = false;
  errorMessage = '';
  manualPosting = true;
  controlAccount = false;
  showForm = false;
  form: SaveChartOfAccountRequest = this.blankForm();

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get controlAccounts() {
    return this.accounts.filter(account => account.isControlAccount).length;
  }

  ngOnInit() {
    this.loadHotelOptions();
    this.registerShellFilters();
    this.service.accountGroups().subscribe({
      next: groups => {
        this.groups = groups;
        this.form.accountGroupId = groups[0]?.accountGroupId ?? '';
      },
      error: error => this.errorMessage = readError(error),
    });
    this.loadAccounts();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  loadAccounts() {
    if (!this.hotelId.trim()) {
      this.accounts = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'accounts');
      return;
    }

    this.service.chartOfAccounts({ hotelId: this.hotelId, accountType: this.accountType, status: this.status }).subscribe({
      next: accounts => {
        this.accounts = accounts;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  save() {
    if (!this.canSave()) return;

    this.saving = true;
    const request = { ...this.form, hotelId: this.hotelId, allowManualPosting: this.manualPosting, isControlAccount: this.controlAccount };
    const action = request.accountId ? this.service.updateChartOfAccount(request.accountId, request) : this.service.saveChartOfAccount(request);
    action.subscribe({
      next: () => {
        this.saving = false;
        this.resetForm();
        this.showForm = false;
        this.loadAccounts();
      },
      error: error => {
        this.saving = false;
        this.errorMessage = readError(error);
      },
    });
  }

  edit(account: ChartOfAccount) {
    this.hotelId = account.hotelId ?? this.hotelId;
    this.manualPosting = account.allowManualPosting;
    this.controlAccount = account.isControlAccount;
    this.form = {
      accountId: account.accountId,
      hotelId: account.hotelId,
      accountGroupId: account.accountGroupId,
      accountCode: account.accountCode,
      accountName: account.accountName,
      accountType: account.accountType,
      normalBalance: account.normalBalance,
      isControlAccount: account.isControlAccount,
      allowManualPosting: account.allowManualPosting,
      status: account.status,
      rowVersion: account.rowVersion,
    };
    this.showForm = true;
  }

  startNew() {
    this.resetForm();
    this.showForm = true;
  }

  cancelForm() {
    this.resetForm();
    this.showForm = false;
  }

  clearFilters() {
    this.accountType = '';
    this.status = 'Active';
    this.registerShellFilters();
    this.loadAccounts();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.resetForm();
    this.registerShellFilters();
    this.loadAccounts();
  }

  canSave() {
    return Boolean(this.hotelId.trim() && this.form.accountGroupId && this.form.accountCode.trim() && this.form.accountName.trim());
  }

  resetForm() {
    this.manualPosting = true;
    this.controlAccount = false;
    this.form = this.blankForm();
    this.form.accountGroupId = this.groups[0]?.accountGroupId ?? '';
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
      this.chartOfAccountsShellFilterConfig()
    );
  }

  private chartOfAccountsShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-chart-of-accounts',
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
          id: 'accountType',
          label: 'Type',
          type: 'select',
          options: financeSelectOptions('All types', ['Asset', 'Liability', 'Equity', 'Income', 'Expense']),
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
        accountType: this.accountType,
        status: this.status,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] ?? '';
    this.accountType = values['accountType'] ?? '';
    this.status = values['status'] ?? 'Active';
    if (this.hotelId !== previousHotelId) {
      this.resetForm();
    }
    this.registerShellFilters();
    this.loadAccounts();
  }

  private blankForm(): SaveChartOfAccountRequest {
    return {
      hotelId: this.hotelId,
      accountGroupId: '',
      accountCode: '',
      accountName: '',
      accountType: 'Asset',
      normalBalance: 'Debit',
      isControlAccount: false,
      allowManualPosting: true,
      status: 'Active',
    };
  }
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
