import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RoomApiService } from '../../../core/services/room-api.service';
import type { BuildingSelector, FloorMaster, UpsertFloorRequest } from '../../../core/models/room-setup.model';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-floor-list',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <span>Hotel <span class="room-required">*</span></span>
          <input class="amenity-input" [formControl]="form.controls.hotelId" placeholder="Hotel ID" (blur)="loadHotelData()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Search</span>
          <input class="amenity-input" #searchBox placeholder="Search floors" [value]="search" (keyup.enter)="applySearch(searchBox.value)" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch(searchBox.value)">Search</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">Add Floor</button>
        </section>
      </header>

      @if (rows.length === 0) {
        <app-amenity-empty-state title="No floors found" message="Select a hotel, add a floor, or adjust the search." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-floor-grid">
              <thead>
                <tr>
                  <th scope="col" class="col-building">Building</th>
                  <th scope="col" class="col-code">Floor Code</th>
                  <th scope="col" class="col-name">Floor Name</th>
                  <th scope="col" class="col-number">No.</th>
                  <th scope="col" class="col-order">Order</th>
                  <th scope="col" class="col-status">Status</th>
                  <th scope="col" class="col-actions">Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows; track row.id) {
                  <tr>
                    <td>{{ row.buildingName || row.buildingId }}</td>
                    <td>{{ row.floorCode }}</td>
                    <td>{{ row.floorName }}</td>
                    <td>{{ row.floorNumber || '-' }}</td>
                    <td>{{ row.displayOrder }}</td>
                    <td>{{ row.status }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action" type="button" (click)="edit(row)">Edit</button>
                      <button class="amenity-row-action warn" type="button" (click)="deactivate(row)">Deactivate</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="size" [pageSizeOptions]="[8, 20, 50, 100]" (page)="changePage($event)" />
        </section>
      }

      @if (dialogOpen) {
        <section class="amenity-modal-backdrop">
          <section class="amenity-modal">
            <h3 class="amenity-modal-title">{{ editingId ? 'Edit Floor' : 'Add Floor' }}</h3>
            <form class="amenity-dialog-form" [formGroup]="form" (ngSubmit)="save()">
              <section class="amenity-modal-body">
                <label class="amenity-field"><span>Hotel <span class="room-required">*</span></span><input class="amenity-input" formControlName="hotelId" (blur)="loadHotelData()" /></label>
                <label class="amenity-field"><span>Building <span class="room-required">*</span></span><select class="amenity-select" formControlName="buildingId"><option [ngValue]="0">Select</option>@for (building of buildings; track building.id) {<option [ngValue]="building.id">{{ building.buildingName }}</option>}</select></label>
                <label class="amenity-field"><span>Code <span class="room-required">*</span></span><input class="amenity-input" formControlName="floorCode" /></label>
                <label class="amenity-field"><span>Name <span class="room-required">*</span></span><input class="amenity-input" formControlName="floorName" /></label>
                <label class="amenity-field"><span>Floor No.</span><input class="amenity-input" type="number" formControlName="floorNumber" /></label>
                <label class="amenity-field"><span>Display Order</span><input class="amenity-input" type="number" formControlName="displayOrder" /></label>
                <label class="amenity-field"><span>Status</span><select class="amenity-select" formControlName="status"><option>Active</option><option>Inactive</option></select></label>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" (click)="closeDialog()">Cancel</button>
                <button class="amenity-primary-button" type="submit">Save</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class FloorListComponent implements OnInit {
  private readonly api = inject(RoomApiService);
  private readonly fb = inject(FormBuilder);

  readonly form = this.fb.nonNullable.group({
    hotelId: ['', Validators.required],
    buildingId: [0, Validators.min(1)],
    floorCode: ['', Validators.required],
    floorName: ['', Validators.required],
    floorNumber: [null as number | null],
    displayOrder: [0],
    status: ['Active'],
  });
  buildings: BuildingSelector[] = [];
  rows: FloorMaster[] = [];
  search = '';
  editingId: number | null = null;
  dialogOpen = false;
  page = 1;
  size = 8;
  totalCount = 0;

  ngOnInit() { this.loadHotelData(); }

  loadHotelData() {
    const hotelId = this.form.controls.hotelId.value.trim();
    if (!hotelId) return;
    this.api.listBuildings(hotelId).subscribe(result => (this.buildings = result));
    this.load();
  }

  load() {
    const hotelId = this.form.controls.hotelId.value.trim();
    if (!hotelId) return;
    this.api.listFloors(hotelId, { page: this.page, size: this.size, search: this.search, sort: 'displayOrder:asc' }).subscribe(result => {
      this.rows = result.items;
      this.totalCount = result.totalCount;
    });
  }

  applySearch(search: string) {
    this.search = search.trim();
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  openDialog() {
    this.reset(false);
    this.loadHotelData();
    this.dialogOpen = true;
  }

  closeDialog() {
    this.dialogOpen = false;
    this.reset(false);
  }

  save() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const { hotelId, ...request } = this.form.getRawValue();
    const payload: UpsertFloorRequest = request;
    const afterSave = () => { this.closeDialog(); this.loadHotelData(); };
    if (this.editingId) {
      this.api.updateFloor(hotelId, this.editingId, payload).subscribe(afterSave);
    } else {
      this.api.createFloor(hotelId, payload).subscribe(afterSave);
    }
  }

  edit(row: FloorMaster) {
    this.editingId = row.id;
    this.form.patchValue(row);
    this.loadHotelData();
    this.dialogOpen = true;
  }

  deactivate(row: FloorMaster) {
    this.api.deleteFloor(this.form.controls.hotelId.value, row.id).subscribe(() => this.load());
  }

  reset(clearHotel = true) {
    const hotelId = clearHotel ? '' : this.form.controls.hotelId.value;
    this.editingId = null;
    this.form.reset({ hotelId, buildingId: 0, floorCode: '', floorName: '', floorNumber: null, displayOrder: 0, status: 'Active' });
  }
}
