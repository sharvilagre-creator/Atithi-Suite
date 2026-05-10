import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, type Observable } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type { BuildingSelector, FloorMaster, UpsertFloorRequest } from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';

interface FloorListRow extends FloorMaster {
  hotelCode: string;
  hotelName: string;
  rowKey: string;
}

interface FloorDraft extends UpsertFloorRequest {
  hotelId: string;
}

@Component({
  selector: 'app-property-floor-list',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityToastComponent],
  styleUrl: './floor-list.component.css',
  template: `
    <section class="amenity-panel floor-list-panel">
      <header class="amenity-panel-toolbar floor-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            placeholder="Search by Hotel / Building / Floor"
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
          <span>Building / Wing</span>
          <select [ngModel]="buildingFilter()" (ngModelChange)="buildingFilter.set($event)">
            <option [ngValue]="0">All Buildings</option>
            @for (building of filterBuildings(); track building.id) {
              <option [ngValue]="building.id">{{ building.buildingName }}</option>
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
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="openDialog()">Add Floor</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading floors"></span></section>
      } @else if (error()) {
        <app-amenity-empty-state title="Unable to load floors" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state title="No floors found" message="Add a floor for a building or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll floor-table-scroll">
            <table class="amenity-grid floor-property-grid">
              <thead>
                <tr>
                  <th>Hotel Name</th>
                  <th>Building Name</th>
                  <th>Floor Code</th>
                  <th>Floor Name</th>
                  <th>Floor Number</th>
                  <th>Display Order</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (floor of filteredRows(); track floor.rowKey) {
                  <tr>
                    <td>{{ floor.hotelName }}</td>
                    <td>{{ floor.buildingName || '-' }}</td>
                    <td>{{ floor.floorCode }}</td>
                    <td>{{ floor.floorName }}</td>
                    <td>{{ floor.floorNumber ?? '-' }}</td>
                    <td>{{ floor.displayOrder }}</td>
                    <td>{{ floor.status }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action" type="button" (click)="openDialog(floor)">Edit</button>
                      <button class="amenity-row-action warn" type="button" (click)="removeFloor(floor)">Delete</button>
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
            class="amenity-modal floor-modal"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="editingFloor ? 'Edit Floor' : 'Add Floor'"
            (click)="$event.stopPropagation()"
          >
            <h2 class="amenity-modal-title">{{ editingFloor ? 'Edit Floor' : 'Add Floor' }}</h2>
            <form class="amenity-dialog-form" #floorForm="ngForm" (ngSubmit)="saveFloor()">
              <section class="amenity-modal-body">
                <section class="floor-dialog-grid">
                  <label class="amenity-field">
                    <span>Hotel <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="floorHotelId"
                      required
                      [disabled]="!!editingFloor"
                      [(ngModel)]="floorDraft.hotelId"
                      (ngModelChange)="changeDraftHotel($event)"
                    >
                      <option value="">Select Hotel</option>
                      @for (hotel of hotels(); track hotel.hotelId) {
                        <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>Building / Wing <b>*</b></span>
                    <select class="amenity-select" name="buildingId" required [(ngModel)]="floorDraft.buildingId">
                      <option [ngValue]="0">Select Building / Wing</option>
                      @for (building of draftBuildings(); track building.id) {
                        <option [ngValue]="building.id">{{ building.buildingName }} ({{ building.buildingCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>Floor Code <b>*</b></span>
                    <input class="amenity-input" name="floorCode" required maxlength="30" [(ngModel)]="floorDraft.floorCode" />
                  </label>
                  <label class="amenity-field">
                    <span>Floor Name <b>*</b></span>
                    <input class="amenity-input" name="floorName" required maxlength="100" [(ngModel)]="floorDraft.floorName" />
                  </label>
                  <label class="amenity-field">
                    <span>Floor Number</span>
                    <input class="amenity-input" type="number" name="floorNumber" [(ngModel)]="floorDraft.floorNumber" />
                  </label>
                  <label class="amenity-field">
                    <span>Display Order</span>
                    <input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="floorDraft.displayOrder" />
                  </label>
                  <label class="amenity-field">
                    <span>Status <b>*</b></span>
                    <select class="amenity-select" name="status" required [(ngModel)]="floorDraft.status">
                      <option>Active</option>
                      <option>Inactive</option>
                    </select>
                  </label>
                  <label class="amenity-field span-3">
                    <span>Description</span>
                    <textarea class="amenity-input" name="description" rows="3" [(ngModel)]="floorDraft.description"></textarea>
                  </label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="closeDialog(!!floorForm.dirty)">Cancel</button>
                <button class="amenity-primary-button" type="submit" [disabled]="saving()">Save</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class PropertyFloorListComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rows = signal<FloorListRow[]>([]);
  readonly buildingsByHotel = signal(new Map<string, BuildingSelector[]>());
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  readonly dialogOpen = signal(false);
  readonly search = signal('');
  readonly hotelFilter = signal('');
  readonly buildingFilter = signal(0);
  readonly statusFilter = signal('');
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  floorDraft: FloorDraft = this.emptyFloor();
  editingFloor: FloorListRow | null = null;

  readonly filterBuildings = computed(() => {
    const hotelId = this.hotelFilter();
    const maps = this.buildingsByHotel();
    const buildings = hotelId
      ? maps.get(hotelId) ?? []
      : Array.from(maps.values()).flat();

    return buildings
      .filter((building, index, all) => all.findIndex(row => row.id === building.id) === index)
      .sort((left, right) => left.buildingName.localeCompare(right.buildingName));
  });

  readonly filteredRows = computed(() => {
    const search = this.search().trim().toUpperCase();
    const hotelId = this.hotelFilter();
    const buildingId = this.buildingFilter();
    const status = this.statusFilter();

    return this.rows().filter(row => {
      const matchesHotel = !hotelId || row.hotelId === hotelId;
      const matchesBuilding = !buildingId || row.buildingId === buildingId;
      const matchesStatus = !status || row.status === status;
      const searchable = `${row.hotelName} ${row.hotelCode} ${row.buildingName ?? ''} ${row.floorCode} ${row.floorName}`.toUpperCase();
      return matchesHotel && matchesBuilding && matchesStatus && (!search || searchable.includes(search));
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
          this.buildingsByHotel.set(new Map());
          this.floorDraft = this.emptyFloor();
          this.loading.set(false);
          return;
        }

        forkJoin(
          result.items.map(hotel =>
            forkJoin({
              buildings: this.roomApi.listBuildings(hotel.hotelId),
              floors: this.roomApi.listFloors(hotel.hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
            })
          )
        ).subscribe({
          next: details => {
            const buildings = new Map<string, BuildingSelector[]>();
            const rows: FloorListRow[] = [];

            result.items.forEach((hotel, index) => {
              buildings.set(hotel.hotelId, details[index].buildings);
              rows.push(
                ...details[index].floors.items.map(floor => ({
                  ...floor,
                  hotelCode: hotel.hotelCode,
                  hotelName: hotel.hotelName,
                  rowKey: `${hotel.hotelId}:${floor.id}`,
                }))
              );
            });

            this.buildingsByHotel.set(buildings);
            this.rows.set(this.sortRows(rows));
            this.ensureDraftHotel();
            this.loading.set(false);
          },
          error: () => {
            this.error.set('Could not load floor details.');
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
    this.buildingFilter.set(0);
  }

  changeDraftHotel(hotelId: string) {
    if (this.editingFloor) return;
    this.floorDraft.hotelId = hotelId;
    this.floorDraft.buildingId = this.firstBuildingId(hotelId);
    this.floorDraft.displayOrder = this.nextDisplayOrder(hotelId);
  }

  draftBuildings() {
    return this.buildingsByHotel().get(this.floorDraft.hotelId) ?? [];
  }

  openDialog(floor: FloorListRow | null = null) {
    if (floor) {
      this.editingFloor = floor;
      this.floorDraft = {
        hotelId: floor.hotelId,
        buildingId: floor.buildingId,
        floorCode: floor.floorCode,
        floorName: floor.floorName,
        floorNumber: floor.floorNumber,
        description: floor.description,
        displayOrder: floor.displayOrder,
        status: floor.status,
      };
    } else {
      this.editingFloor = null;
      const hotelId = this.hotelFilter() || this.hotels()[0]?.hotelId || '';
      this.floorDraft = this.emptyFloor(hotelId);
    }

    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm('Discard unsaved floor changes?')) return;
    this.dialogOpen.set(false);
    this.cancelFloorEdit();
  }

  saveFloor() {
    const hotelId = this.floorDraft.hotelId;
    const request = this.normalizedFloor(this.floorDraft);

    if (!hotelId) {
      this.showToast('Hotel is required.', 'error', 4200);
      return;
    }
    if (!request.buildingId) {
      this.showToast('Building / Wing is required.', 'error', 4200);
      return;
    }
    if (!request.floorCode || !request.floorName) {
      this.showToast('Floor code and floor name are required.', 'error', 4200);
      return;
    }

    const successMessage = this.editingFloor ? 'Floor updated.' : 'Floor added.';
    this.saving.set(true);
    const request$: Observable<unknown> = this.editingFloor
      ? this.roomApi.updateFloor(hotelId, this.editingFloor.id, request)
      : this.roomApi.createFloor(hotelId, request);

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.cancelFloorEdit();
        this.showToast(successMessage);
        this.load();
      },
      error: (error: { error?: { message?: string } }) => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? 'Floor save failed. Please verify required fields.', 'error', 4200);
      },
    });
  }

  removeFloor(floor: FloorListRow) {
    if (!window.confirm(`Delete ${floor.floorName}?`)) return;

    this.saving.set(true);
    this.roomApi.deleteFloor(floor.hotelId, floor.id).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast('Floor deleted.');
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? 'Floor delete failed.', 'error', 4200);
      },
    });
  }

  cancelFloorEdit() {
    const hotelId = this.hotelFilter() || this.floorDraft.hotelId || this.hotels()[0]?.hotelId || '';
    this.editingFloor = null;
    this.floorDraft = this.emptyFloor(hotelId);
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private ensureDraftHotel() {
    if (!this.floorDraft.hotelId && this.hotels()[0]) {
      this.floorDraft = this.emptyFloor(this.hotels()[0].hotelId);
    }
  }

  private emptyFloor(hotelId = ''): FloorDraft {
    return {
      hotelId,
      buildingId: this.firstBuildingId(hotelId),
      floorCode: '',
      floorName: '',
      floorNumber: null,
      description: '',
      displayOrder: this.nextDisplayOrder(hotelId),
      status: 'Active',
    };
  }

  private firstBuildingId(hotelId: string) {
    return this.buildingsByHotel().get(hotelId)?.find(building => building.status === 'Active')?.id ?? 0;
  }

  private nextDisplayOrder(hotelId: string) {
    const floors = this.rows().filter(row => row.hotelId === hotelId);
    return floors.length ? Math.max(...floors.map(row => Number(row.displayOrder ?? 0))) + 1 : 0;
  }

  private normalizedFloor(floor: FloorDraft): UpsertFloorRequest {
    return {
      buildingId: Number(floor.buildingId ?? 0),
      floorCode: floor.floorCode.trim().toUpperCase(),
      floorName: floor.floorName.trim(),
      floorNumber: floor.floorNumber === null || floor.floorNumber === undefined ? null : Number(floor.floorNumber),
      description: floor.description?.trim() || undefined,
      displayOrder: Math.max(0, Number(floor.displayOrder ?? 0)),
      status: floor.status === 'Inactive' ? 'Inactive' : 'Active',
    };
  }

  private sortRows(rows: FloorListRow[]) {
    return rows.sort((left, right) =>
      left.hotelName.localeCompare(right.hotelName) ||
      (left.buildingName ?? '').localeCompare(right.buildingName ?? '') ||
      left.displayOrder - right.displayOrder ||
      left.floorCode.localeCompare(right.floorCode)
    );
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2400) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }
}
