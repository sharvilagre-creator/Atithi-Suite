import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { ChartOfAccount, PostingRule, SavePostingRuleRequest } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';
import {
  FINANCE_FILTER_TITLE,
  ShellTopFilterDrawerService,
  financeHotelFilterOptions,
  upsertFinanceShellFilters,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../finance-shell-filter-options';

@Component({
  selector: 'app-posting-rules-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page posting-rules-page">
      <header class="finance-page-heading posting-page-heading">
        <div class="posting-title">
          <span class="posting-eyebrow">Finance Setup</span>
          <h1>Posting Rules</h1>
        </div>
        <section class="finance-actions">
          <button type="button" class="finance-button secondary" (click)="startNew()">New Rule</button>
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="posting-summary">
        <article>
          <span>Hotel</span>
          <strong>{{ selectedHotelName }}</strong>
        </article>
        <article>
          <span>Rules</span>
          <strong>{{ rules.length }}</strong>
        </article>
        <article>
          <span>Accounts</span>
          <strong>{{ accounts.length }}</strong>
        </article>
        <article>
          <span>Mode</span>
          <strong>{{ selectedRuleId ? 'Edit' : 'New' }}</strong>
        </article>
      </section>

      <header class="finance-toolbar finance-toolbar-search posting-filter-bar">
        <label class="finance-field">
          <span>Event</span>
          <input [(ngModel)]="eventCode" (keyup.enter)="load()" placeholder="INVOICE_POSTED" />
        </label>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <form class="finance-form posting-rule-builder" (ngSubmit)="save()">
        <div class="finance-form-heading posting-builder-heading">
          <div>
            <h2>{{ selectedRuleId ? 'Edit Posting Rule' : 'New Posting Rule' }}</h2>
            <span class="posting-rule-key">{{ saveEventCode || 'EVENT_CODE' }}</span>
          </div>
          <span class="finance-status" [class.warn]="ruleStatus === 'Draft'" [class.neutral]="ruleStatus === 'Inactive'">{{ ruleStatus }}</span>
        </div>

        <div class="posting-builder-grid">
          <section class="posting-builder-section">
            <h3>Rule Details</h3>
            <div class="posting-field-grid">
              <label class="finance-field rule-name-field">
                <span>Rule Name</span>
                <input [(ngModel)]="ruleName" name="ruleName" required />
              </label>
              <label class="finance-field">
                <span>Source Type</span>
                <select [(ngModel)]="sourceType" name="sourceType">
                  <option value="Invoice">Invoice</option>
                  <option value="Payment">Payment</option>
                  <option value="Refund">Refund</option>
                </select>
              </label>
              <label class="finance-field">
                <span>Event Code</span>
                <input [(ngModel)]="saveEventCode" name="saveEventCode" required />
              </label>
              <label class="finance-field">
                <span>Status</span>
                <select [(ngModel)]="ruleStatus" name="ruleStatus">
                  <option value="Draft">Draft</option>
                  <option value="Active">Active</option>
                  <option value="Inactive">Inactive</option>
                </select>
              </label>
            </div>
          </section>

          <section class="posting-builder-section ledger-impact-section">
            <h3>Ledger Impact</h3>
            <div class="posting-ledger-grid">
              <label class="finance-field">
                <span>Debit Account</span>
                <select [(ngModel)]="debitAccountId" name="debitAccountId" required>
                  <option value="">Select</option>
                  @for (account of accounts; track account.accountId) {
                    <option [value]="account.accountId">{{ account.accountCode }} - {{ account.accountName }}</option>
                  }
                </select>
              </label>
              <label class="finance-field">
                <span>Credit Account</span>
                <select [(ngModel)]="creditAccountId" name="creditAccountId" required>
                  <option value="">Select</option>
                  @for (account of accounts; track account.accountId) {
                    <option [value]="account.accountId">{{ account.accountCode }} - {{ account.accountName }}</option>
                  }
                </select>
              </label>
              <label class="finance-field">
                <span>Amount Source</span>
                <select [(ngModel)]="amountSource" name="amountSource">
                  <option value="Amount">Amount</option>
                  <option value="TaxableAmount">TaxableAmount</option>
                  <option value="TaxAmount">TaxAmount</option>
                  <option value="CashBankAmount">CashBankAmount</option>
                </select>
              </label>
            </div>
          </section>
        </div>

        <section class="finance-actions posting-builder-actions">
          <button type="submit" class="finance-button" [disabled]="saving || !hotelId || !debitAccountId || !creditAccountId">Save</button>
          <button type="button" class="finance-button secondary" (click)="testSelected()" [disabled]="!selectedRuleId">Test</button>
          <button type="button" class="finance-button secondary" (click)="startNew()">Clear</button>
        </section>
      </form>

      @if (testMessage) {
        <section class="finance-kpis">
          <article class="finance-kpi"><span>Rule Test</span><strong>{{ testMessage }}</strong></article>
        </section>
      }

      <section class="finance-table-wrap posting-rules-table">
        <div class="finance-section-heading">
          <h2>Rules</h2>
          <span class="finance-count">{{ rules.length }} records</span>
        </div>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rules.length) {
          <div class="finance-empty posting-empty">
            <p>No posting rules found.</p>
            <section class="finance-actions">
              <button type="button" class="finance-button" (click)="startNew()">New Rule</button>
            </section>
          </div>
        } @else {
          <table class="finance-table">
            <thead><tr><th>Event</th><th>Name</th><th>Source</th><th>Timing</th><th>Lines</th><th>Status</th><th></th></tr></thead>
            <tbody>
              @for (rule of rules; track rule.postingRuleId) {
                <tr [class.is-selected]="rule.postingRuleId === selectedRuleId">
                  <td><span class="posting-code">{{ rule.eventCode }}</span></td>
                  <td><strong>{{ rule.ruleName }}</strong></td>
                  <td><span class="posting-source">{{ rule.sourceType }}</span></td>
                  <td>{{ rule.postingTiming }}</td>
                  <td>{{ rule.lines.length }}</td>
                  <td><span class="finance-status" [class.warn]="rule.status === 'Draft'" [class.neutral]="rule.status === 'Inactive'">{{ rule.status }}</span></td>
                  <td><button type="button" class="finance-button secondary" (click)="select(rule)">Select</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./posting-rules-page.component.scss'],
})
export class PostingRulesPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceSetupService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  eventCode = '';
  saveEventCode = 'INVOICE_POSTED';
  sourceType = 'Invoice';
  ruleName = 'Invoice posting';
  amountSource = 'Amount';
  debitAccountId = '';
  creditAccountId = '';
  ruleStatus: SavePostingRuleRequest['status'] = 'Draft';
  selectedRuleId = '';
  rules: PostingRule[] = [];
  accounts: ChartOfAccount[] = [];
  saving = false;
  testMessage = '';
  errorMessage = '';

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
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
    if (!this.hotelId) {
      this.rules = [];
      this.accounts = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'posting rules');
      return;
    }

    this.service.chartOfAccounts({ hotelId: this.hotelId, status: 'Active' }).subscribe({
      next: accounts => {
        this.accounts = accounts;
        this.ensureAccountSelections();
      },
      error: error => this.errorMessage = readError(error),
    });
    this.service.postingRules({ hotelId: this.hotelId, eventCode: this.eventCode }).subscribe({
      next: rules => {
        this.rules = rules;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  save() {
    if (!this.hotelId || !this.debitAccountId || !this.creditAccountId || !this.ruleName.trim() || !this.saveEventCode.trim()) return;

    this.saving = true;
    const request: SavePostingRuleRequest = {
      postingRuleId: this.selectedRuleId || null,
      hotelId: this.hotelId,
      eventCode: this.saveEventCode,
      ruleName: this.ruleName,
      sourceType: this.sourceType,
      postingTiming: 'OnEvent',
      isDefault: false,
      status: this.ruleStatus,
      lines: [
        { lineNumber: 1, debitCredit: 'Debit', accountId: this.debitAccountId, amountSource: this.amountSource, descriptionTemplate: '{{eventCode}} debit', dimensionSource: null, isTaxLine: false, isReceivableLine: this.sourceType === 'Invoice', isCashBankLine: false, status: 'Active' },
        { lineNumber: 2, debitCredit: 'Credit', accountId: this.creditAccountId, amountSource: this.amountSource, descriptionTemplate: '{{eventCode}} credit', dimensionSource: null, isTaxLine: false, isReceivableLine: false, isCashBankLine: this.sourceType !== 'Invoice', status: 'Active' },
      ],
    };
    this.service.savePostingRule(request).subscribe({
      next: rule => {
        this.saving = false;
        this.selectedRuleId = rule.postingRuleId;
        this.load();
      },
      error: error => {
        this.saving = false;
        this.errorMessage = readError(error);
      },
    });
  }

  select(rule: PostingRule) {
    this.selectedRuleId = rule.postingRuleId;
    this.saveEventCode = rule.eventCode;
    this.sourceType = rule.sourceType;
    this.ruleName = rule.ruleName;
    this.ruleStatus = rule.status;
    this.amountSource = rule.lines[0]?.amountSource ?? this.amountSource;
    this.debitAccountId = rule.lines.find(line => line.debitCredit === 'Debit')?.accountId ?? this.debitAccountId;
    this.creditAccountId = rule.lines.find(line => line.debitCredit === 'Credit')?.accountId ?? this.creditAccountId;
  }

  testSelected() {
    this.service.testPostingRule(this.selectedRuleId, {
      postingDate: today(),
      amounts: { amount: 1000, taxableAmount: 900, taxAmount: 100, cashBankAmount: 1000 },
    }).subscribe({
      next: result => this.testMessage = result.balanced ? `Balanced ${result.totalDebit}` : result.errors.join(', '),
      error: error => this.errorMessage = readError(error),
    });
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.selectedRuleId = '';
    this.debitAccountId = '';
    this.creditAccountId = '';
    this.testMessage = '';
    this.registerShellFilters();
    this.load();
  }

  startNew() {
    this.selectedRuleId = '';
    this.ruleName = 'Invoice posting';
    this.sourceType = 'Invoice';
    this.saveEventCode = this.eventCode || 'INVOICE_POSTED';
    this.amountSource = 'Amount';
    this.ruleStatus = 'Draft';
    this.testMessage = '';
    this.ensureAccountSelections(true);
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
      this.postingRulesShellFilterConfig()
    );
  }

  private postingRulesShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-posting-rules',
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
      ],
      values: {
        hotelId: this.hotelId,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const hotelId = values['hotelId'] ?? '';
    if (hotelId !== this.hotelId) {
      this.selectedRuleId = '';
      this.debitAccountId = '';
      this.creditAccountId = '';
      this.testMessage = '';
    }
    this.hotelId = hotelId;
    this.registerShellFilters();
    this.load();
  }

  private ensureAccountSelections(reset = false) {
    if (reset || !this.debitAccountId || !this.accounts.some(account => account.accountId === this.debitAccountId)) {
      this.debitAccountId = this.accounts[0]?.accountId ?? '';
    }
    if (reset || !this.creditAccountId || !this.accounts.some(account => account.accountId === this.creditAccountId)) {
      this.creditAccountId = this.accounts[1]?.accountId ?? this.accounts[0]?.accountId ?? '';
    }
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
