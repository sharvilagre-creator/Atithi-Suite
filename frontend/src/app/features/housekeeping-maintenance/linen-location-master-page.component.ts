import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { LinenLocation, SaveLinenLocationRequest, SaveLinenParLevelRequest } from '../../core/models/linen-laundry.model';
import { ACTIVE_STATUSES, LinenRoutedPageBase, statusClass } from './linen-shared';

const LOCATION_TYPES = ['MainStore', 'FloorPantry', 'Room', 'HousekeepingCart', 'LaundryVendor', 'DiscardArea'] as const;

@Component({
  selector: 'app-linen-location-master-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: `
    <section class="linen-page">
      <header class="linen-heading">
        <section>
          <p>Housekeeping & Maintenance</p>
          <h1>Linen Locations</h1>
          <span>Manage stock stores, pantries, carts, rooms, vendors, and par levels</span>
        </section>
        <section class="linen-heading-actions">
          <button type="button" class="linen-button primary" (click)="load()" [disabled]="loading || !hotelId">Refresh</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="linen-alert">{{ errorMessage }}</section>
      }

      <section class="linen-workspace">
        <section class="linen-panel linen-form">
          <header><h2>Location</h2><button type="button" class="linen-button primary" (click)="saveLocation()" [disabled]="loading || !hotelId">Save</button></header>
          <section class="linen-form-grid">
            <label><span>Code</span><input [(ngModel)]="form.locationCode" /></label>
            <label><span>Name</span><input [(ngModel)]="form.locationName" /></label>
            <label><span>Type</span><select [(ngModel)]="form.locationType">@for (type of locationTypes; track type) { <option [value]="type">{{ type }}</option> }</select></label>
            <label><span>Room ID</span><input [(ngModel)]="form.roomId" /></label>
            <label><span>Floor ID</span><input type="number" [(ngModel)]="form.floorId" /></label>
            <label><span>Vendor ID</span><input [(ngModel)]="form.vendorId" /></label>
            <label><span>Status</span><select [(ngModel)]="form.status">@for (status of activeStatuses; track status) { <option [value]="status">{{ status }}</option> }</select></label>
            <label class="linen-check"><input type="checkbox" [(ngModel)]="form.isStockHolding" /> Stock holding</label>
          </section>
        </section>

        <section class="linen-panel linen-form">
          <header><h2>Par Level</h2><button type="button" class="linen-button primary" (click)="saveParLevel()" [disabled]="loading || !hotelId">Save</button></header>
          <section class="linen-form-grid">
            <label><span>Location ID</span><input [(ngModel)]="parForm.linenLocationId" /></label>
            <label><span>Item ID</span><input [(ngModel)]="parForm.linenItemId" /></label>
            <label><span>Minimum</span><input type="number" min="0" step="0.001" [(ngModel)]="parForm.minimumStockQty" /></label>
            <label><span>Maximum</span><input type="number" min="0" step="0.001" [(ngModel)]="parForm.maximumStockQty" /></label>
            <label><span>Reorder</span><input type="number" min="0" step="0.001" [(ngModel)]="parForm.reorderQty" /></label>
            <label><span>Status</span><select [(ngModel)]="parForm.status">@for (status of activeStatuses; track status) { <option [value]="status">{{ status }}</option> }</select></label>
          </section>
        </section>
      </section>

      <section class="linen-panel">
        <header>
          <h2>Locations</h2>
          <section class="linen-heading-actions">
            <label><span>Search</span><input [(ngModel)]="search" (keyup.enter)="load()" /></label>
          </section>
        </header>
        <section class="linen-table-wrap">
          <table>
            <thead><tr><th>Code</th><th>Name</th><th>Type</th><th>Room/Floor</th><th>Stock</th><th>Status</th><th></th></tr></thead>
            <tbody>
              @for (location of locations; track location.linenLocationId) {
                <tr>
                  <td><strong>{{ location.locationCode }}</strong></td>
                  <td>{{ location.locationName }}</td>
                  <td>{{ location.locationType }}</td>
                  <td>{{ location.roomId || location.floorId || '-' }}</td>
                  <td>{{ location.isStockHolding ? 'Yes' : 'No' }}</td>
                  <td><span class="linen-badge" [ngClass]="badgeClass(location.status)">{{ location.status }}</span></td>
                  <td><button type="button" class="linen-button" (click)="editLocation(location)">Edit</button></td>
                </tr>
              } @empty {
                <tr><td colspan="7" class="linen-empty">{{ loading ? 'Loading locations' : 'No locations' }}</td></tr>
              }
            </tbody>
          </table>
        </section>
      </section>
    </section>
  `,
})
export class LinenLocationMasterPageComponent extends LinenRoutedPageBase {
  activeStatuses = ACTIVE_STATUSES;
  locationTypes = LOCATION_TYPES;
  locations: LinenLocation[] = [];
  search = '';
  locationType = '';
  editingLocationId: string | null = null;
  form: SaveLinenLocationRequest = { locationCode: '', locationName: '', locationType: 'MainStore', roomId: null, floorId: null, vendorId: null, isStockHolding: true, status: 'Active' };
  parForm: SaveLinenParLevelRequest = { linenLocationId: '', linenItemId: '', minimumStockQty: 0, maximumStockQty: null, reorderQty: null, status: 'Active' };

  override load() {
    if (!this.hotelId) {
      this.locations = [];
      return;
    }
    this.setBusy(this.service.locations(this.hotelId, { search: this.search, locationType: this.locationType, pageSize: 200 }), page => {
      this.locations = page.items;
    });
  }

  saveLocation() {
    this.setBusy(this.service.saveLocation(this.hotelId, this.form, this.editingLocationId), () => {
      this.form = { locationCode: '', locationName: '', locationType: 'MainStore', roomId: null, floorId: null, vendorId: null, isStockHolding: true, status: 'Active' };
      this.editingLocationId = null;
      this.load();
    });
  }

  saveParLevel() {
    this.setBusy(this.service.saveParLevel(this.hotelId, this.parForm), () => {
      this.parForm = { linenLocationId: '', linenItemId: '', minimumStockQty: 0, maximumStockQty: null, reorderQty: null, status: 'Active' };
    });
  }

  editLocation(location: LinenLocation) {
    this.editingLocationId = location.linenLocationId;
    this.form = { locationCode: location.locationCode, locationName: location.locationName, locationType: location.locationType, roomId: location.roomId, floorId: location.floorId, vendorId: location.vendorId, isStockHolding: location.isStockHolding, status: location.status };
  }

  badgeClass(status: string | null | undefined) {
    return statusClass(status);
  }

  protected override extraShellFilterFields() {
    return [
      {
        id: 'locationType',
        label: 'Type',
        type: 'select' as const,
        options: [
          { label: 'All', value: '' },
          ...this.locationTypes.map(type => ({ label: type, value: type })),
        ],
      },
    ];
  }

  protected override extraShellFilterValues() {
    return {
      locationType: this.locationType,
    };
  }

  protected override applyExtraShellFilters(values: Record<string, string>) {
    this.locationType = values['locationType'] || '';
  }

  protected override clearData() {
    this.locations = [];
  }
}
