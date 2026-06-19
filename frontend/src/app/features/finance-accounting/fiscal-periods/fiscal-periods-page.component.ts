import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { AccountingPeriod, FiscalYear, SaveAccountingPeriodRequest, SaveFiscalYearRequest } from '../../../core/models/finance.model';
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
  selector: 'app-fiscal-periods-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Fiscal Years / Periods</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="startFiscalYear()" [disabled]="!hotelId">New Fiscal Year</button>
          <button type="button" class="finance-button secondary" (click)="startPeriod()" [disabled]="!fiscalYears.length">New Period</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Fiscal Years</span><strong>{{ fiscalYears.length }}</strong></article>
        <article class="finance-kpi"><span>Periods</span><strong>{{ periods.length }}</strong></article>
        <article class="finance-kpi"><span>Locked</span><strong>{{ lockedPeriods }}</strong></article>
      </section>

      <div class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </div>

      @if (showFiscalForm) {
        <form class="finance-form" (ngSubmit)="saveFiscalYear()">
          <div class="finance-form-heading">
            <h2>{{ fiscalForm.fiscalYearId ? 'Edit Fiscal Year' : 'New Fiscal Year' }}</h2>
            <section class="finance-actions">
              <button type="button" class="finance-button secondary" (click)="cancelFiscalYear()">Cancel</button>
            </section>
          </div>
          <label class="finance-field">
            <span>Code</span>
            <input [(ngModel)]="fiscalForm.fiscalYearCode" name="fiscalYearCode" required />
          </label>
          <label class="finance-field">
            <span>Name</span>
            <input [(ngModel)]="fiscalForm.fiscalYearName" name="fiscalYearName" required />
          </label>
          <label class="finance-field">
            <span>Start Date</span>
            <input type="date" [(ngModel)]="fiscalForm.startDate" name="fiscalYearStartDate" required />
          </label>
          <label class="finance-field">
            <span>End Date</span>
            <input type="date" [(ngModel)]="fiscalForm.endDate" name="fiscalYearEndDate" required />
          </label>
          <label class="finance-field">
            <span>Current</span>
            <select [(ngModel)]="fiscalForm.isCurrent" name="isCurrent">
              <option [ngValue]="true">Yes</option>
              <option [ngValue]="false">No</option>
            </select>
          </label>
          <section class="finance-actions">
            <button type="submit" class="finance-button" [disabled]="saving || !canSaveFiscalYear()">Save</button>
          </section>
        </form>
      }

      @if (showPeriodForm) {
        <form class="finance-form" (ngSubmit)="savePeriod()">
          <div class="finance-form-heading">
            <h2>{{ periodForm.accountingPeriodId ? 'Edit Period' : 'New Period' }}</h2>
            <section class="finance-actions">
              <button type="button" class="finance-button secondary" (click)="cancelPeriod()">Cancel</button>
            </section>
          </div>
          <label class="finance-field">
            <span>Fiscal Year</span>
            <select [(ngModel)]="periodForm.fiscalYearId" name="fiscalYearId" required>
              <option value="">Select</option>
              @for (year of fiscalYears; track year.fiscalYearId) {
                <option [value]="year.fiscalYearId">{{ year.fiscalYearCode }} - {{ year.fiscalYearName }}</option>
              }
            </select>
          </label>
          <label class="finance-field">
            <span>Code</span>
            <input [(ngModel)]="periodForm.periodCode" name="periodCode" required />
          </label>
          <label class="finance-field">
            <span>Name</span>
            <input [(ngModel)]="periodForm.periodName" name="periodName" required />
          </label>
          <label class="finance-field">
            <span>Start Date</span>
            <input type="date" [(ngModel)]="periodForm.startDate" name="periodStartDate" required />
          </label>
          <label class="finance-field">
            <span>End Date</span>
            <input type="date" [(ngModel)]="periodForm.endDate" name="periodEndDate" required />
          </label>
          <label class="finance-field">
            <span>Status</span>
            <select [(ngModel)]="periodForm.periodStatus" name="periodStatus">
              <option value="Open">Open</option>
              <option value="Closed">Closed</option>
              <option value="Locked">Locked</option>
            </select>
          </label>
          <section class="finance-actions">
            <button type="submit" class="finance-button" [disabled]="saving || !canSavePeriod()">Save</button>
          </section>
        </form>
      }

      <section class="finance-split">
        <div class="finance-card-list">
          <div class="finance-section-heading">
            <h2>Fiscal Years</h2>
            <span class="finance-count">{{ fiscalYears.length }} records</span>
          </div>
          @if (errorMessage) {
            <p class="finance-error">{{ errorMessage }}</p>
          } @else if (!hotelId) {
            <div class="finance-empty"><p>Select a hotel to load fiscal years.</p></div>
          } @else if (!fiscalYears.length) {
            <div class="finance-empty">
              <p>No fiscal years found.</p>
              <section class="finance-actions">
                <button type="button" class="finance-button" (click)="startFiscalYear()">New Fiscal Year</button>
              </section>
            </div>
          } @else {
            @for (year of fiscalYears; track year.fiscalYearId) {
              <article class="finance-list-item">
                <strong>{{ year.fiscalYearCode }} - {{ year.fiscalYearName }}</strong>
                <span>{{ year.startDate }} to {{ year.endDate }}</span>
                <span class="finance-status" [class.warn]="year.fiscalYearStatus === 'Locked'" [class.neutral]="year.fiscalYearStatus === 'Closed'">{{ year.fiscalYearStatus }}</span>
                @if (year.isCurrent) {
                  <span class="finance-status">Current</span>
                }
                <section class="finance-actions">
                  <button type="button" class="finance-button secondary" (click)="editFiscalYear(year)">Edit</button>
                </section>
              </article>
            }
          }
        </div>

        <div class="finance-table-wrap">
          <div class="finance-section-heading">
            <h2>Accounting Periods</h2>
            <span class="finance-count">{{ periods.length }} records</span>
          </div>
          @if (!hotelId) {
            <div class="finance-empty"><p>Select a hotel to load accounting periods.</p></div>
          } @else if (!periods.length) {
            <div class="finance-empty">
              <p>No accounting periods found.</p>
              <section class="finance-actions">
                <button type="button" class="finance-button" (click)="startPeriod()" [disabled]="!fiscalYears.length">New Period</button>
              </section>
            </div>
          } @else {
            <table class="finance-table">
              <thead>
                <tr><th>Code</th><th>Name</th><th>Fiscal Year</th><th>Start</th><th>End</th><th>Status</th><th>Reason</th><th></th></tr>
              </thead>
              <tbody>
                @for (period of periods; track period.accountingPeriodId) {
                  <tr>
                    <td>{{ period.periodCode }}</td>
                    <td>{{ period.periodName }}</td>
                    <td>{{ fiscalYearCode(period.fiscalYearId) }}</td>
                    <td>{{ period.startDate }}</td>
                    <td>{{ period.endDate }}</td>
                    <td><span class="finance-status" [class.warn]="period.periodStatus === 'Locked'" [class.neutral]="period.periodStatus === 'Closed'">{{ period.periodStatus }}</span></td>
                    <td><input class="finance-inline-input" [(ngModel)]="statusReasons[period.accountingPeriodId]" placeholder="Reason" /></td>
                    <td>
                      <section class="finance-actions">
                        <button type="button" class="finance-button secondary" (click)="editPeriod(period)">Edit</button>
                        <button type="button" class="finance-button warn" (click)="lock(period)" [disabled]="period.periodStatus === 'Locked'">Lock</button>
                        <button type="button" class="finance-button secondary" (click)="reopen(period)" [disabled]="period.periodStatus === 'Open'">Reopen</button>
                      </section>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </div>
      </section>
    </section>
  `,
  styleUrls: ['./fiscal-periods-page.component.scss'],
})
export class FiscalPeriodsPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceSetupService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  fiscalYears: FiscalYear[] = [];
  periods: AccountingPeriod[] = [];
  statusReasons: Record<string, string> = {};
  showFiscalForm = false;
  showPeriodForm = false;
  saving = false;
  errorMessage = '';
  fiscalForm: SaveFiscalYearRequest = this.blankFiscalYear();
  periodForm: SaveAccountingPeriodRequest = this.blankPeriod();

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get lockedPeriods() {
    return this.periods.filter(period => period.periodStatus === 'Locked').length;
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
      this.fiscalYears = [];
      this.periods = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'fiscal years and accounting periods');
      return;
    }

    this.service.fiscalYears(this.hotelId).subscribe({
      next: years => {
        this.fiscalYears = years;
        this.periodForm.fiscalYearId ||= years.find(year => year.isCurrent)?.fiscalYearId ?? years[0]?.fiscalYearId ?? '';
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });

    this.service.accountingPeriods(this.hotelId).subscribe({
      next: periods => {
        this.periods = periods;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  startFiscalYear() {
    this.fiscalForm = this.blankFiscalYear();
    this.showFiscalForm = true;
  }

  editFiscalYear(year: FiscalYear) {
    this.fiscalForm = { ...year };
    this.showFiscalForm = true;
  }

  cancelFiscalYear() {
    this.fiscalForm = this.blankFiscalYear();
    this.showFiscalForm = false;
  }

  startPeriod() {
    this.periodForm = this.blankPeriod();
    this.periodForm.fiscalYearId = this.fiscalYears.find(year => year.isCurrent)?.fiscalYearId ?? this.fiscalYears[0]?.fiscalYearId ?? '';
    this.showPeriodForm = true;
  }

  editPeriod(period: AccountingPeriod) {
    this.periodForm = { ...period };
    this.showPeriodForm = true;
  }

  cancelPeriod() {
    this.periodForm = this.blankPeriod();
    this.showPeriodForm = false;
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.cancelFiscalYear();
    this.cancelPeriod();
    this.registerShellFilters();
    this.load();
  }

  saveFiscalYear() {
    if (!this.canSaveFiscalYear()) return;

    this.saving = true;
    this.service.saveFiscalYear({ ...this.fiscalForm, hotelId: this.hotelId }).subscribe({
      next: () => {
        this.saving = false;
        this.showFiscalForm = false;
        this.load();
      },
      error: error => {
        this.saving = false;
        this.errorMessage = readError(error);
      },
    });
  }

  savePeriod() {
    if (!this.canSavePeriod()) return;

    this.saving = true;
    this.service.saveAccountingPeriod({ ...this.periodForm, hotelId: this.hotelId }).subscribe({
      next: () => {
        this.saving = false;
        this.showPeriodForm = false;
        this.load();
      },
      error: error => {
        this.saving = false;
        this.errorMessage = readError(error);
      },
    });
  }

  lock(period: AccountingPeriod) {
    this.changePeriodStatus(period, 'lock');
  }

  reopen(period: AccountingPeriod) {
    this.changePeriodStatus(period, 'reopen');
  }

  canSaveFiscalYear() {
    return Boolean(this.hotelId && this.fiscalForm.fiscalYearCode.trim() && this.fiscalForm.fiscalYearName.trim() && this.fiscalForm.startDate && this.fiscalForm.endDate);
  }

  canSavePeriod() {
    return Boolean(this.hotelId && this.periodForm.fiscalYearId && this.periodForm.periodCode.trim() && this.periodForm.periodName.trim() && this.periodForm.startDate && this.periodForm.endDate);
  }

  fiscalYearCode(fiscalYearId: string) {
    return this.fiscalYears.find(year => year.fiscalYearId === fiscalYearId)?.fiscalYearCode ?? '--';
  }

  private changePeriodStatus(period: AccountingPeriod, action: 'lock' | 'reopen') {
    const reason = this.statusReasons[period.accountingPeriodId]?.trim();
    if (!reason) {
      this.errorMessage = 'Reason is required before changing period status.';
      return;
    }

    const request = { reason };
    const operation = action === 'lock'
      ? this.service.lockAccountingPeriod(period.accountingPeriodId, request)
      : this.service.reopenAccountingPeriod(period.accountingPeriodId, request);

    operation.subscribe({
      next: () => {
        this.statusReasons[period.accountingPeriodId] = '';
        this.load();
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
      this.fiscalPeriodsShellFilterConfig()
    );
  }

  private fiscalPeriodsShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-fiscal-periods',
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
    this.hotelId = values['hotelId'] ?? '';
    this.cancelFiscalYear();
    this.cancelPeriod();
    this.registerShellFilters();
    this.load();
  }

  private blankFiscalYear(): SaveFiscalYearRequest {
    return {
      hotelId: this.hotelId,
      fiscalYearCode: '',
      fiscalYearName: '',
      startDate: '',
      endDate: '',
      isCurrent: false,
    };
  }

  private blankPeriod(): SaveAccountingPeriodRequest {
    return {
      hotelId: this.hotelId,
      fiscalYearId: '',
      periodCode: '',
      periodName: '',
      startDate: '',
      endDate: '',
      periodStatus: 'Open',
    };
  }
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
