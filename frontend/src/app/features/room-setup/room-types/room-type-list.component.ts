import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, type Observable } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type { RoomTypeMaster, UpsertRoomTypeMasterRequest } from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';

interface RoomTypeListRow extends RoomTypeMaster {
  hotelCode: string;
  hotelName: string;
  rowKey: string;
}

interface RoomTypeDraft extends UpsertRoomTypeMasterRequest {
  hotelId: string;
}

@Component({
  selector: 'app-room-type-list',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityToastComponent],
  styleUrl: './room-type-list.component.css',
  template: `
    <section class="amenity-panel room-type-list-panel">
      <header class="amenity-panel-toolbar room-type-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            placeholder="Search by Hotel / Room Type"
            (ngModelChange)="search.set($event)"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select [ngModel]="hotelFilter()" (ngModelChange)="changeHotelFilter($event)">
            <option value="">All Hotels</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
            <option value="">All Status</option>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="openDialog()">Add Room Type</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading room types"></span></section>
      } @else if (error()) {
        <app-amenity-empty-state title="Unable to load room types" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state title="No room types found" message="Add a room type for a hotel or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll room-type-table-scroll">
            <table class="amenity-grid room-type-property-grid">
              <thead>
                <tr>
                  <th>Hotel Name</th>
                  <th>Room Type Code</th>
                  <th>Room Type Name</th>
                  <th>Base Occupancy</th>
                  <th>Max Occupancy</th>
                  <th>Max Adults</th>
                  <th>Max Children</th>
                  <th>Base Rate</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (roomType of filteredRows(); track roomType.rowKey) {
                  <tr>
                    <td>{{ roomType.hotelName }}</td>
                    <td>{{ roomType.roomTypeCode }}</td>
                    <td>
                      <strong>{{ roomType.roomTypeName }}</strong>
                      @if (roomType.description) {
                        <span class="room-type-description">{{ roomType.description }}</span>
                      }
                    </td>
                    <td>{{ roomType.baseOccupancy }}</td>
                    <td>{{ roomType.maxOccupancy }}</td>
                    <td>{{ roomType.maxAdults }}</td>
                    <td>{{ roomType.maxChildren }}</td>
                    <td>{{ formatRate(roomType.baseRate) }}</td>
                    <td>{{ roomType.status }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action" type="button" (click)="openDialog(roomType)">Edit</button>
                      <button class="amenity-row-action warn" type="button" (click)="removeRoomType(roomType)">Delete</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
        </section>
      }

      @if (dialogOpen()) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section
            class="amenity-modal room-type-modal"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="editingRoomType ? 'Edit Room Type' : 'Add Room Type'"
            (click)="$event.stopPropagation()"
          >
            <h2 class="amenity-modal-title">{{ editingRoomType ? 'Edit Room Type' : 'Add Room Type' }}</h2>
            <form class="amenity-dialog-form" #roomTypeForm="ngForm" (ngSubmit)="saveRoomType()">
              <section class="amenity-modal-body">
                <section class="room-type-dialog-grid">
                  <label class="amenity-field">
                    <span>Hotel <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="roomTypeHotelId"
                      required
                      [disabled]="!!editingRoomType"
                      [(ngModel)]="roomTypeDraft.hotelId"
                      (ngModelChange)="changeDraftHotel($event)"
                    >
                      <option value="">Select Hotel</option>
                      @for (hotel of hotels(); track hotel.hotelId) {
                        <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>Room Type Code <b>*</b></span>
                    <input class="amenity-input" name="roomTypeCode" required maxlength="30" [(ngModel)]="roomTypeDraft.roomTypeCode" />
                  </label>
                  <label class="amenity-field">
                    <span>Room Type Name <b>*</b></span>
                    <input class="amenity-input" name="roomTypeName" required maxlength="100" [(ngModel)]="roomTypeDraft.roomTypeName" />
                  </label>
                  <label class="amenity-field span-3">
                    <span>Description</span>
                    <textarea class="amenity-input" name="description" rows="3" [(ngModel)]="roomTypeDraft.description"></textarea>
                  </label>
                  <label class="amenity-field">
                    <span>Base Occupancy <b>*</b></span>
                    <input class="amenity-input" type="number" min="1" name="baseOccupancy" required [(ngModel)]="roomTypeDraft.baseOccupancy" />
                  </label>
                  <label class="amenity-field">
                    <span>Max Occupancy <b>*</b></span>
                    <input class="amenity-input" type="number" min="1" name="maxOccupancy" required [(ngModel)]="roomTypeDraft.maxOccupancy" />
                  </label>
                  <label class="amenity-field">
                    <span>Max Adults <b>*</b></span>
                    <input class="amenity-input" type="number" min="1" name="maxAdults" required [(ngModel)]="roomTypeDraft.maxAdults" />
                  </label>
                  <label class="amenity-field">
                    <span>Max Children <b>*</b></span>
                    <input class="amenity-input" type="number" min="0" name="maxChildren" required [(ngModel)]="roomTypeDraft.maxChildren" />
                  </label>
                  <label class="amenity-field">
                    <span>Base Rate</span>
                    <input class="amenity-input" type="number" min="0" step="0.01" name="baseRate" [(ngModel)]="roomTypeDraft.baseRate" />
                  </label>
                  <label class="amenity-field">
                    <span>Display Order</span>
                    <input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="roomTypeDraft.displayOrder" />
                  </label>
                  <label class="amenity-field">
                    <span>Status <b>*</b></span>
                    <select class="amenity-select" name="status" required [(ngModel)]="roomTypeDraft.status">
                      <option>Active</option>
                      <option>Inactive</option>
                    </select>
                  </label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="closeDialog(!!roomTypeForm.dirty)">Cancel</button>
                <button class="amenity-primary-button" type="submit" [disabled]="saving()">Save</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class RoomTypeListComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rows = signal<RoomTypeListRow[]>([]);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  readonly dialogOpen = signal(false);
  readonly search = signal('');
  readonly hotelFilter = signal('');
  readonly statusFilter = signal('');
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  roomTypeDraft: RoomTypeDraft = this.emptyRoomType();
  editingRoomType: RoomTypeListRow | null = null;

  readonly filteredRows = computed(() => {
    const search = this.search().trim().toUpperCase();
    const hotelId = this.hotelFilter();
    const status = this.statusFilter();

    return this.rows().filter(row => {
      const matchesHotel = !hotelId || row.hotelId === hotelId;
      const matchesStatus = !status || row.status === status;
      const searchable = `${row.hotelName} ${row.hotelCode} ${row.roomTypeCode} ${row.roomTypeName} ${row.description ?? ''}`.toUpperCase();
      return matchesHotel && matchesStatus && (!search || searchable.includes(search));
    });
  });

  constructor() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set(null);

    this.hotelsApi.listHotels({ page: 1, size: 100 }).subscribe({
      next: result => {
        this.hotels.set(result.items);
        if (result.items.length === 0) {
          this.rows.set([]);
          this.roomTypeDraft = this.emptyRoomType();
          this.loading.set(false);
          return;
        }

        forkJoin(
          result.items.map(hotel =>
            this.roomApi.listRoomTypes(hotel.hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' })
          )
        ).subscribe({
          next: details => {
            const rows: RoomTypeListRow[] = [];
            result.items.forEach((hotel, index) => {
              rows.push(
                ...details[index].items.map(roomType => ({
                  ...roomType,
                  hotelCode: hotel.hotelCode,
                  hotelName: hotel.hotelName,
                  rowKey: `${hotel.hotelId}:${roomType.roomTypeId}`,
                }))
              );
            });

            this.rows.set(this.sortRows(rows));
            this.ensureDraftHotel();
            this.loading.set(false);
          },
          error: () => {
            this.error.set('Could not load room type details.');
            this.loading.set(false);
          },
        });
      },
      error: () => {
        this.error.set('Could not load hotels.');
        this.loading.set(false);
      },
    });
  }

  changeHotelFilter(hotelId: string) {
    this.hotelFilter.set(hotelId);
  }

  changeDraftHotel(hotelId: string) {
    if (this.editingRoomType) return;
    this.roomTypeDraft.hotelId = hotelId;
    this.roomTypeDraft.displayOrder = this.nextDisplayOrder(hotelId);
  }

  openDialog(roomType: RoomTypeListRow | null = null) {
    if (roomType) {
      this.editingRoomType = roomType;
      this.roomTypeDraft = {
        hotelId: roomType.hotelId,
        roomTypeCode: roomType.roomTypeCode,
        roomTypeName: roomType.roomTypeName,
        description: roomType.description,
        baseOccupancy: roomType.baseOccupancy,
        maxOccupancy: roomType.maxOccupancy,
        maxAdults: roomType.maxAdults,
        maxChildren: roomType.maxChildren,
        baseRate: roomType.baseRate,
        displayOrder: roomType.displayOrder,
        status: roomType.status,
      };
    } else {
      this.editingRoomType = null;
      const hotelId = this.hotelFilter() || this.hotels()[0]?.hotelId || '';
      this.roomTypeDraft = this.emptyRoomType(hotelId);
    }

    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm('Discard unsaved room type changes?')) return;
    this.dialogOpen.set(false);
    this.cancelRoomTypeEdit();
  }

  saveRoomType() {
    const hotelId = this.roomTypeDraft.hotelId;
    const request = this.normalizedRoomType(this.roomTypeDraft);
    const validationMessage = this.validateRoomType(hotelId, request);

    if (validationMessage) {
      this.showToast(validationMessage, 'error', 4200);
      return;
    }

    const successMessage = this.editingRoomType ? 'Room type updated.' : 'Room type added.';
    this.saving.set(true);
    const request$: Observable<unknown> = this.editingRoomType
      ? this.roomApi.updateRoomType(hotelId, this.editingRoomType.roomTypeId, request)
      : this.roomApi.createRoomType(hotelId, request);

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.cancelRoomTypeEdit();
        this.showToast(successMessage);
        this.load();
      },
      error: (error: { error?: { message?: string } }) => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? 'Room type save failed. Please verify required fields.', 'error', 4200);
      },
    });
  }

  removeRoomType(roomType: RoomTypeListRow) {
    if (!window.confirm(`Delete ${roomType.roomTypeName}?`)) return;

    this.saving.set(true);
    this.roomApi.deleteRoomType(roomType.hotelId, roomType.roomTypeId).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast('Room type deleted.');
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? 'Room type delete failed.', 'error', 4200);
      },
    });
  }

  cancelRoomTypeEdit() {
    const hotelId = this.hotelFilter() || this.roomTypeDraft.hotelId || this.hotels()[0]?.hotelId || '';
    this.editingRoomType = null;
    this.roomTypeDraft = this.emptyRoomType(hotelId);
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  formatRate(value?: number | null) {
    if (value === null || value === undefined) return '-';
    return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 }).format(value);
  }

  private ensureDraftHotel() {
    if (!this.roomTypeDraft.hotelId && this.hotels()[0]) {
      this.roomTypeDraft = this.emptyRoomType(this.hotels()[0].hotelId);
    }
  }

  private emptyRoomType(hotelId = ''): RoomTypeDraft {
    return {
      hotelId,
      roomTypeCode: '',
      roomTypeName: '',
      description: '',
      baseOccupancy: 1,
      maxOccupancy: 1,
      maxAdults: 1,
      maxChildren: 0,
      baseRate: null,
      displayOrder: this.nextDisplayOrder(hotelId),
      status: 'Active',
    };
  }

  private nextDisplayOrder(hotelId: string) {
    const roomTypes = this.rows().filter(row => row.hotelId === hotelId);
    return roomTypes.length ? Math.max(...roomTypes.map(row => Number(row.displayOrder ?? 0))) + 1 : 0;
  }

  private normalizedRoomType(roomType: RoomTypeDraft): UpsertRoomTypeMasterRequest {
    const baseRate = roomType.baseRate === null || roomType.baseRate === undefined || String(roomType.baseRate) === ''
      ? null
      : Number(roomType.baseRate);

    return {
      roomTypeCode: roomType.roomTypeCode.trim().toUpperCase(),
      roomTypeName: roomType.roomTypeName.trim(),
      description: roomType.description?.trim() || undefined,
      baseOccupancy: Math.max(1, Number(roomType.baseOccupancy ?? 1)),
      maxOccupancy: Math.max(1, Number(roomType.maxOccupancy ?? 1)),
      maxAdults: Math.max(1, Number(roomType.maxAdults ?? 1)),
      maxChildren: Math.max(0, Number(roomType.maxChildren ?? 0)),
      baseRate,
      displayOrder: Math.max(0, Number(roomType.displayOrder ?? 0)),
      status: roomType.status === 'Inactive' ? 'Inactive' : 'Active',
    };
  }

  private validateRoomType(hotelId: string, request: UpsertRoomTypeMasterRequest) {
    if (!hotelId) return 'Hotel is required.';
    if (!request.roomTypeCode || !request.roomTypeName) return 'Room type code and room type name are required.';
    if (request.maxOccupancy < request.baseOccupancy) return 'Max occupancy must be greater than or equal to base occupancy.';
    if (request.maxAdults > request.maxOccupancy) return 'Max adults cannot exceed max occupancy.';
    if (request.maxChildren > request.maxOccupancy) return 'Max children cannot exceed max occupancy.';
    if (request.baseRate !== null && request.baseRate !== undefined && request.baseRate < 0) return 'Base rate cannot be negative.';
    return null;
  }

  private sortRows(rows: RoomTypeListRow[]) {
    return rows.sort((left, right) =>
      left.hotelName.localeCompare(right.hotelName) ||
      left.displayOrder - right.displayOrder ||
      left.roomTypeCode.localeCompare(right.roomTypeCode)
    );
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2400) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }
}
