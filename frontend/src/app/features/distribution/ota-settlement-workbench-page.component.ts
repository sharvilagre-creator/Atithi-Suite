import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { OtaSettlementLine } from '../../core/models/ota-settlement-finance.model';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';

@Component({
  selector: 'app-ota-settlement-workbench-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="settlement-page">
      <header class="settlement-toolbar">
        <section>
          <h1>OTA Settlement Workbench</h1>
          <p>Line matching, amount differences, and booking resolution.</p>
        </section>
        <section class="toolbar-actions">
          <input [(ngModel)]="batchId" name="batchId" placeholder="Batch ID" />
          <select [(ngModel)]="matchStatus" name="matchStatus">
            <option value="">All statuses</option>
            <option>Imported</option>
            <option>Matched</option>
            <option>Mismatched</option>
            <option>Unmatched</option>
            <option>Duplicate</option>
            <option>DifferenceAccepted</option>
            <option>Disputed</option>
          </select>
          <button type="button" class="button" (click)="load()">Apply</button>
          <button type="button" class="button primary" [disabled]="!batchId || busy" (click)="autoMatch()">Auto-match</button>
        </section>
      </header>

      <section class="settlement-panel">
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Reservation</th>
                <th>Guest</th>
                <th>Collect</th>
                <th>Net</th>
                <th>PMS</th>
                <th>Difference</th>
                <th>Status</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let line of lines">
                <td>
                  <strong>{{ line.externalReservationId || line.externalBookingNumber || '-' }}</strong>
                  <span>{{ line.bookingNumber || line.bookingId || '-' }}</span>
                </td>
                <td>{{ line.guestName || '-' }}</td>
                <td>{{ line.paymentCollectType || '-' }}</td>
                <td>{{ line.netAmount | number: '1.0-2' }}</td>
                <td>{{ line.pmsExpectedAmount | number: '1.0-2' }}</td>
                <td [class.negative]="line.differenceAmount">{{ line.differenceAmount | number: '1.0-2' }}</td>
                <td><span class="badge" [class.warn]="line.matchStatus !== 'Matched'">{{ line.matchStatus }}</span></td>
                <td class="row-actions">
                  <a [routerLink]="['/admin/distribution/ota-settlement-lines', line.lineId]">Open</a>
                  <button type="button" class="row-button" (click)="unmatch(line)">Unmatch</button>
                </td>
              </tr>
              <tr *ngIf="!lines.length">
                <td colspan="8">No settlement lines found.</td>
              </tr>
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
    .settlement-toolbar, .toolbar-actions, .row-actions { display: flex; align-items: end; justify-content: space-between; gap: 8px; flex-wrap: wrap; }
    h1, p { margin: 0; } h1 { font-size: 22px; } p, span, td { color: #66768a; font-size: 12px; }
    input, select, .button, .row-button, a { min-height: 34px; border: 1px solid #c6d4e2; border-radius: 6px; background: #fff; padding: 7px 10px; color: #18324a; font-weight: 800; text-decoration: none; }
    .button.primary { background: #1e6b5d; border-color: #1e6b5d; color: #fff; }
    .table-wrap { overflow-x: auto; } table { width: 100%; min-width: 980px; border-collapse: collapse; }
    th, td { border-bottom: 1px solid #e6edf4; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    td span { display: block; }
    .badge { display: inline-flex; border-radius: 999px; background: #e7f5ef; color: #17664f; padding: 3px 8px; font-weight: 800; }
    .badge.warn { background: #fff1d8; color: #7a4a00; }
    .negative { color: #a31919; font-weight: 800; }
    .message { color: #0f6b73; font-weight: 800; } .message.error { color: #a31919; }
  `],
})
export class OtaSettlementWorkbenchPageComponent implements OnInit {
  private readonly settlements = inject(OtaSettlementFinanceService);

  lines: OtaSettlementLine[] = [];
  batchId = '';
  matchStatus = '';
  busy = false;
  message = '';
  error = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.error = '';
    this.settlements.lines({ batchId: this.batchId || null, matchStatus: this.matchStatus || null, pageSize: 100 }).subscribe({
      next: result => (this.lines = result.items || []),
      error: error => (this.error = error?.error?.message || 'Settlement lines could not be loaded.'),
    });
  }

  autoMatch() {
    if (!this.batchId) {
      return;
    }

    this.busy = true;
    this.settlements.autoMatch(this.batchId, { reason: 'Workbench auto-match' }).subscribe({
      next: response => {
        this.busy = false;
        this.message = response.message || 'Auto-match completed.';
        this.load();
      },
      error: error => {
        this.busy = false;
        this.error = error?.error?.message || 'Auto-match failed.';
      },
    });
  }

  unmatch(line: OtaSettlementLine) {
    this.settlements.unmatchLine(line.lineId, { reason: 'Workbench unmatch', rowVersion: line.rowVersion }).subscribe({
      next: response => {
        this.message = response.message || 'Line unmatched.';
        this.load();
      },
      error: error => (this.error = error?.error?.message || 'Line could not be unmatched.'),
    });
  }
}
