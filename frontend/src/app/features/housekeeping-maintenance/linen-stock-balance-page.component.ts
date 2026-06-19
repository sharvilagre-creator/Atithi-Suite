import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { LinenStockBalance, LinenStockLedger, SaveLinenDocumentRequest } from '../../core/models/linen-laundry.model';
import { LinenRoutedPageBase, emptyDocument, emptyDocumentLine, quantity, statusClass, todayInput } from './linen-shared';

@Component({
  selector: 'app-linen-stock-balance-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: `
    <section class="linen-page">
      <header class="linen-heading">
        <section>
          <p>Housekeeping & Maintenance</p>
          <h1>Linen Stock Balances</h1>
          <span>Review balances, ledger movement, and opening or corrective adjustments</span>
        </section>
        <section class="linen-heading-actions">
          <button type="button" class="linen-button primary" (click)="load()" [disabled]="loading || !hotelId">Refresh</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="linen-alert">{{ errorMessage }}</section>
      }

      <section class="linen-toolbar">
        <label><span>Search</span><input [(ngModel)]="search" (keyup.enter)="load()" /></label>
      </section>

      <section class="linen-workspace">
        <section class="linen-panel">
          <header><h2>Balances</h2></header>
          <section class="linen-table-wrap">
            <table>
              <thead><tr><th>Item</th><th>Location</th><th>Condition</th><th>On Hand</th><th>Minimum</th><th>Last Movement</th></tr></thead>
              <tbody>
                @for (row of balances; track row.linenStockBalanceId) {
                  <tr>
                    <td><strong>{{ row.itemCode }}</strong> {{ row.itemName }}</td>
                    <td>{{ row.locationName }}</td>
                    <td><span class="linen-badge" [ngClass]="badgeClass(row.conditionStatus)">{{ row.conditionStatus }}</span></td>
                    <td>{{ formatQuantity(row.quantityOnHand) }}</td>
                    <td>{{ formatQuantity(row.minimumStockQty) }}</td>
                    <td>{{ row.lastMovementOnUtc | date:'short' }}</td>
                  </tr>
                } @empty {
                  <tr><td colspan="6" class="linen-empty">{{ loading ? 'Loading balances' : 'No balances' }}</td></tr>
                }
              </tbody>
            </table>
          </section>
        </section>

        <form class="linen-panel linen-form" (ngSubmit)="saveAdjustment()">
          <header><h2>Stock Adjustment</h2><button type="submit" class="linen-button primary" [disabled]="loading || !hotelId">Save Draft</button></header>
          <section class="linen-form-grid">
            <label><span>Business Date</span><input type="date" [(ngModel)]="adjustment.businessDate" name="businessDate" /></label>
            <label><span>Type</span><select [(ngModel)]="adjustment.recordType" name="recordType"><option>OpeningStock</option><option>StockAdjustment</option><option>WriteOff</option></select></label>
            <label class="linen-wide"><span>Reason</span><input [(ngModel)]="adjustment.remarks" name="remarks" /></label>
          </section>
          <section class="linen-lines">
            <header><h3>Lines</h3><button type="button" class="linen-button" (click)="addLine()">Add Line</button></header>
            @for (line of adjustment.lines; track $index; let i = $index) {
              <section class="linen-line-row">
                <label><span>Item ID</span><input [(ngModel)]="line.linenItemId" [name]="'item' + i" /></label>
                <label><span>Location ID</span><input [(ngModel)]="line.sourceLineId" [name]="'location' + i" /></label>
                <label><span>Condition</span><select [(ngModel)]="line.conditionStatus" [name]="'condition' + i"><option>Clean</option><option>Dirty</option><option>Damaged</option><option>Lost</option><option>Discarded</option><option>UnderRepair</option></select></label>
                <label><span>Direction</span><select [(ngModel)]="line.direction" [name]="'direction' + i"><option>Increase</option><option>Decrease</option></select></label>
                <label><span>Quantity</span><input type="number" min="0" step="0.001" [(ngModel)]="line.quantity" [name]="'qty' + i" /></label>
                <label><span>Remarks</span><input [(ngModel)]="line.remarks" [name]="'remarks' + i" /></label>
                <button type="button" class="linen-icon-button" title="Remove line" (click)="removeLine(i)" [disabled]="adjustment.lines.length === 1">x</button>
              </section>
            }
          </section>
          @if (savedAdjustmentId) {
            <button type="button" class="linen-button primary" (click)="postAdjustment()" [disabled]="loading">Post Saved Adjustment</button>
          }
        </form>
      </section>

      <section class="linen-panel">
        <header><h2>Ledger</h2></header>
        <section class="linen-table-wrap">
          <table>
            <thead><tr><th>Transaction</th><th>Type</th><th>Source</th><th>Item</th><th>From</th><th>To</th><th>Qty</th><th>Posted</th></tr></thead>
            <tbody>
              @for (row of ledger; track row.linenStockTransactionLineId) {
                <tr>
                  <td><strong>{{ row.transactionNumber }}</strong></td>
                  <td>{{ row.transactionType }}</td>
                  <td>{{ row.sourceDocumentNumber }}</td>
                  <td>{{ row.itemCode }} {{ row.itemName }}</td>
                  <td>{{ row.fromLocationName || '-' }} {{ row.fromConditionStatus || '' }}</td>
                  <td>{{ row.toLocationName || '-' }} {{ row.toConditionStatus || '' }}</td>
                  <td>{{ formatQuantity(row.quantity) }}</td>
                  <td>{{ row.postedOnUtc | date:'short' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="8" class="linen-empty">{{ loading ? 'Loading ledger' : 'No ledger movement' }}</td></tr>
              }
            </tbody>
          </table>
        </section>
      </section>
    </section>
  `,
})
export class LinenStockBalancePageComponent extends LinenRoutedPageBase {
  balances: LinenStockBalance[] = [];
  ledger: LinenStockLedger[] = [];
  search = '';
  locationId = '';
  conditionStatus = '';
  lowStockOnly = false;
  savedAdjustmentId: string | null = null;
  adjustment: SaveLinenDocumentRequest = {
    ...emptyDocument('quantity'),
    businessDate: todayInput(),
    recordType: 'OpeningStock',
    remarks: 'Opening linen stock',
  };

  override ngOnInit() {
    this.lowStockOnly = this.route.snapshot.queryParamMap.get('lowStockOnly') === 'true';
    super.ngOnInit();
  }

  override load() {
    if (!this.hotelId) {
      this.balances = [];
      this.ledger = [];
      return;
    }
    this.setBusy(this.service.stockBalances(this.hotelId, { search: this.search, linenLocationId: this.locationId, conditionStatus: this.conditionStatus, lowStockOnly: this.lowStockOnly, pageSize: 200 }), page => {
      this.balances = page.items;
    });
    this.service.stockLedger(this.hotelId, { linenLocationId: this.locationId, transactionType: '', pageSize: 100 }).subscribe(page => {
      this.ledger = page.items;
    });
  }

  addLine() {
    this.adjustment.lines = [...this.adjustment.lines, emptyDocumentLine('quantity')];
  }

  removeLine(index: number) {
    this.adjustment.lines = this.adjustment.lines.filter((_, lineIndex) => lineIndex !== index);
  }

  saveAdjustment() {
    this.setBusy(this.service.saveStockAdjustment(this.hotelId, this.adjustment), response => {
      this.savedAdjustmentId = response.data.documentId;
    });
  }

  postAdjustment() {
    if (!this.savedAdjustmentId) return;
    this.setBusy(this.service.postStockAdjustment(this.hotelId, this.savedAdjustmentId, { businessDate: this.adjustment.businessDate, remarks: this.adjustment.remarks }), () => {
      this.savedAdjustmentId = null;
      this.adjustment = { ...emptyDocument('quantity'), businessDate: todayInput(), recordType: 'StockAdjustment', remarks: 'Stock adjustment' };
      this.load();
    });
  }

  formatQuantity(value: number | null | undefined) {
    return quantity(value);
  }

  badgeClass(status: string | null | undefined) {
    return statusClass(status);
  }

  protected override extraShellFilterFields() {
    return [
      {
        id: 'locationId',
        label: 'Location ID',
        type: 'text' as const,
        width: 'lg' as const,
      },
      {
        id: 'conditionStatus',
        label: 'Condition',
        type: 'select' as const,
        options: [
          { label: 'All', value: '' },
          { label: 'Clean', value: 'Clean' },
          { label: 'Dirty', value: 'Dirty' },
          { label: 'InLaundry', value: 'InLaundry' },
          { label: 'Damaged', value: 'Damaged' },
          { label: 'Lost', value: 'Lost' },
          { label: 'Discarded', value: 'Discarded' },
          { label: 'UnderRepair', value: 'UnderRepair' },
        ],
      },
      {
        id: 'lowStockOnly',
        label: 'Low stock',
        type: 'select' as const,
        options: [
          { label: 'All stock', value: '' },
          { label: 'Low stock only', value: 'true' },
        ],
      },
    ];
  }

  protected override extraShellFilterValues() {
    return {
      locationId: this.locationId,
      conditionStatus: this.conditionStatus,
      lowStockOnly: this.lowStockOnly ? 'true' : '',
    };
  }

  protected override applyExtraShellFilters(values: Record<string, string>) {
    this.locationId = values['locationId'] || '';
    this.conditionStatus = values['conditionStatus'] || '';
    this.lowStockOnly = values['lowStockOnly'] === 'true';
  }

  protected override clearData() {
    this.balances = [];
    this.ledger = [];
  }
}
