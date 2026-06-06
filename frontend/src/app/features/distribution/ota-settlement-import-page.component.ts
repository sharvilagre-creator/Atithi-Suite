import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { OtaSettlementImportResult } from '../../core/models/ota-settlement-finance.model';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';

@Component({
  selector: 'app-ota-settlement-import-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="settlement-page">
      <header class="settlement-toolbar">
        <section>
          <h1>OTA Settlement Import</h1>
          <p>Statement upload, parsed lines, and total validation.</p>
        </section>
        <button type="button" class="button primary" [disabled]="busy" (click)="import()">Import</button>
      </header>

      <section class="settlement-panel form-grid">
        <label><span>Hotel ID</span><input [(ngModel)]="hotelId" name="hotelId" /></label>
        <label><span>OTA Connection ID</span><input [(ngModel)]="otaConnectionId" name="otaConnectionId" /></label>
        <label><span>Batch Number</span><input [(ngModel)]="batchNumber" name="batchNumber" /></label>
        <label><span>Currency</span><input [(ngModel)]="currencyCode" name="currencyCode" maxlength="3" /></label>
        <label><span>Period From</span><input type="date" [(ngModel)]="settlementPeriodFrom" name="settlementPeriodFrom" /></label>
        <label><span>Period To</span><input type="date" [(ngModel)]="settlementPeriodTo" name="settlementPeriodTo" /></label>
        <label><span>Gross</span><input type="number" [(ngModel)]="grossAmount" name="grossAmount" /></label>
        <label><span>Commission</span><input type="number" [(ngModel)]="commissionAmount" name="commissionAmount" /></label>
        <label><span>Tax</span><input type="number" [(ngModel)]="taxAmount" name="taxAmount" /></label>
        <label><span>TDS</span><input type="number" [(ngModel)]="tdsAmount" name="tdsAmount" /></label>
        <label><span>Net</span><input type="number" [(ngModel)]="netAmount" name="netAmount" /></label>
        <label><span>Statement</span><input type="file" accept=".csv,text/csv,text/plain" (change)="selectFile($event)" /></label>
      </section>

      <section class="settlement-panel" *ngIf="result">
        <h2>{{ result.batch?.batchNumber || 'Import result' }}</h2>
        <section class="metrics">
          <article><span>Lines</span><strong>{{ result.validation.lineCount }}</strong></article>
          <article><span>Errors</span><strong>{{ result.validation.errorCount }}</strong></article>
          <article><span>Header Net</span><strong>{{ result.validation.headerNetAmount | number: '1.0-2' }}</strong></article>
          <article><span>Calculated Net</span><strong>{{ result.validation.calculatedNetAmount | number: '1.0-2' }}</strong></article>
        </section>
        <ul class="issues" *ngIf="result.validation.issues.length">
          <li *ngFor="let issue of result.validation.issues">
            <strong>{{ issue.code }}</strong> {{ issue.message }}
          </li>
        </ul>
      </section>

      <p *ngIf="message" class="message">{{ message }}</p>
      <p *ngIf="error" class="message error">{{ error }}</p>
    </section>
  `,
  styles: [`
    .settlement-page { display: grid; gap: 16px; padding: 16px; color: #172033; }
    .settlement-toolbar, .settlement-panel { border: 1px solid #d7e1ec; border-radius: 8px; background: #fff; padding: 16px; }
    .settlement-toolbar { display: flex; align-items: end; justify-content: space-between; gap: 12px; flex-wrap: wrap; }
    h1, h2, p { margin: 0; } h1 { font-size: 22px; } h2 { font-size: 18px; }
    p, span, li { color: #66768a; font-size: 12px; }
    .form-grid { display: grid; grid-template-columns: repeat(4, minmax(160px, 1fr)); gap: 12px; }
    label { display: grid; gap: 5px; color: #52657c; font-size: 12px; font-weight: 800; }
    input, .button { min-height: 36px; border: 1px solid #c6d4e2; border-radius: 6px; background: #fff; padding: 7px 10px; }
    .button { color: #18324a; font-weight: 800; cursor: pointer; }
    .button.primary { background: #1e6b5d; border-color: #1e6b5d; color: #fff; }
    .metrics { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; margin-top: 12px; }
    .metrics article { border: 1px solid #d7e1ec; border-radius: 8px; padding: 12px; display: grid; gap: 4px; }
    .metrics strong { color: #172033; font-size: 20px; }
    .issues { margin: 12px 0 0; padding-left: 18px; }
    .message { color: #0f6b73; font-weight: 800; } .message.error { color: #a31919; }
    @media (max-width: 900px) { .form-grid, .metrics { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 560px) { .form-grid, .metrics { grid-template-columns: 1fr; } }
  `],
})
export class OtaSettlementImportPageComponent {
  private readonly settlements = inject(OtaSettlementFinanceService);

  hotelId = '';
  otaConnectionId = '';
  batchNumber = '';
  currencyCode = 'INR';
  settlementPeriodFrom = '';
  settlementPeriodTo = '';
  grossAmount = 0;
  commissionAmount = 0;
  taxAmount = 0;
  tdsAmount = 0;
  netAmount = 0;
  file: File | null = null;
  busy = false;
  message = '';
  error = '';
  result: OtaSettlementImportResult | null = null;

  selectFile(event: Event) {
    const input = event.target as HTMLInputElement;
    this.file = input.files?.[0] || null;
  }

  import() {
    this.message = '';
    this.error = '';
    if (!this.file) {
      this.error = 'Select a settlement statement file.';
      return;
    }

    this.busy = true;
    this.settlements.importFile({
      hotelId: this.hotelId,
      otaConnectionId: this.otaConnectionId,
      batchNumber: this.batchNumber,
      currencyCode: this.currencyCode,
      settlementPeriodFrom: this.settlementPeriodFrom,
      settlementPeriodTo: this.settlementPeriodTo,
      grossAmount: Number(this.grossAmount || 0),
      commissionAmount: Number(this.commissionAmount || 0),
      taxAmount: Number(this.taxAmount || 0),
      tdsAmount: Number(this.tdsAmount || 0),
      netAmount: Number(this.netAmount || 0),
      hasHeaderRow: true,
      file: this.file,
    }).subscribe({
      next: response => {
        this.busy = false;
        this.result = response.data || null;
        this.message = response.message || 'Settlement import processed.';
      },
      error: error => {
        this.busy = false;
        this.error = error?.error?.message || 'Settlement import failed.';
      },
    });
  }
}
