import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { OtaSettlementBatch } from '../../core/models/ota-settlement-finance.model';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';

@Component({
  selector: 'app-ota-settlement-bank-match-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="settlement-page">
      <header class="settlement-toolbar">
        <section>
          <h1>OTA Settlement Bank Match</h1>
          <p>Bank reference matching, posting readiness, accounting, and close.</p>
        </section>
        <button type="button" class="button primary" (click)="load()">Refresh</button>
      </header>

      <section class="settlement-panel filters">
        <label><span>Batch ID</span><input [(ngModel)]="batchId" name="batchId" /></label>
        <label><span>Ledger Entry ID</span><input [(ngModel)]="cashBankLedgerEntryId" name="cashBankLedgerEntryId" /></label>
        <label><span>Bank Date</span><input type="date" [(ngModel)]="bankDate" name="bankDate" /></label>
        <label><span>Bank Amount</span><input type="number" [(ngModel)]="bankAmount" name="bankAmount" /></label>
        <label><span>Bank Reference</span><input [(ngModel)]="bankReferenceNumber" name="bankReferenceNumber" /></label>
        <label><span>Posting Date</span><input type="date" [(ngModel)]="postingDate" name="postingDate" /></label>
      </section>

      <section class="settlement-panel action-bar">
        <button type="button" class="button" [disabled]="!batchId" (click)="bankMatch(false)">Bank Match</button>
        <button type="button" class="button" [disabled]="!batchId" (click)="bankMatch(true)">Manual Difference</button>
        <button type="button" class="button" [disabled]="!batchId" (click)="markReady()">Mark Ready</button>
        <button type="button" class="button" [disabled]="!batchId" (click)="postAccounting()">Post Accounting</button>
        <button type="button" class="button danger" [disabled]="!batchId" (click)="close()">Close</button>
      </section>

      <section class="settlement-panel">
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Batch</th>
                <th>Status</th>
                <th>Posting</th>
                <th>Net</th>
                <th>Bank</th>
                <th>Difference</th>
                <th>Lines</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of batches" (click)="select(row)">
                <td>
                  <strong>{{ row.batchNumber }}</strong>
                  <span>{{ row.channelName || row.channelCode || row.otaChannelId }}</span>
                </td>
                <td>{{ row.batchStatus }}</td>
                <td>{{ row.postingStatus }}</td>
                <td>{{ row.netAmount | number: '1.0-2' }}</td>
                <td>{{ row.bankMatchedAmount | number: '1.0-2' }}</td>
                <td>{{ row.differenceAmount | number: '1.0-2' }}</td>
                <td>{{ row.matchedLineCount }} / {{ row.lineCount }}</td>
              </tr>
              <tr *ngIf="!batches.length"><td colspan="7">No settlement batches found.</td></tr>
            </tbody>
          </table>
        </div>
      </section>

      <p *ngIf="message" class="message">{{ message }}</p>
      <p *ngIf="error" class="message error">{{ error }}</p>
    </section>
  `,
  styles: [`
    .settlement-page { display: grid; gap: 16px; padding: 16px; color: #172033; }
    .settlement-toolbar, .settlement-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .settlement-toolbar, .action-bar { display: flex; align-items: end; justify-content: space-between; gap: 8px; flex-wrap: wrap; }
    h1, p { margin: 0; } h1 { font-size: 22px; } p, span, td, label { color: #66768a; font-size: 12px; }
    .filters { display: grid; grid-template-columns: repeat(6, minmax(140px, 1fr)); gap: 12px; }
    label { display: grid; gap: 5px; font-weight: 800; }
    input, .button { min-height: 34px; border: 1px solid #c6d4e2; border-radius: 6px; background: #fff; padding: 7px 10px; color: #18324a; font-weight: 800; }
    .button.primary { background: #1e6b5d; border-color: #1e6b5d; color: #fff; }
    .button.danger { color: #a31919; }
    .table-wrap { overflow-x: auto; } table { width: 100%; min-width: 820px; border-collapse: collapse; }
    th, td { border-bottom: 1px solid #e6edf4; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    tr { cursor: pointer; } td span { display: block; }
    .message { color: #0f6b73; font-weight: 800; } .message.error { color: #a31919; }
    @media (max-width: 900px) { .filters { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 560px) { .filters { grid-template-columns: 1fr; } }
  `],
})
export class OtaSettlementBankMatchPageComponent implements OnInit {
  private readonly settlements = inject(OtaSettlementFinanceService);

  batches: OtaSettlementBatch[] = [];
  batchId = '';
  cashBankLedgerEntryId = '';
  selectedNetAmount = 0;
  bankDate = '';
  bankAmount = 0;
  bankReferenceNumber = '';
  postingDate = '';
  message = '';
  error = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.error = '';
    this.settlements.batches({ status: '', pageSize: 100 }).subscribe({
      next: result => (this.batches = result.items || []),
      error: error => (this.error = error?.error?.message || 'Settlement batches could not be loaded.'),
    });
  }

  select(row: OtaSettlementBatch) {
    this.batchId = row.batchId;
    this.selectedNetAmount = row.netAmount;
    this.bankAmount = row.bankMatchedAmount || row.netAmount;
    this.postingDate = row.settlementDate || row.settlementPeriodTo;
  }

  bankMatch(manual: boolean) {
    if (!this.batchId) {
      return;
    }

    const request = {
      bankDate: this.bankDate || this.postingDate,
      bankAmount: Number(this.bankAmount || 0),
      bankReferenceNumber: this.bankReferenceNumber,
      cashBankLedgerEntryId: this.cashBankLedgerEntryId || null,
      reason: manual ? 'Manual bank difference accepted' : 'Bank reference matched',
      differenceAmount: Number(this.selectedNetAmount || 0) - Number(this.bankAmount || 0),
    };
    const call = manual
      ? this.settlements.manualBankMatch(this.batchId, request)
      : this.settlements.bankMatch(this.batchId, request);
    call.subscribe(this.afterAction(manual ? 'Manual bank match recorded.' : 'Bank match recorded.'));
  }

  markReady() {
    this.settlements.markReady(this.batchId, { reason: 'Ready for settlement posting' }).subscribe(this.afterAction('Batch marked ready.'));
  }

  postAccounting() {
    this.settlements.postAccounting(this.batchId, {
      postingDate: this.postingDate || this.bankDate,
      processNow: true,
      reason: 'Settlement accounting post',
    }).subscribe(this.afterAction('Settlement accounting queued.'));
  }

  close() {
    this.settlements.closeBatch(this.batchId, { reason: 'Settlement completed' }).subscribe(this.afterAction('Settlement batch closed.'));
  }

  private afterAction(fallback: string) {
    return {
      next: (response: { message?: string }) => {
        this.message = response.message || fallback;
        this.load();
      },
      error: (error: any) => (this.error = error?.error?.message || fallback),
    };
  }
}
