import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { OtaSettlementDispute } from '../../core/models/ota-settlement-finance.model';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';

@Component({
  selector: 'app-ota-settlement-disputes-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="settlement-page">
      <header class="settlement-toolbar">
        <section>
          <h1>OTA Settlement Disputes</h1>
          <p>Open mismatches, OTA ticket references, and resolution status.</p>
        </section>
        <section class="toolbar-actions">
          <select [(ngModel)]="status" name="status" (change)="load()">
            <option value="">All statuses</option>
            <option>Open</option>
            <option>Submitted</option>
            <option>InProgress</option>
            <option>Resolved</option>
            <option>Rejected</option>
            <option>Cancelled</option>
          </select>
          <input [(ngModel)]="search" name="search" placeholder="Search" (keyup.enter)="load()" />
          <button type="button" class="button primary" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="settlement-panel">
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Type</th>
                <th>Amount</th>
                <th>Status</th>
                <th>Ticket</th>
                <th>Reason</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let dispute of disputes">
                <td>{{ dispute.disputeType }}</td>
                <td>{{ dispute.disputeAmount | number: '1.0-2' }}</td>
                <td><span class="badge" [class.warn]="dispute.disputeStatus !== 'Resolved'">{{ dispute.disputeStatus }}</span></td>
                <td><input [(ngModel)]="dispute.otaTicketReference" [name]="'ticket' + dispute.disputeId" /></td>
                <td>{{ dispute.reason }}</td>
                <td class="row-actions">
                  <button type="button" class="row-button" (click)="update(dispute, 'Submitted')">Submit</button>
                  <button type="button" class="row-button" (click)="update(dispute, 'InProgress')">Progress</button>
                  <button type="button" class="row-button" (click)="update(dispute, 'Resolved')">Resolve</button>
                  <button type="button" class="row-button danger" (click)="update(dispute, 'Rejected')">Reject</button>
                </td>
              </tr>
              <tr *ngIf="!disputes.length"><td colspan="6">No settlement disputes found.</td></tr>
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
    h1, p { margin: 0; } h1 { font-size: 22px; } p, td { color: #66768a; font-size: 12px; }
    input, select, .button, .row-button { min-height: 34px; border: 1px solid #c6d4e2; border-radius: 6px; background: #fff; padding: 7px 10px; color: #18324a; font-weight: 800; }
    .button.primary { background: #1e6b5d; border-color: #1e6b5d; color: #fff; }
    .table-wrap { overflow-x: auto; } table { width: 100%; min-width: 900px; border-collapse: collapse; }
    th, td { border-bottom: 1px solid #e6edf4; padding: 10px; text-align: left; } th { color: #52657c; font-size: 11px; text-transform: uppercase; }
    .badge { display: inline-flex; border-radius: 999px; background: #e7f5ef; color: #17664f; padding: 3px 8px; font-weight: 800; }
    .badge.warn { background: #fff1d8; color: #7a4a00; }
    .row-button.danger { color: #a31919; }
    .message { color: #0f6b73; font-weight: 800; } .message.error { color: #a31919; }
  `],
})
export class OtaSettlementDisputesPageComponent implements OnInit {
  private readonly settlements = inject(OtaSettlementFinanceService);

  disputes: OtaSettlementDispute[] = [];
  status = '';
  search = '';
  message = '';
  error = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.error = '';
    this.settlements.disputes({ disputeStatus: this.status || null, search: this.search || null, pageSize: 100 }).subscribe({
      next: result => (this.disputes = result.items || []),
      error: error => (this.error = error?.error?.message || 'Settlement disputes could not be loaded.'),
    });
  }

  update(dispute: OtaSettlementDispute, disputeStatus: string) {
    this.settlements.updateDispute(dispute.disputeId, {
      disputeStatus,
      otaTicketReference: dispute.otaTicketReference,
      resolutionNote: `${disputeStatus} from disputes page`,
      rowVersion: dispute.rowVersion,
    }).subscribe({
      next: response => {
        this.message = response.message || 'Dispute updated.';
        this.load();
      },
      error: error => (this.error = error?.error?.message || 'Dispute could not be updated.'),
    });
  }
}
