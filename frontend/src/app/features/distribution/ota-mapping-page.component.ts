import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import type {
  AgodaProductCandidate,
  ExpediaProductCandidate,
  GoMmtPackageCandidate,
  GoMmtRatePlanCandidate,
  GoMmtRoomCandidate,
  OtaConnection,
  OtaRatePlanMapping,
  OtaRoomTypeMapping,
} from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-mapping-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Mappings</h1>
          <p>Map OTA room type and rate plan codes to PMS records before sync or import automation.</p>
        </section>
        <label class="connection-picker">
          <span>Connection</span>
          <select [(ngModel)]="connectionId" (change)="loadMappings()">
            <option value="">Select connection</option>
            <option *ngFor="let connection of connections" [value]="connection.otaConnectionId">
              {{ connection.connectionName }} · {{ connection.channelName }}
            </option>
          </select>
        </label>
      </header>

      <section class="ota-grid">
        <section class="ota-panel">
          <section class="ota-panel-heading">
            <h2>Room Type Mappings</h2>
            <section class="ota-actions">
              <button type="button" class="ota-button" *ngIf="isAgodaConnection()" (click)="fetchAgodaProducts()">Fetch Agoda Products</button>
              <button type="button" class="ota-button" *ngIf="isExpediaConnection()" (click)="fetchExpediaProducts()">Fetch Expedia Products</button>
              <button type="button" class="ota-button" *ngIf="isGoMmtConnection()" (click)="fetchGoMmtProducts()">Fetch Go-MMT Products</button>
              <button type="button" class="ota-button" (click)="addRoomRow()">Add</button>
            </section>
          </section>
          <section class="ota-edit-table">
            <section class="ota-edit-row header">
              <span>OTA room code</span>
              <span>OTA room name</span>
              <span>Product code</span>
              <span>Product name</span>
              <span>PMS room type id</span>
              <span>Active</span>
            </section>
            <section *ngFor="let row of roomRows; let i = index" class="ota-edit-row">
              <input [(ngModel)]="row.externalRoomTypeCode" [name]="'roomCode' + i" />
              <input [(ngModel)]="row.externalRoomTypeName" [name]="'roomName' + i" />
              <input [(ngModel)]="row.externalProductCode" [name]="'roomProductCode' + i" />
              <input [(ngModel)]="row.externalProductName" [name]="'roomProductName' + i" />
              <input [(ngModel)]="row.roomTypeId" [name]="'roomTypeId' + i" />
              <input type="checkbox" [(ngModel)]="row.isActive" [name]="'roomActive' + i" />
            </section>
          </section>
          <button type="button" class="ota-button primary" [disabled]="!connectionId" (click)="saveRooms()">Save Room Mappings</button>
        </section>

        <section class="ota-panel">
          <section class="ota-panel-heading">
            <h2>Rate Plan Mappings</h2>
            <button type="button" class="ota-button" (click)="addRateRow()">Add</button>
          </section>
          <section class="ota-edit-table rate">
            <section class="ota-edit-row header">
              <span>OTA room code</span>
              <span>OTA rate code</span>
              <span>OTA rate name</span>
              <span>Product code</span>
              <span>Product name</span>
              <span>Package code</span>
              <span>Package name</span>
              <span>Meal</span>
              <span>Inclusion</span>
              <span>Linked</span>
              <span>Rule</span>
              <span>PMS rate plan id</span>
              <span>Pricing</span>
              <span>Active</span>
            </section>
            <section *ngFor="let row of rateRows; let i = index" class="ota-edit-row">
              <input [(ngModel)]="row.externalRoomTypeCode" [name]="'rateRoomCode' + i" />
              <input [(ngModel)]="row.externalRatePlanCode" [name]="'rateCode' + i" />
              <input [(ngModel)]="row.externalRatePlanName" [name]="'rateName' + i" />
              <input [(ngModel)]="row.externalProductCode" [name]="'rateProductCode' + i" />
              <input [(ngModel)]="row.externalProductName" [name]="'rateProductName' + i" />
              <input [(ngModel)]="row.externalPackageCode" [name]="'ratePackageCode' + i" />
              <input [(ngModel)]="row.externalPackageName" [name]="'ratePackageName' + i" />
              <input [(ngModel)]="row.externalMealPlanCode" [name]="'rateMealPlanCode' + i" />
              <input [(ngModel)]="row.externalInclusionCode" [name]="'rateInclusionCode' + i" />
              <input type="checkbox" [(ngModel)]="row.isLinkedRate" [name]="'rateLinked' + i" />
              <input [(ngModel)]="row.linkedRateRuleJson" [name]="'rateLinkedRule' + i" />
              <input [(ngModel)]="row.ratePlanId" [name]="'ratePlanId' + i" />
              <select [(ngModel)]="row.pricingMode" [name]="'pricingMode' + i">
                <option>SellRate</option>
                <option>NetRate</option>
                <option>LowestAvailableRate</option>
              </select>
              <input type="checkbox" [(ngModel)]="row.isActive" [name]="'rateActive' + i" />
            </section>
          </section>
          <button type="button" class="ota-button primary" [disabled]="!connectionId" (click)="saveRates()">Save Rate Mappings</button>
        </section>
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
      .ota-panel-heading {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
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
        font-size: 16px;
      }

      p {
        color: #66768a;
        font-size: 13px;
      }

      .connection-picker {
        display: grid;
        gap: 5px;
        min-width: min(360px, 100%);
        color: #52657c;
        font-size: 12px;
        font-weight: 800;
      }

      select,
      input {
        min-height: 36px;
        min-width: 0;
        border: 1px solid #bfd0df;
        border-radius: 6px;
        padding: 7px 9px;
      }

      .ota-grid {
        display: grid;
        gap: 16px;
      }

      .ota-edit-table {
        display: grid;
        gap: 8px;
        margin: 14px 0;
        overflow-x: auto;
      }

      .ota-edit-row {
        display: grid;
        grid-template-columns: minmax(130px, 1fr) minmax(150px, 1.1fr) minmax(150px, 1.1fr) minmax(160px, 1.2fr) minmax(220px, 1.5fr) 70px;
        gap: 8px;
        align-items: center;
        min-width: 980px;
      }

      .ota-edit-table.rate .ota-edit-row {
        grid-template-columns: minmax(130px, 1fr) minmax(130px, 1fr) minmax(150px, 1.1fr) minmax(150px, 1.1fr) minmax(160px, 1.2fr) minmax(130px, 1fr) minmax(160px, 1.1fr) minmax(120px, 0.9fr) minmax(120px, 0.9fr) 70px minmax(180px, 1.3fr) minmax(220px, 1.5fr) 110px 70px;
        min-width: 2060px;
      }

      .ota-edit-row.header {
        color: #52657c;
        font-size: 12px;
        font-weight: 900;
      }

      .ota-edit-row input[type='checkbox'] {
        width: 18px;
        min-height: 18px;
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

      .ota-button:disabled {
        opacity: 0.55;
        cursor: not-allowed;
      }

      .ota-actions {
        display: flex;
        gap: 8px;
        flex-wrap: wrap;
      }

      .ota-message {
        color: #0f6b73;
        font-weight: 800;
      }

      @media (max-width: 760px) {
        .ota-toolbar,
        .ota-panel-heading {
          display: grid;
        }
      }
    `,
  ],
})
export class OtaMappingPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);
  private readonly route = inject(ActivatedRoute);

  connections: OtaConnection[] = [];
  connectionId = '';
  roomRows: Array<Pick<OtaRoomTypeMapping, 'externalRoomTypeCode' | 'externalRoomTypeName' | 'externalProductCode' | 'externalProductName' | 'roomTypeId' | 'isActive'>> = [];
  rateRows: Array<
    Pick<
      OtaRatePlanMapping,
      | 'externalRoomTypeCode'
      | 'externalRatePlanCode'
      | 'externalRatePlanName'
      | 'externalProductCode'
      | 'externalProductName'
      | 'externalPackageCode'
      | 'externalPackageName'
      | 'externalMealPlanCode'
      | 'externalInclusionCode'
      | 'isLinkedRate'
      | 'linkedRateRuleJson'
      | 'ratePlanId'
      | 'pricingMode'
      | 'isActive'
    >
  > = [];
  message = '';

  ngOnInit() {
    this.ota.connections({ pageSize: 100 }).subscribe(result => {
      this.connections = result.items;
      const requestedConnectionId = this.route.snapshot.queryParamMap.get('connectionId');
      this.connectionId = this.connections.some(connection => connection.otaConnectionId === requestedConnectionId)
        ? requestedConnectionId || ''
        : this.connections[0]?.otaConnectionId || '';
      this.loadMappings();
    });
  }

  loadMappings() {
    if (!this.connectionId) {
      this.roomRows = [this.emptyRoomRow()];
      this.rateRows = [this.emptyRateRow()];
      return;
    }

    this.ota.roomMappings(this.connectionId).subscribe(rows => {
      this.roomRows = rows.length ? rows.map(row => ({ ...row })) : [this.emptyRoomRow()];
    });
    this.ota.rateMappings(this.connectionId).subscribe(rows => {
      this.rateRows = rows.length ? rows.map(row => ({ ...row })) : [this.emptyRateRow()];
    });
  }

  addRoomRow() {
    this.roomRows = [...this.roomRows, this.emptyRoomRow()];
  }

  addRateRow() {
    this.rateRows = [...this.rateRows, this.emptyRateRow()];
  }

  saveRooms() {
    this.ota
      .saveRoomMappings(this.connectionId, {
        mappings: this.roomRows.filter(row => row.externalRoomTypeCode && row.roomTypeId),
      })
      .subscribe({
        next: result => {
          this.message = result.message || 'Room mappings saved.';
          this.loadMappings();
        },
        error: error => (this.message = error?.error?.message || 'Room mappings could not be saved.'),
      });
  }

  saveRates() {
    this.ota
      .saveRateMappings(this.connectionId, {
        mappings: this.rateRows.filter(row => row.externalRatePlanCode && row.ratePlanId),
      })
      .subscribe({
        next: result => {
          this.message = result.message || 'Rate mappings saved.';
          this.loadMappings();
        },
        error: error => (this.message = error?.error?.message || 'Rate mappings could not be saved.'),
      });
  }

  fetchAgodaProducts() {
    if (!this.connectionId) return;
    this.ota.fetchAgodaProducts(this.connectionId, { refreshFromProvider: true }).subscribe({
      next: result => {
        const products = result.data?.items || [];
        this.mergeAgodaProducts(products);
        this.message = `${products.length} Agoda product(s) fetched.`;
      },
      error: error => (this.message = error?.error?.message || 'Agoda products could not be fetched.'),
    });
  }

  fetchExpediaProducts() {
    if (!this.connectionId) return;
    this.ota.fetchExpediaProducts(this.connectionId, { refreshFromProvider: true }).subscribe({
      next: result => {
        const products = result.data?.items || [];
        this.mergeExpediaProducts(products);
        this.message = `${products.length} Expedia product(s) fetched.`;
      },
      error: error => (this.message = error?.error?.message || 'Expedia products could not be fetched.'),
    });
  }

  fetchGoMmtProducts() {
    if (!this.connectionId) return;
    this.ota.fetchGoMmtProducts(this.connectionId, {
      refreshFromProvider: true,
      includeRooms: true,
      includeRatePlans: true,
      includePackages: true,
    }).subscribe({
      next: result => {
        this.mergeGoMmtProducts(result.data?.rooms || [], result.data?.ratePlans || [], result.data?.packages || []);
        const count = (result.data?.rooms.length || 0) + (result.data?.ratePlans.length || 0) + (result.data?.packages.length || 0);
        this.message = `${count} Go-MMT product candidate(s) fetched.`;
      },
      error: error => (this.message = error?.error?.message || 'Go-MMT products could not be fetched.'),
    });
  }

  isAgodaConnection() {
    return this.connections.find(connection => connection.otaConnectionId === this.connectionId)?.channelCode === 'AGODA';
  }

  isExpediaConnection() {
    return this.connections.find(connection => connection.otaConnectionId === this.connectionId)?.channelCode === 'EXPEDIA';
  }

  isGoMmtConnection() {
    return this.connections.find(connection => connection.otaConnectionId === this.connectionId)?.channelCode === 'GO_MMT';
  }

  private mergeAgodaProducts(products: AgodaProductCandidate[]) {
    products.forEach(product => {
      if (product.externalRoomTypeCode && !this.roomRows.some(row => row.externalProductCode === product.externalProductCode)) {
        this.roomRows = [
          ...this.roomRows,
          {
            externalRoomTypeCode: product.externalRoomTypeCode,
            externalRoomTypeName: product.externalProductName || '',
            externalProductCode: product.externalProductCode,
            externalProductName: product.externalProductName || '',
            roomTypeId: product.suggestedRoomTypeId || '',
            isActive: product.sellable,
          },
        ];
      }

      if (product.externalRatePlanCode && !this.rateRows.some(row => row.externalProductCode === product.externalProductCode)) {
        this.rateRows = [
          ...this.rateRows,
          {
            externalRoomTypeCode: product.externalRoomTypeCode || '',
            externalRatePlanCode: product.externalRatePlanCode,
            externalRatePlanName: product.externalProductName || '',
            externalProductCode: product.externalProductCode,
            externalProductName: product.externalProductName || '',
            externalPackageCode: '',
            externalPackageName: '',
            externalMealPlanCode: '',
            externalInclusionCode: '',
            isLinkedRate: false,
            linkedRateRuleJson: '',
            ratePlanId: product.suggestedRatePlanId || '',
            pricingMode: 'SellRate',
            isActive: product.sellable,
          },
        ];
      }
    });
  }

  private mergeExpediaProducts(products: ExpediaProductCandidate[]) {
    products.forEach(product => {
      if (product.externalRoomTypeCode && !this.roomRows.some(row => row.externalProductCode === product.externalProductCode)) {
        this.roomRows = [
          ...this.roomRows,
          {
            externalRoomTypeCode: product.externalRoomTypeCode,
            externalRoomTypeName: product.externalProductName || '',
            externalProductCode: product.externalProductCode,
            externalProductName: product.externalProductName || '',
            roomTypeId: product.suggestedRoomTypeId || '',
            isActive: product.sellable,
          },
        ];
      }

      if (product.externalRatePlanCode && !this.rateRows.some(row => row.externalProductCode === product.externalProductCode)) {
        this.rateRows = [
          ...this.rateRows,
          {
            externalRoomTypeCode: product.externalRoomTypeCode || '',
            externalRatePlanCode: product.externalRatePlanCode,
            externalRatePlanName: product.externalProductName || '',
            externalProductCode: product.externalProductCode,
            externalProductName: product.externalProductName || '',
            externalPackageCode: '',
            externalPackageName: '',
            externalMealPlanCode: '',
            externalInclusionCode: '',
            isLinkedRate: false,
            linkedRateRuleJson: '',
            ratePlanId: product.suggestedRatePlanId || '',
            pricingMode: product.rateTransmissionType || 'SellRate',
            isActive: product.sellable,
          },
        ];
      }
    });
  }

  private mergeGoMmtProducts(
    rooms: GoMmtRoomCandidate[],
    ratePlans: GoMmtRatePlanCandidate[],
    packages: GoMmtPackageCandidate[]
  ) {
    rooms.forEach(room => {
      if (!this.roomRows.some(row => row.externalRoomTypeCode === room.externalRoomTypeCode)) {
        this.roomRows = [
          ...this.roomRows,
          {
            externalRoomTypeCode: room.externalRoomTypeCode,
            externalRoomTypeName: room.externalRoomTypeName || '',
            externalProductCode: '',
            externalProductName: '',
            roomTypeId: room.suggestedRoomTypeId || '',
            isActive: room.sellable,
          },
        ];
      }
    });

    ratePlans.forEach(rate => {
      if (!this.rateRows.some(row => row.externalRatePlanCode === rate.externalRatePlanCode && !row.externalPackageCode)) {
        this.rateRows = [
          ...this.rateRows,
          {
            externalRoomTypeCode: rate.externalRoomTypeCode || '',
            externalRatePlanCode: rate.externalRatePlanCode,
            externalRatePlanName: rate.externalRatePlanName || '',
            externalProductCode: '',
            externalProductName: '',
            externalPackageCode: '',
            externalPackageName: '',
            externalMealPlanCode: '',
            externalInclusionCode: '',
            isLinkedRate: false,
            linkedRateRuleJson: '',
            ratePlanId: rate.suggestedRatePlanId || '',
            pricingMode: rate.pricingMode || 'SellRate',
            isActive: true,
          },
        ];
      }
    });

    packages.forEach(item => {
      if (!this.rateRows.some(row => row.externalPackageCode === item.externalPackageCode)) {
        this.rateRows = [
          ...this.rateRows,
          {
            externalRoomTypeCode: '',
            externalRatePlanCode: item.externalRatePlanCode || item.externalPackageCode,
            externalRatePlanName: item.externalPackageName || '',
            externalProductCode: '',
            externalProductName: '',
            externalPackageCode: item.externalPackageCode,
            externalPackageName: item.externalPackageName || '',
            externalMealPlanCode: item.externalMealPlanCode || '',
            externalInclusionCode: item.externalInclusionCode || '',
            isLinkedRate: item.linkedRate,
            linkedRateRuleJson: '',
            ratePlanId: '',
            pricingMode: 'SellRate',
            isActive: true,
          },
        ];
      }
    });
  }

  private emptyRoomRow() {
    return {
      externalRoomTypeCode: '',
      externalRoomTypeName: '',
      externalProductCode: '',
      externalProductName: '',
      roomTypeId: '',
      isActive: true,
    };
  }

  private emptyRateRow() {
    return {
      externalRoomTypeCode: '',
      externalRatePlanCode: '',
      externalRatePlanName: '',
      externalProductCode: '',
      externalProductName: '',
      externalPackageCode: '',
      externalPackageName: '',
      externalMealPlanCode: '',
      externalInclusionCode: '',
      isLinkedRate: false,
      linkedRateRuleJson: '',
      ratePlanId: '',
      pricingMode: 'SellRate',
      isActive: true,
    };
  }
}
