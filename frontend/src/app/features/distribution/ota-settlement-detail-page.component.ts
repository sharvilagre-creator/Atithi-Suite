import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type {
  OtaSettlementBatchDetail,
  OtaSettlementLineDetail,
} from '../../core/models/ota-settlement-finance.model';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';

@Component({
  selector: 'app-ota-settlement-detail-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="settlement-page">
      <header class="settlement-toolbar">
        <section>
          <h1>{{ batchId ? 'Settlement Batch Detail' : 'Settlement Line Detail' }}</h1>
          <p>{{ batch?.batchNumber || line?.externalReservationId || line?.externalBookingNumber || batchId || lineId }}</p>
        </section>
        <section class="toolbar-actions" *ngIf="batchId">
          <button type="button" class="button" [disabled]="busy" (click)="validateBatch()">Validate</button>
          <button type="button" class="button" [disabled]="busy" (click)="autoMatchBatch()">Auto-match</button>
          <button type="button" class="button" [disabled]="busy" (click)="markReadyBatch()">Ready</button>
          <button type="button" class="button primary" [disabled]="busy" (click)="load()">Refresh</button>
        </section>
        <section class="toolbar-actions" *ngIf="lineId">
          <label><input type="checkbox" [(ngModel)]="includeRawPayload" name="rawPayload" (change)="load()" /> Raw</label>
          <button type="button" class="button primary" [disabled]="busy" (click)="load()">Refresh</button>
        </section>
      </header>

      <ng-container *ngIf="batch">
        <section class="settlement-panel">
          <section class="metrics">
            <article><span>Gross</span><strong>{{ batch.grossAmount | number: '1.0-2' }}</strong></article>
            <article><span>Net</span><strong>{{ batch.netAmount | number: '1.0-2' }}</strong></article>
            <article><span>Bank</span><strong>{{ batch.bankMatchedAmount | number: '1.0-2' }}</strong></article>
            <article><span>Difference</span><strong>{{ batch.differenceAmount | number: '1.0-2' }}</strong></article>
            <article><span>Lines</span><strong>{{ batch.matchedLineCount }} / {{ batch.lineCount }}</strong></article>
            <article><span>Status</span><strong>{{ batch.batchStatus }}</strong></article>
            <article><span>Posting</span><strong>{{ batch.postingStatus }}</strong></article>
            <article><span>Channel</span><strong>{{ batch.channelName || batch.channelCode || batch.otaChannelId }}</strong></article>
          </section>
        </section>

        <section class="settlement-panel">
          <h2>Settlement Lines</h2>
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Line</th>
                  <th>Reservation</th>
                  <th>Guest</th>
                  <th>Net</th>
                  <th>PMS</th>
                  <th>Difference</th>
                  <th>Status</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let row of batch.lines">
                  <td>{{ row.lineNumber }}</td>
                  <td>
                    <strong>{{ row.externalReservationId || row.externalBookingNumber || '-' }}</strong>
                    <span>{{ row.bookingNumber || row.bookingId || '-' }}</span>
                  </td>
                  <td>{{ row.guestName || '-' }}</td>
                  <td>{{ row.netAmount | number: '1.0-2' }}</td>
                  <td>{{ row.pmsExpectedAmount | number: '1.0-2' }}</td>
                  <td>{{ row.differenceAmount | number: '1.0-2' }}</td>
                  <td><span class="badge" [class.warn]="row.matchStatus !== 'Matched'">{{ row.matchStatus }}</span></td>
                  <td><a [routerLink]="['/admin/distribution/ota-settlement-lines', row.lineId]">Open</a></td>
                </tr>
                <tr *ngIf="!batch.lines.length"><td colspan="8">No settlement lines found.</td></tr>
              </tbody>
            </table>
          </div>
        </section>

        <section class="split-grid">
          <section class="settlement-panel">
            <h2>Imports</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>File</th><th>Status</th><th>Lines</th><th>Errors</th></tr></thead>
                <tbody>
                  <tr *ngFor="let file of batch.importFiles">
                    <td>{{ file.fileName }}</td>
                    <td>{{ file.importStatus }}</td>
                    <td>{{ file.parsedLineCount }}</td>
                    <td>{{ file.failedLineCount }}</td>
                  </tr>
                  <tr *ngIf="!batch.importFiles.length"><td colspan="4">No import files found.</td></tr>
                </tbody>
              </table>
            </div>
          </section>

          <section class="settlement-panel">
            <h2>Bank Matches</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Reference</th><th>Date</th><th>Amount</th><th>Status</th></tr></thead>
                <tbody>
                  <tr *ngFor="let match of batch.bankMatches">
                    <td>{{ match.bankReferenceNumber }}</td>
                    <td>{{ match.bankDate }}</td>
                    <td>{{ match.bankAmount | number: '1.0-2' }}</td>
                    <td>{{ match.matchStatus }}</td>
                  </tr>
                  <tr *ngIf="!batch.bankMatches.length"><td colspan="4">No bank match recorded.</td></tr>
                </tbody>
              </table>
            </div>
          </section>
        </section>

        <section class="split-grid">
          <section class="settlement-panel">
            <h2>Accounting</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Posting Date</th><th>Status</th><th>Queue</th><th>Journal</th></tr></thead>
                <tbody>
                  <tr *ngFor="let posting of batch.accountingPostings">
                    <td>{{ posting.postingDate }}</td>
                    <td>{{ posting.postingStatus }}</td>
                    <td>{{ posting.accountingPostingQueueId || '-' }}</td>
                    <td>{{ posting.journalEntryId || '-' }}</td>
                  </tr>
                  <tr *ngIf="!batch.accountingPostings.length"><td colspan="4">No accounting posting found.</td></tr>
                </tbody>
              </table>
            </div>
          </section>

          <section class="settlement-panel">
            <h2>Status History</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Entity</th><th>Action</th><th>From</th><th>To</th></tr></thead>
                <tbody>
                  <tr *ngFor="let row of batch.statusHistory">
                    <td>{{ row.entityType }}</td>
                    <td>{{ row.action }}</td>
                    <td>{{ row.fromStatus || '-' }}</td>
                    <td>{{ row.toStatus }}</td>
                  </tr>
                  <tr *ngIf="!batch.statusHistory.length"><td colspan="4">No status history found.</td></tr>
                </tbody>
              </table>
            </div>
          </section>
        </section>
      </ng-container>

      <ng-container *ngIf="line">
        <section class="settlement-panel">
          <section class="metrics">
            <article><span>Net</span><strong>{{ line.netAmount | number: '1.0-2' }}</strong></article>
            <article><span>PMS</span><strong>{{ line.pmsExpectedAmount | number: '1.0-2' }}</strong></article>
            <article><span>Difference</span><strong>{{ line.differenceAmount | number: '1.0-2' }}</strong></article>
            <article><span>Status</span><strong>{{ line.matchStatus }}</strong></article>
            <article><span>Suggested</span><strong>{{ line.suggestedAction || '-' }}</strong></article>
          </section>
        </section>

        <section class="settlement-panel form-grid">
          <label><span>Booking ID</span><input [(ngModel)]="bookingId" name="bookingId" /></label>
          <label><span>PMS Expected</span><input type="number" [(ngModel)]="pmsExpectedAmount" name="pmsExpectedAmount" /></label>
          <label><span>Reason</span><input [(ngModel)]="reason" name="reason" /></label>
          <section class="inline-actions">
            <button type="button" class="button" (click)="match()">Match</button>
            <button type="button" class="button" (click)="acceptDifference()">Accept Difference</button>
            <button type="button" class="button" (click)="createDispute()">Dispute</button>
          </section>
        </section>

        <section class="split-grid">
          <section class="settlement-panel">
            <h2>Deductions</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Type</th><th>Label</th><th>Amount</th><th>Mapping</th></tr></thead>
                <tbody>
                  <tr *ngFor="let deduction of line.deductions">
                    <td>{{ deduction.deductionType }}</td>
                    <td>{{ deduction.deductionLabel }}</td>
                    <td>{{ deduction.amount | number: '1.0-2' }}</td>
                    <td>{{ deduction.accountMappingKey || '-' }}</td>
                  </tr>
                  <tr *ngIf="!line.deductions.length"><td colspan="4">No deductions recorded.</td></tr>
                </tbody>
              </table>
            </div>
          </section>

          <section class="settlement-panel">
            <h2>Disputes</h2>
            <div class="table-wrap">
              <table>
                <thead><tr><th>Type</th><th>Amount</th><th>Status</th><th>Ticket</th><th>Reason</th></tr></thead>
                <tbody>
                  <tr *ngFor="let dispute of line.disputes">
                    <td>{{ dispute.disputeType }}</td>
                    <td>{{ dispute.disputeAmount | number: '1.0-2' }}</td>
                    <td>{{ dispute.disputeStatus }}</td>
                    <td>{{ dispute.otaTicketReference || '-' }}</td>
                    <td>{{ dispute.reason }}</td>
                  </tr>
                  <tr *ngIf="!line.disputes.length"><td colspan="5">No disputes recorded.</td></tr>
                </tbody>
              </table>
            </div>
          </section>
        </section>

        <section class="settlement-panel" *ngIf="line.rawSourceJson">
          <h2>Raw Source</h2>
          <pre>{{ line.rawSourceJson }}</pre>
        </section>
      </ng-container>

      <p *ngIf="message" class="message">{{ message }}</p>
      <p *ngIf="error" class="message error">{{ error }}</p>
    </section>
  `,
  styles: [`
    .settlement-page { display: grid; gap: 16px; padding: 16px; color: #172033; }
    .settlement-toolbar, .settlement-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .settlement-toolbar, .toolbar-actions, .inline-actions { display: flex; align-items: end; justify-content: space-between; gap: 8px; flex-wrap: wrap; }
    h1, h2, p { margin: 0; } h1 { font-size: 22px; } h2 { font-size: 18px; }
    p, span, td, label { color: #66768a; font-size: 12px; }
    .metrics, .form-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
    .split-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 16px; }
    .metrics article { border: 1px solid #d7e1ec; border-radius: 8px; padding: 12px; display: grid; gap: 4px; min-width: 0; }
    .metrics strong { color: #172033; font-size: 20px; overflow-wrap: anywhere; }
    label { display: grid; gap: 5px; font-weight: 800; }
    input, .button, a { min-height: 34px; border: 1px solid #c6d4e2; border-radius: 6px; background: #fff; padding: 7px 10px; color: #18324a; font-weight: 800; text-decoration: none; }
    .button.primary { background: #1e6b5d; border-color: #1e6b5d; color: #fff; }
    .table-wrap { overflow-x: auto; } table { width: 100%; min-width: 720px; border-collapse: collapse; }
    th, td { border-bottom: 1px solid #e6edf4; padding: 10px; text-align: left; vertical-align: top; }
    th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    td span { display: block; }
    .badge { display: inline-flex; border-radius: 999px; background: #e7f5ef; color: #17664f; padding: 3px 8px; font-weight: 800; }
    .badge.warn { background: #fff1d8; color: #7a4a00; }
    pre { margin: 0; white-space: pre-wrap; overflow-wrap: anywhere; font-size: 12px; color: #52657c; }
    .message { color: #0f6b73; font-weight: 800; } .message.error { color: #a31919; }
    @media (max-width: 980px) { .metrics, .form-grid, .split-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 620px) { .metrics, .form-grid, .split-grid { grid-template-columns: 1fr; } }
  `],
})
export class OtaSettlementDetailPageComponent implements OnInit {
  private readonly settlements = inject(OtaSettlementFinanceService);
  private readonly route = inject(ActivatedRoute);

  batchId = '';
  lineId = '';
  batch: OtaSettlementBatchDetail | null = null;
  line: OtaSettlementLineDetail | null = null;
  includeRawPayload = false;
  bookingId = '';
  pmsExpectedAmount = 0;
  reason = '';
  busy = false;
  message = '';
  error = '';

  ngOnInit() {
    this.batchId = this.route.snapshot.paramMap.get('batchId') || '';
    this.lineId = this.route.snapshot.paramMap.get('lineId') || '';
    this.load();
  }

  load() {
    this.message = '';
    this.error = '';
    if (this.batchId) {
      this.loadBatch();
      return;
    }

    if (this.lineId) {
      this.loadLine();
    }
  }

  validateBatch() {
    this.runBatchAction(() => this.settlements.validateBatch(this.batchId), 'Batch validated.');
  }

  autoMatchBatch() {
    this.runBatchAction(() => this.settlements.autoMatch(this.batchId, { reason: 'Batch detail auto-match' }), 'Auto-match completed.');
  }

  markReadyBatch() {
    this.runBatchAction(() => this.settlements.markReady(this.batchId, { reason: 'Batch detail ready check' }), 'Batch marked ready.');
  }

  match() {
    if (!this.line || !this.bookingId || !this.reason) {
      this.error = 'Booking ID and reason are required.';
      return;
    }

    this.settlements.matchLine(this.line.lineId, {
      bookingId: this.bookingId,
      pmsExpectedAmount: Number(this.pmsExpectedAmount || 0),
      reason: this.reason,
      rowVersion: this.line.rowVersion,
    }).subscribe(this.afterLineAction('Settlement line matched.'));
  }

  acceptDifference() {
    if (!this.line || !this.reason) {
      this.error = 'Reason is required.';
      return;
    }

    this.settlements.acceptDifference(this.line.lineId, {
      acceptedDifferenceAmount: Math.abs(this.line.differenceAmount || 0),
      reason: this.reason,
      rowVersion: this.line.rowVersion,
    }).subscribe(this.afterLineAction('Difference accepted.'));
  }

  createDispute() {
    if (!this.line || !this.reason) {
      this.error = 'Reason is required.';
      return;
    }

    this.settlements.createDispute({
      lineId: this.line.lineId,
      disputeType: 'AmountMismatch',
      disputeAmount: Math.abs(this.line.differenceAmount || this.line.netAmount || 0),
      reason: this.reason,
      rowVersion: this.line.rowVersion,
    }).subscribe(this.afterLineAction('Dispute created.'));
  }

  private loadBatch() {
    this.busy = true;
    this.settlements.batch(this.batchId).subscribe({
      next: batch => {
        this.busy = false;
        this.batch = batch;
      },
      error: error => {
        this.busy = false;
        this.error = error?.error?.message || 'Settlement batch could not be loaded.';
      },
    });
  }

  private loadLine() {
    this.busy = true;
    this.settlements.line(this.lineId, this.includeRawPayload).subscribe({
      next: line => {
        this.busy = false;
        this.line = line;
        this.bookingId = line.bookingId || '';
        this.pmsExpectedAmount = line.pmsExpectedAmount || line.netAmount;
      },
      error: error => {
        this.busy = false;
        this.error = error?.error?.message || 'Settlement line could not be loaded.';
      },
    });
  }

  private runBatchAction(call: () => { subscribe: (observer: { next: (response: { message?: string }) => void; error: (error: any) => void }) => void }, fallback: string) {
    if (!this.batchId) {
      return;
    }

    this.busy = true;
    call().subscribe({
      next: response => {
        this.busy = false;
        this.message = response.message || fallback;
        this.loadBatch();
      },
      error: error => {
        this.busy = false;
        this.error = error?.error?.message || fallback;
      },
    });
  }

  private afterLineAction(fallback: string) {
    return {
      next: (response: { message?: string }) => {
        this.message = response.message || fallback;
        this.loadLine();
      },
      error: (error: any) => (this.error = error?.error?.message || fallback),
    };
  }
}
