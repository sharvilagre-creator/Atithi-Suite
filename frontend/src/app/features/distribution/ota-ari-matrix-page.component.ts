import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { OtaAriMatrixRow, OtaConnection } from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-ari-matrix-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA ARI Matrix</h1>
          <p>Compare PMS inventory and rate state with the last successful ARI push.</p>
        </section>
        <button type="button" class="ota-button" (click)="load()">Refresh</button>
      </header>

      <section class="ota-panel">
        <section class="ota-filters">
          <label>
            <span>Provider</span>
            <select [(ngModel)]="channelFilter" (change)="selectProvider()">
              <option value="">All</option>
              <option value="EXPEDIA">Expedia</option>
              <option value="AGODA">Agoda</option>
              <option value="BOOKING">Booking.com</option>
            </select>
          </label>
          <label>
            <span>Connection</span>
            <select [(ngModel)]="connectionId" (change)="selectConnection()">
              <option value="">Select connection</option>
              <option *ngFor="let connection of filteredConnections" [value]="connection.otaConnectionId">
                {{ connection.connectionName }}
              </option>
            </select>
          </label>
          <label>
            <span>From date</span>
            <input type="date" [(ngModel)]="fromDate" />
          </label>
          <label>
            <span>To date</span>
            <input type="date" [(ngModel)]="toDate" />
          </label>
          <label class="ota-check">
            <input type="checkbox" [(ngModel)]="mismatchOnly" />
            <span>Mismatch only</span>
          </label>
          <button type="button" class="ota-button primary" [disabled]="!connectionId" (click)="load()">Apply</button>
          <button type="button" class="ota-button" [disabled]="!connectionId" (click)="reconcile()">Queue Reconciliation</button>
        </section>
        <p class="ota-provider-note" *ngIf="selectedConnection">
          <span class="ota-badge" [class.expedia]="selectedConnection.channelCode === 'EXPEDIA'">{{ selectedConnection.channelCode }}</span>
          {{ selectedConnection.externalHotelCode }} / {{ selectedConnection.environment }}
        </p>
      </section>

      <section class="ota-panel">
        <h2>Matrix</h2>
        <section class="ota-table-wrap">
          <table class="ota-table">
            <thead>
              <tr>
                <th>Date</th>
                <th>Room</th>
                <th>Rate Plan</th>
                <th>PMS Rooms</th>
                <th>Last Pushed Rooms</th>
                <th>PMS Rate</th>
                <th>Last Pushed Rate</th>
                <th>Stop Sell</th>
                <th>Last Sync</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let row of rows" [class.mismatch]="row.hasMismatch">
                <td>{{ row.date }}</td>
                <td>{{ row.roomTypeName }}</td>
                <td>{{ row.ratePlanName || '-' }}</td>
                <td>{{ value(row.pmsRoomsToSell) }}</td>
                <td>{{ value(row.lastPushedRoomsToSell) }}</td>
                <td>{{ money(row.pmsRateAmount) }}</td>
                <td>{{ money(row.lastPushedRateAmount) }}</td>
                <td>{{ bool(row.stopSell) }} / {{ bool(row.lastPushedStopSell) }}</td>
                <td>{{ row.lastSyncTimeUtc ? (row.lastSyncTimeUtc | date: 'short') : 'No push' }}</td>
                <td><span class="ota-badge" [class.warn]="row.hasMismatch">{{ row.hasMismatch ? 'Mismatch' : row.lastSyncStatus || 'Aligned' }}</span></td>
              </tr>
            </tbody>
          </table>
        </section>
        <p *ngIf="rows.length === 0" class="ota-empty">No matrix rows found for the selected range.</p>
      </section>

      <p *ngIf="message" class="ota-message">{{ message }}</p>
    </section>
  `,
  styles: [
    `
      .ota-page {
        display: grid;
        gap: 16px;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-panel {
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fff;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-filters {
        display: flex;
        align-items: end;
        justify-content: space-between;
        gap: 12px;
        flex-wrap: wrap;
      }

      h1,
      h2,
      p {
        margin: 0;
      }

      h1 {
        font-size: 22px;
      }

      h2 {
        margin-bottom: 12px;
        font-size: 16px;
      }

      p {
        color: #66768a;
        font-size: 13px;
      }

      label {
        display: grid;
        gap: 5px;
        min-width: 180px;
        color: #52657c;
        font-size: 12px;
        font-weight: 800;
      }

      input,
      select {
        min-height: 36px;
        border: 1px solid #bfd0df;
        border-radius: 6px;
        padding: 7px 9px;
      }

      .ota-check {
        display: flex;
        min-width: 150px;
        align-items: center;
        gap: 8px;
      }

      .ota-check input {
        width: 16px;
        min-height: 16px;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      .ota-table {
        width: 100%;
        min-width: 980px;
        border-collapse: collapse;
      }

      th,
      td {
        border-bottom: 1px solid #e3ebf3;
        padding: 10px;
        text-align: left;
        vertical-align: top;
      }

      th {
        color: #52657c;
        font-size: 12px;
        text-transform: uppercase;
      }

      tr.mismatch td {
        background: #fff8f2;
      }

      .ota-badge {
        display: inline-flex;
        min-height: 24px;
        align-items: center;
        border: 1px solid #b7d8de;
        background: #f2fbfc;
        color: #0f6b73;
        padding: 2px 8px;
        font-weight: 900;
      }

      .ota-badge.warn {
        border-color: #efc07a;
        background: #fff8e8;
        color: #916111;
      }

      .ota-badge.expedia {
        border-color: #7cb8d7;
        background: #eff8ff;
        color: #174f70;
      }

      .ota-provider-note {
        display: flex;
        align-items: center;
        gap: 8px;
        margin-top: 12px;
        font-weight: 800;
      }

      .ota-button {
        min-height: 34px;
        border: 1px solid #b9c9da;
        border-radius: 6px;
        background: #fff;
        color: #18324a;
        font-weight: 800;
        padding: 7px 11px;
        cursor: pointer;
      }

      .ota-button.primary {
        border-color: #0f6b73;
        background: #0f6b73;
        color: #fff;
      }

      .ota-message {
        color: #0f6b73;
        font-weight: 800;
      }

      .ota-empty {
        margin-top: 12px;
      }

      @media (max-width: 720px) {
        .ota-toolbar,
        .ota-filters {
          display: grid;
          justify-content: stretch;
        }
      }
    `,
  ],
})
export class OtaAriMatrixPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  connections: OtaConnection[] = [];
  rows: OtaAriMatrixRow[] = [];
  channelFilter = '';
  connectionId = '';
  hotelId = '';
  fromDate = new Date().toISOString().slice(0, 10);
  toDate = new Date(Date.now() + 14 * 86400000).toISOString().slice(0, 10);
  mismatchOnly = false;
  message = '';

  ngOnInit() {
    this.ota.connections({ pageSize: 100, status: 'Active' }).subscribe(result => {
      this.connections = result.items;
      if (result.items[0]) {
        this.connectionId = result.items[0].otaConnectionId;
        this.hotelId = result.items[0].hotelId;
        this.load();
      }
    });
  }

  get filteredConnections() {
    const filter = this.channelFilter.toUpperCase();
    if (!filter) return this.connections;
    return this.connections.filter(connection => connection.channelCode === filter || connection.channelName?.toUpperCase().includes(filter));
  }

  get selectedConnection() {
    return this.connections.find(connection => connection.otaConnectionId === this.connectionId) || null;
  }

  selectProvider() {
    if (!this.filteredConnections.some(connection => connection.otaConnectionId === this.connectionId)) {
      const first = this.filteredConnections[0];
      this.connectionId = first?.otaConnectionId || '';
      this.hotelId = first?.hotelId || '';
      this.rows = [];
    }
    if (this.connectionId) this.load();
  }

  selectConnection() {
    const selected = this.connections.find(connection => connection.otaConnectionId === this.connectionId);
    this.hotelId = selected?.hotelId || '';
    if (this.connectionId) this.load();
  }

  load() {
    if (!this.connectionId || !this.hotelId) return;
    this.ota
      .ariMatrix({
        connectionId: this.connectionId,
        hotelId: this.hotelId,
        fromDate: this.fromDate,
        toDate: this.toDate,
        mismatchOnly: this.mismatchOnly,
      })
      .subscribe({
        next: rows => (this.rows = rows),
        error: error => (this.message = error?.error?.message || 'ARI matrix could not be loaded.'),
      });
  }

  reconcile() {
    if (!this.connectionId || !this.hotelId) return;
    this.ota
      .createAriReconciliationRun({
        connectionId: this.connectionId,
        hotelId: this.hotelId,
        fromDate: this.fromDate,
        toDate: this.toDate,
        mismatchOnly: this.mismatchOnly,
        autoQueueFixes: false,
      })
      .subscribe({
        next: result => (this.message = result.message || 'Reconciliation queued.'),
        error: error => (this.message = error?.error?.message || 'Reconciliation could not be queued.'),
      });
  }

  value(value: number | null | undefined) {
    return value === null || value === undefined ? '-' : `${value}`;
  }

  money(value: number | null | undefined) {
    return value === null || value === undefined ? '-' : value.toLocaleString('en-IN', { style: 'currency', currency: 'INR' });
  }

  bool(value: boolean | null | undefined) {
    return value === null || value === undefined ? '-' : value ? 'Yes' : 'No';
  }
}
