import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RoomApiService } from '../../../core/services/room-api.service';
import type { RoomTypeMaster, UpsertRoomTypeMasterRequest } from '../../../core/models/room-setup.model';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-room-type-list',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <span>Hotel <span class="room-required">*</span></span>
          <input class="amenity-input" [formControl]="form.controls.hotelId" placeholder="Hotel ID" (blur)="load()" />
        </label>
        <label class="amenity-toolbar-field">
          <span>Search</span>
          <input class="amenity-input" #searchBox placeholder="Search room types" [value]="search" (keyup.enter)="applySearch(searchBox.value)" />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="applySearch(searchBox.value)">Search</button>
          <button class="amenity-primary-button" type="button" (click)="openDialog()">Add Room Type</button>
        </section>
      </header>

      @if (rows.length === 0) {
        <app-amenity-empty-state title="No room types found" message="Select a hotel, add a room type, or adjust the search." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid room-type-grid">
              <thead>
                <tr>
                  <th scope="col" class="col-code">Code</th>
                  <th scope="col" class="col-name">Name</th>
                  <th scope="col" class="col-occupancy">Occupancy</th>
                  <th scope="col" class="col-rate">Base Rate</th>
                  <th scope="col" class="col-order">Order</th>
                  <th scope="col" class="col-status">Status</th>
                  <th scope="col" class="col-actions">Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows; track row.roomTypeId) {
                  <tr>
                    <td>{{ row.roomTypeCode }}</td>
                    <td>{{ row.roomTypeName }}</td>
                    <td>{{ row.baseOccupancy }} / {{ row.maxOccupancy }}</td>
                    <td>{{ row.baseRate || '-' }}</td>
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
            <h3 class="amenity-modal-title">{{ editingId ? 'Edit Room Type' : 'Add Room Type' }}</h3>
            <form class="amenity-dialog-form" [formGroup]="form" (ngSubmit)="save()">
              <section class="amenity-modal-body">
                <label class="amenity-field"><span>Hotel <span class="room-required">*</span></span><input class="amenity-input" formControlName="hotelId" /></label>
                <label class="amenity-field"><span>Code <span class="room-required">*</span></span><input class="amenity-input" formControlName="roomTypeCode" /></label>
                <label class="amenity-field"><span>Name <span class="room-required">*</span></span><input class="amenity-input" formControlName="roomTypeName" /></label>
                <label class="amenity-field"><span>Base Occupancy <span class="room-required">*</span></span><input class="amenity-input" type="number" formControlName="baseOccupancy" /></label>
                <label class="amenity-field"><span>Max Occupancy <span class="room-required">*</span></span><input class="amenity-input" type="number" formControlName="maxOccupancy" /></label>
                <label class="amenity-field"><span>Base Rate</span><input class="amenity-input" type="number" formControlName="baseRate" /></label>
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
export class RoomTypeListComponent implements OnInit {
  private readonly api = inject(RoomApiService);
  private readonly fb = inject(FormBuilder);

  readonly form = this.fb.nonNullable.group({
    hotelId: ['', Validators.required],
    roomTypeCode: ['', Validators.required],
    roomTypeName: ['', Validators.required],
    baseOccupancy: [1, Validators.min(1)],
    maxOccupancy: [1, Validators.min(1)],
    baseRate: [null as number | null],
    displayOrder: [0],
    status: ['Active'],
  });
  rows: RoomTypeMaster[] = [];
  search = '';
  editingId: string | null = null;
  dialogOpen = false;
  page = 1;
  size = 8;
  totalCount = 0;

  ngOnInit() { this.load(); }

  load() {
    const hotelId = this.form.controls.hotelId.value.trim();
    if (!hotelId) return;
    this.api.listRoomTypes(hotelId, { page: this.page, size: this.size, search: this.search, sort: 'displayOrder:asc' }).subscribe(result => {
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
    this.dialogOpen = true;
  }

  closeDialog() {
    this.dialogOpen = false;
    this.reset(false);
  }

  save() {
    if (this.form.invalid || this.form.controls.maxOccupancy.value < this.form.controls.baseOccupancy.value) {
      this.form.markAllAsTouched();
      return;
    }
    const { hotelId, ...request } = this.form.getRawValue();
    const payload: UpsertRoomTypeMasterRequest = request;
    const afterSave = () => { this.closeDialog(); this.load(); };
    if (this.editingId) {
      this.api.updateRoomType(hotelId, this.editingId, payload).subscribe(afterSave);
    } else {
      this.api.createRoomType(hotelId, payload).subscribe(afterSave);
    }
  }

  edit(row: RoomTypeMaster) {
    this.editingId = row.roomTypeId;
    this.form.patchValue(row);
    this.dialogOpen = true;
  }

  deactivate(row: RoomTypeMaster) {
    this.api.deleteRoomType(this.form.controls.hotelId.value, row.roomTypeId).subscribe(() => this.load());
  }

  reset(clearHotel = true) {
    const hotelId = clearHotel ? '' : this.form.controls.hotelId.value;
    this.editingId = null;
    this.form.reset({ hotelId, roomTypeCode: '', roomTypeName: '', baseOccupancy: 1, maxOccupancy: 1, baseRate: null, displayOrder: 0, status: 'Active' });
  }
}
