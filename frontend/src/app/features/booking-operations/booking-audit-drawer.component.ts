import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { catchError, forkJoin, of } from 'rxjs';
import type { BookingPlannerModificationHistoryItem } from '../../core/models/booking-planner.model';
import type { BookingOperationsDetail, BookingOperationsListRow, BookingOperationsStatusHistory } from '../../core/models/booking-operations.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { TranslationService } from '../../core/services/translation.service';
import { CommonDrawerComponent } from '../../shared/components/common-drawer/common-drawer.component';

@Component({
  selector: 'app-booking-audit-drawer',
  standalone: true,
  imports: [CommonModule, CommonDrawerComponent],
  template: `
    <app-common-drawer
      [open]="!!booking"
      width="min(900px, calc(100vw - 66px))"
      [title]="t('frontOffice.bookingDetail.tab.audit', 'Audit / History')"
      [subtitle]="drawerSubtitle()"
      [showPrimaryAction]="false"
      [closeLabel]="t('frontOffice.common.close', 'Close')"
      (closed)="close.emit()"
    >
      <button drawer-actions type="button" (click)="close.emit()">{{ t('common.cancel', 'Cancel') }}</button>
      <button drawer-actions type="button" [disabled]="loading" (click)="load()">{{ t('frontOffice.common.refresh', 'Refresh') }}</button>
      <button drawer-actions type="button" [disabled]="!booking" (click)="openFullHistory.emit(booking!.bookingId)">{{ t('frontOffice.bookingList.openFullHistory', 'Open Full History') }}</button>

      @if (loading) {
        <section class="drawer-status">{{ t('frontOffice.bookingList.loadingAudit', 'Loading booking history...') }}</section>
      } @else if (errorMessage) {
        <section class="drawer-error">{{ errorMessage }}</section>
      } @else if (booking && detail) {
        <section class="audit-summary">
          <div>
            <span>{{ t('frontOffice.common.bookingNumber', 'Booking Number') }}</span>
            <strong>{{ detail.booking.bookingNumber || booking.bookingNumber }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.guest', 'Guest') }}</span>
            <strong>{{ detail.booking.primaryGuestName || booking.primaryGuestName || '--' }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.stay', 'Stay') }}</span>
            <strong>{{ detail.booking.checkInDate }} - {{ detail.booking.checkoutDate }}</strong>
          </div>
          <div>
            <span>{{ t('frontOffice.common.status', 'Status') }}</span>
            <strong>{{ label(detail.booking.bookingStatus) }}</strong>
          </div>
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('frontOffice.bookingDetail.tab.audit', 'Audit / History') }}</h3>
            <span>{{ statusHistoryCount() }}</span>
          </header>
          @if (detail.statusHistory.length) {
            <div class="audit-table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{{ t('frontOffice.bookingDetail.oldStatus', 'Old Status') }}</th>
                    <th>{{ t('frontOffice.bookingDetail.newStatus', 'New Status') }}</th>
                    <th>{{ t('frontOffice.roomMove.reason', 'Reason') }}</th>
                    <th>{{ t('frontOffice.bookingDetail.changedBy', 'Changed By') }}</th>
                    <th>{{ t('frontOffice.bookingDetail.changedOn', 'Changed On') }}</th>
                    <th>{{ t('frontOffice.bookingDetail.sourceAction', 'Source Action') }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (history of detail.statusHistory; track history.id) {
                    <tr>
                      <td>{{ history.oldStatus || '--' }}</td>
                      <td>{{ history.newStatus }}</td>
                      <td>{{ history.reason || history.remarks || '--' }}</td>
                      <td>{{ history.changedBy || '--' }}</td>
                      <td>{{ formatDateTime(history.changedOnUtc) }}</td>
                      <td>{{ history.sourceAction || '--' }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          } @else {
            <section class="empty-audit">
              <strong>{{ t('frontOffice.bookingEdit.noHistory', 'No status history recorded yet.') }}</strong>
            </section>
          }
        </section>

        <section class="drawer-section">
          <header>
            <h3>{{ t('frontOffice.bookingDetail.plannerAuditTrail', 'Planner Audit Trail') }}</h3>
            <span>{{ plannerHistoryCount() }}</span>
          </header>
          @if (plannerHistoryError) {
            <section class="drawer-warning">{{ plannerHistoryError }}</section>
          } @else if (plannerHistory.length) {
            <ol class="audit-list">
              @for (item of plannerHistory; track item.id) {
                <li>
                  <div class="audit-row-head">
                    <div>
                      <strong>{{ label(item.actionType) }}</strong>
                      <span>{{ formatDateTime(item.modifiedOnUtc) }}</span>
                    </div>
                    @if (item.modifiedByName) {
                      <em>{{ t('frontOffice.bookingDetail.by', 'by') }} {{ item.modifiedByName }}</em>
                    }
                  </div>
                  <p>{{ bookingHistorySummary(item) }}</p>
                  <small>{{ item.reason || t('frontOffice.bookingPlanner.noReasonRecorded', 'No reason recorded') }}</small>
                </li>
              }
            </ol>
          } @else {
            <section class="empty-audit">
              <strong>{{ t('frontOffice.bookingDetail.noAuditTitle', 'No planner modifications yet') }}</strong>
              <span>{{ t('frontOffice.bookingDetail.noAuditText', 'Resize, drag move, split, and merge actions will appear here after they are applied from the planner.') }}</span>
            </section>
          }
        </section>
      }
    </app-common-drawer>
  `,
  styles: [`
    :host {
      color: #111;
      font: 12px Arial, Helvetica, sans-serif;
      letter-spacing: 0;
    }

    .drawer-status,
    .drawer-error,
    .drawer-warning {
      border: 1px solid #d7e0e7;
      background: #fff;
      padding: 10px;
      font-weight: 700;
    }

    .drawer-error {
      border-color: #efb7b7;
      background: #fff3f3;
      color: #a00000;
    }

    .drawer-warning {
      border-color: #f1d399;
      background: #fff9ea;
      color: #8a5a00;
    }

    .audit-summary {
      display: grid;
      grid-template-columns: repeat(4, minmax(0, 1fr));
      gap: 8px;
      margin-bottom: 10px;
    }

    .audit-summary div,
    .drawer-section,
    .empty-audit,
    .audit-list li {
      border: 1px solid #c9d5de;
      background: #fff;
    }

    .audit-summary div {
      display: grid;
      gap: 4px;
      min-height: 48px;
      padding: 8px;
    }

    .audit-summary span,
    .drawer-section header span,
    .audit-row-head span,
    .audit-row-head em,
    .audit-list small {
      color: #5d6b7d;
      font-size: 11px;
      font-weight: 700;
    }

    .audit-summary strong {
      overflow: hidden;
      color: #0f2c45;
      font-size: 13px;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .drawer-section {
      display: grid;
      gap: 8px;
      margin-top: 10px;
      padding: 10px;
    }

    .drawer-section header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      border-bottom: 1px solid #e0e7ed;
      padding-bottom: 7px;
    }

    .drawer-section h3 {
      margin: 0;
      color: #0f2c45;
      font-size: 14px;
      font-weight: 800;
    }

    .audit-table-wrap {
      max-height: 260px;
      overflow: auto;
      border: 1px solid #c7d0d8;
      background: #fff;
    }

    table {
      width: 100%;
      border-collapse: collapse;
      table-layout: fixed;
      font-size: 11px;
    }

    th,
    td {
      height: 32px;
      padding: 0 8px;
      overflow: hidden;
      border-right: 1px solid #d3d9df;
      border-bottom: 1px solid #d3d9df;
      text-align: left;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    th {
      background: #f7f7f7;
      color: #111;
      font-weight: 800;
    }

    tbody tr:nth-child(even) {
      background: #f3f3f3;
    }

    .audit-list {
      display: grid;
      gap: 8px;
      margin: 0;
      padding: 0;
      list-style: none;
    }

    .audit-list li {
      padding: 9px;
    }

    .audit-row-head {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 10px;
    }

    .audit-row-head div {
      display: grid;
      gap: 2px;
    }

    .audit-row-head strong {
      color: #0f2c45;
      font-size: 13px;
    }

    .audit-list p {
      margin: 7px 0 5px;
      color: #111;
      font-weight: 700;
    }

    .empty-audit {
      display: grid;
      gap: 4px;
      padding: 10px;
      color: #5d6b7d;
    }

    .empty-audit strong {
      color: #0f2c45;
    }

    @media (max-width: 900px) {
      .audit-summary {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
    }

    @media (max-width: 620px) {
      .audit-summary {
        grid-template-columns: 1fr;
      }
    }
  `],
})
export class BookingAuditDrawerComponent implements OnChanges {
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly translations = inject(TranslationService);
  private loadRequestId = 0;

  @Input() booking: BookingOperationsListRow | null = null;

  @Output() close = new EventEmitter<void>();
  @Output() openFullHistory = new EventEmitter<string>();

  detail: BookingOperationsDetail | null = null;
  plannerHistory: BookingPlannerModificationHistoryItem[] = [];
  loading = false;
  errorMessage = '';
  plannerHistoryError = '';

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['booking']) {
      if (this.booking) {
        this.resetState();
        this.load();
      } else {
        this.resetState();
      }
    }
  }

  load(): void {
    if (!this.booking) return;

    const booking = this.booking;
    const requestId = ++this.loadRequestId;
    this.loading = true;
    this.errorMessage = '';
    this.plannerHistoryError = '';

    forkJoin({
      detail: this.bookingApi.detail(booking.bookingId),
      plannerHistory: this.bookingApi.modificationHistory(booking.bookingId, booking.hotelId).pipe(
        catchError(error => {
          this.plannerHistoryError = apiMessage(error, this.t('frontOffice.bookingDetail.auditLoadFailed', 'Unable to load booking modification history.'));
          return of([] as BookingPlannerModificationHistoryItem[]);
        })
      ),
    }).subscribe({
      next: result => {
        if (requestId !== this.loadRequestId) return;
        this.detail = result.detail;
        this.plannerHistory = result.plannerHistory;
        this.loading = false;
      },
      error: error => {
        if (requestId !== this.loadRequestId) return;
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingDetail.loadFailed', 'Unable to load booking.'));
        this.loading = false;
      },
    });
  }

  drawerSubtitle(): string {
    if (!this.booking) return '';
    return `${this.booking.bookingNumber} | ${this.booking.primaryGuestName || '--'} | ${this.booking.checkInDate}`;
  }

  statusHistoryCount(): string {
    const count = this.detail?.statusHistory.length ?? 0;
    return count === 1 ? this.t('frontOffice.bookingList.oneStatusEvent', '1 event') : `${count} ${this.t('frontOffice.bookingList.events', 'events')}`;
  }

  plannerHistoryCount(): string {
    const count = this.plannerHistory.length;
    return count === 1 ? this.t('frontOffice.bookingList.onePlannerEvent', '1 planner event') : `${count} ${this.t('frontOffice.bookingList.plannerEvents', 'planner events')}`;
  }

  bookingHistorySummary(item: BookingPlannerModificationHistoryItem): string {
    const oldValue = parseHistoryJson(item.oldValueJson);
    const newValue = parseHistoryJson(item.newValueJson);
    const parts: string[] = [];
    const oldDates = historyDateRange(oldValue);
    const newDates = historyDateRange(newValue);
    if (oldDates || newDates) {
      parts.push(`${oldDates || '--'} to ${newDates || '--'}`);
    }

    const oldRoom = historyString(oldValue, 'roomNumber') || historyString(oldValue, 'roomId');
    const newRoom = historyString(newValue, 'roomNumber') || historyString(newValue, 'roomId');
    if (oldRoom || newRoom) {
      parts.push(`${this.t('frontOffice.common.room', 'Room')}: ${oldRoom || '--'} to ${newRoom || '--'}`);
    }

    const oldAmount = historyNumber(oldValue, 'grandTotalAmount');
    const newAmount = historyNumber(newValue, 'grandTotalAmount');
    if (oldAmount !== null || newAmount !== null) {
      parts.push(`${oldAmount === null ? '--' : this.money(oldAmount)} to ${newAmount === null ? '--' : this.money(newAmount)}`);
    }

    const paymentStatus = historyString(newValue, 'paymentStatus');
    if (paymentStatus) {
      parts.push(`${this.t('payment.status', 'Payment Status')}: ${this.label(paymentStatus)}`);
    }

    return parts.join(' | ') || this.t('frontOffice.bookingPlanner.changeDetailsRecorded', 'Change details recorded.');
  }

  formatDateTime(value: string | null | undefined): string {
    if (!value) return '--';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return value;
    return date.toLocaleString('en-IN', {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  }

  label(value?: string | null): string {
    if (!value) return '--';
    return this.t(`status.booking.${enumKey(value)}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  money(value: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: this.detail?.booking.currencyCode || 'INR' }).format(value);
  }

  t(key: string, fallback: string): string {
    return this.translations.translateOrDefault(key, fallback);
  }

  private resetState(): void {
    this.loadRequestId++;
    this.detail = null;
    this.plannerHistory = [];
    this.loading = false;
    this.errorMessage = '';
    this.plannerHistoryError = '';
  }
}

function apiMessage(error: unknown, fallback: string): string {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}

function enumKey(value: string): string {
  return value
    .replace(/([a-z])([A-Z])/g, '$1 $2')
    .replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase())
    .replace(/^./, char => char.toLowerCase());
}

function parseHistoryJson(value: unknown): Record<string, unknown> | null {
  if (!value) return null;
  if (typeof value === 'object' && !Array.isArray(value)) return value as Record<string, unknown>;
  if (typeof value !== 'string') return null;

  try {
    const parsed = JSON.parse(value);
    return parsed && typeof parsed === 'object' && !Array.isArray(parsed) ? parsed as Record<string, unknown> : null;
  } catch {
    return null;
  }
}

function historyDateRange(value: Record<string, unknown> | null): string {
  const checkInDate = historyString(value, 'checkInDate') || historyString(value, 'fromDate');
  const checkoutDate = historyString(value, 'checkoutDate') || historyString(value, 'toDate');
  return checkInDate && checkoutDate ? `${formatDisplayDate(checkInDate)} - ${formatDisplayDate(checkoutDate)}` : '';
}

function historyString(value: Record<string, unknown> | null, key: string): string {
  const raw = value?.[key];
  return typeof raw === 'string' ? raw : '';
}

function historyNumber(value: Record<string, unknown> | null, key: string): number | null {
  const raw = value?.[key];
  if (typeof raw === 'number') return raw;
  if (typeof raw === 'string' && raw.trim()) {
    const parsed = Number(raw);
    return Number.isFinite(parsed) ? parsed : null;
  }

  return null;
}

function formatDisplayDate(value: string): string {
  const date = new Date(`${value}T00:00:00`);
  if (Number.isNaN(date.getTime())) return value;
  return date.toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
}
