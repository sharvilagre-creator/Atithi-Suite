import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { CashierShiftSession, OpenCashierShiftRequest } from '../../../core/models/finance.model';
import { FinanceReportsService } from '../../../core/services/finance-reports.service';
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
  selector: 'app-cashier-closing-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Cashier Closing</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Shifts</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Open</span><strong>{{ openShifts }}</strong></article>
        <article class="finance-kpi"><span>Variance</span><strong>{{ money(totalVariance) }}</strong></article>
      </section>

      <header class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <form class="finance-form" (ngSubmit)="openShift()">
        <h2>Open Shift</h2>
        <label class="finance-field">
          <span>User ID</span>
          <input [(ngModel)]="openRequest.userId" name="userId" />
        </label>
        <label class="finance-field">
          <span>Outlet ID</span>
          <input [(ngModel)]="openRequest.outletId" name="outletId" />
        </label>
        <label class="finance-field">
          <span>Opening Cash</span>
          <input type="number" [(ngModel)]="openRequest.openingCashAmount" name="openingCashAmount" />
        </label>
        <label class="finance-field">
          <span>Planned Start</span>
          <input type="time" [(ngModel)]="openRequest.plannedStartLocalTime" name="plannedStartLocalTime" />
        </label>
        <label class="finance-field">
          <span>Planned End</span>
          <input type="time" [(ngModel)]="openRequest.plannedEndLocalTime" name="plannedEndLocalTime" />
        </label>
        <label class="finance-field">
          <span>Grace Minutes</span>
          <input type="number" min="0" max="1440" [(ngModel)]="openRequest.graceMinutesAfterEnd" name="graceMinutesAfterEnd" />
        </label>
        <section class="finance-actions">
          <button type="submit" class="finance-button" [disabled]="!hotelId">Open</button>
        </section>
      </form>

      <form class="finance-form" (ngSubmit)="closeShift()">
        <h2>Close Shift</h2>
        <label class="finance-field">
          <span>Shift ID</span>
          <input [(ngModel)]="selectedShiftId" name="selectedShiftId" />
        </label>
        <label class="finance-field">
          <span>Counted Cash</span>
          <input type="number" [(ngModel)]="countedCashAmount" name="countedCashAmount" />
        </label>
        <label class="finance-field">
          <span>Remarks</span>
          <input [(ngModel)]="remarks" name="remarks" />
        </label>
        <section class="finance-actions">
          <button type="submit" class="finance-button" [disabled]="!selectedShiftId">Close</button>
          <button type="button" class="finance-button secondary" (click)="approveShift()" [disabled]="!selectedShiftId">Approve</button>
        </section>
      </form>

      <section class="finance-table-wrap">
        <h2>Cashier Shifts</h2>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rows.length) {
          <p class="finance-empty">No cashier shifts found.</p>
        } @else {
          <table class="finance-table">
            <thead><tr><th>Shift</th><th>User</th><th>Planned</th><th>Due</th><th>Opening</th><th>Expected</th><th>Counted</th><th>Variance</th><th>Status</th><th></th></tr></thead>
            <tbody>
              @for (row of rows; track row.cashierShiftSessionId) {
                <tr>
                  <td>{{ row.shiftNumber }}</td>
                  <td>{{ row.userId }}</td>
                  <td>{{ plannedWindow(row) }}</td>
                  <td>{{ plannedDue(row) }}</td>
                  <td>{{ money(row.openingCashAmount) }}</td>
                  <td>{{ money(row.expectedCashAmount) }}</td>
                  <td>{{ row.countedCashAmount == null ? '--' : money(row.countedCashAmount) }}</td>
                  <td>{{ row.varianceAmount == null ? '--' : money(row.varianceAmount) }}</td>
                  <td><span class="finance-status" [class.warn]="row.shiftStatus === 'Open'" [class.bad]="row.shiftStatus === 'Overdue' || row.isOverdue" [class.neutral]="row.shiftStatus === 'Closed'">{{ row.shiftStatus }}</span></td>
                  <td><button type="button" class="finance-button secondary" (click)="select(row)">Select</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./cashier-closing-page.component.scss'],
})
export class CashierClosingPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceReportsService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  status = '';
  rows: CashierShiftSession[] = [];
  selectedShiftId = '';
  countedCashAmount = 0;
  remarks = '';
  errorMessage = '';
  openRequest: OpenCashierShiftRequest = {
    hotelId: '',
    userId: '',
    outletId: '',
    openingCashAmount: 0,
    plannedStartLocalTime: '09:00',
    plannedEndLocalTime: '18:00',
    graceMinutesAfterEnd: 30,
  };

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get openShifts() {
    return this.rows.filter(row => row.shiftStatus === 'Open' || row.shiftStatus === 'Overdue').length;
  }

  get totalVariance() {
    return this.rows.reduce((sum, row) => sum + (row.varianceAmount ?? 0), 0);
  }

  ngOnInit() {
    this.loadHotelOptions();
    this.openRequest.hotelId = this.hotelId;
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'cashier shifts');
      return;
    }

    this.service.cashierShifts({ hotelId: this.hotelId, status: this.status }).subscribe({
      next: rows => {
        this.rows = rows;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  openShift() {
    this.service.openCashierShift({ ...this.openRequest, hotelId: this.hotelId }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = readError(error),
    });
  }

  closeShift() {
    this.service.closeCashierShift(this.selectedShiftId, { countedCashAmount: this.countedCashAmount, remarks: this.remarks }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = readError(error),
    });
  }

  approveShift() {
    this.service.approveCashierShift(this.selectedShiftId, { reason: this.remarks || 'Cashier variance approved' }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = readError(error),
    });
  }

  select(row: CashierShiftSession) {
    this.selectedShiftId = row.cashierShiftSessionId;
    this.countedCashAmount = row.countedCashAmount ?? row.expectedCashAmount;
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.openRequest.hotelId = hotelId;
    this.selectedShiftId = '';
    this.registerShellFilters();
    this.load();
  }

  money(value: number) {
    return value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  plannedWindow(row: CashierShiftSession) {
    if (!row.plannedStartLocalTime || !row.plannedEndLocalTime) {
      return '--';
    }

    return `${row.plannedStartLocalTime.slice(0, 5)} - ${row.plannedEndLocalTime.slice(0, 5)}`;
  }

  plannedDue(row: CashierShiftSession) {
    if (!row.plannedEndOnUtc) {
      return '--';
    }

    const grace = row.graceMinutesAfterEnd ?? 0;
    const due = new Date(new Date(row.plannedEndOnUtc).getTime() + grace * 60_000);
    return due.toLocaleString('en-IN', { dateStyle: 'short', timeStyle: 'short' });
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
      this.cashierClosingShellFilterConfig()
    );
  }

  private cashierClosingShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-cashier-closing',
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
          id: 'status',
          label: 'Status',
          type: 'select',
          options: financeSelectOptions('All statuses', ['Open', 'Overdue', 'Closed', 'Approved']),
        },
      ],
      values: {
        hotelId: this.hotelId,
        status: this.status,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] ?? '';
    this.status = values['status'] ?? '';
    this.openRequest.hotelId = this.hotelId;
    if (this.hotelId !== previousHotelId) {
      this.selectedShiftId = '';
    }
    this.registerShellFilters();
    this.load();
  }
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
