import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type {
  BuildingSelector,
  FloorMaster,
  RoomMaster,
  RoomStatusUpdateRequest,
  RoomTypeMaster,
} from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

const OCCUPANCY_STATUSES = ['Vacant', 'Occupied', 'Reserved', 'DueIn', 'DueOut', 'CheckedOut'];
const HOUSEKEEPING_STATUSES = ['Clean', 'Dirty', 'InCleaning', 'Inspected', 'Blocked'];
const MAINTENANCE_STATUSES = ['None', 'UnderMaintenance', 'OutOfService', 'OutOfOrder'];
const OPERATIONAL_STATUSES = ['Active', 'Inactive'];

interface RoomStatusRow extends RoomMaster {
  hotelCode: string;
  rowKey: string;
}

interface StatusDraft {
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  availableForBooking: '' | 'true' | 'false';
  reason: string;
  overrideAllowed: boolean;
}

@Component({
  selector: 'app-room-status-update',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, PmsScreenLoaderComponent],
  styleUrl: './room-status-update.component.css',
  template: `
    <section class="amenity-panel room-status-panel">
      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      <header class="amenity-panel-toolbar status-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            [placeholder]="'roomStatusUpdate.searchPlaceholder' | t"
            [attr.aria-label]="'roomStatusUpdate.searchPlaceholder' | t"
            (ngModelChange)="search.set($event)"
            (keyup.enter)="load()"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'master.hotel' | t }}</span>
          <select [ngModel]="hotelFilter()" (ngModelChange)="changeHotelFilter($event)">
            <option value="">{{ 'master.allHotels' | t }}</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.building' | t }}</span>
          <select [ngModel]="buildingFilter()" (ngModelChange)="changeBuildingFilter($event)">
            <option [ngValue]="0">{{ 'roomMaster.allBuildings' | t }}</option>
            @for (building of filterBuildings(); track building.id) {
              <option [ngValue]="building.id">{{ building.buildingName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.floor' | t }}</span>
          <select [ngModel]="floorFilter()" (ngModelChange)="floorFilter.set($event)">
            <option [ngValue]="0">{{ 'roomMaster.allFloors' | t }}</option>
            @for (floor of filterFloors(); track floor.id) {
              <option [ngValue]="floor.id">{{ floor.floorName }}</option>
            }
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="load()">{{ 'common.search' | t }}</button>
        </section>
      </header>

      <section class="status-secondary-filters">
        <label class="amenity-toolbar-field">
          <span>{{ 'master.roomType' | t }}</span>
          <select [ngModel]="roomTypeFilter()" (ngModelChange)="roomTypeFilter.set($event)">
            <option value="">{{ 'master.allRoomTypes' | t }}</option>
            @for (roomType of filterRoomTypes(); track roomType.roomTypeId) {
              <option [value]="roomType.roomTypeId">{{ roomType.roomTypeName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.occupancy' | t }}</span>
          <select [ngModel]="occupancyFilter()" (ngModelChange)="occupancyFilter.set($event)">
            <option value="">{{ 'roomMaster.allOccupancy' | t }}</option>
            @for (status of occupancyStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('occupancy', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.housekeeping' | t }}</span>
          <select [ngModel]="housekeepingFilter()" (ngModelChange)="housekeepingFilter.set($event)">
            <option value="">{{ 'roomMaster.allHousekeeping' | t }}</option>
            @for (status of housekeepingStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('housekeeping', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.maintenance' | t }}</span>
          <select [ngModel]="maintenanceFilter()" (ngModelChange)="maintenanceFilter.set($event)">
            <option value="">{{ 'roomMaster.allMaintenance' | t }}</option>
            @for (status of maintenanceStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('maintenance', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.operational' | t }}</span>
          <select [ngModel]="operationalFilter()" (ngModelChange)="operationalFilter.set($event)">
            <option value="">{{ 'roomMaster.allOperational' | t }}</option>
            @for (status of operationalStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('operational', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.booking' | t }}</span>
          <select [ngModel]="availableFilter()" (ngModelChange)="availableFilter.set($event)">
            <option value="">{{ 'roomMaster.allBooking' | t }}</option>
            <option value="yes">{{ 'roomMaster.available' | t }}</option>
            <option value="no">{{ 'roomMaster.notAvailable' | t }}</option>
          </select>
        </label>
      </section>

      <form class="status-update-strip" (ngSubmit)="applyStatusUpdate()">
        <section class="status-update-heading">
          <strong>{{ 'roomStatusUpdate.updateSelected' | t }}</strong>
          <span>{{ 'roomStatusUpdate.selectedCount' | t: { count: selectedRows().length } }}</span>
        </section>
        <label class="amenity-field">
          <span>{{ 'roomMaster.occupancyStatus' | t }}</span>
          <select class="amenity-select" name="nextOccupancyStatus" [(ngModel)]="draft.occupancyStatus">
            <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
            @for (status of occupancyStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('occupancy', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-field">
          <span>{{ 'roomMaster.housekeepingStatus' | t }}</span>
          <select class="amenity-select" name="nextHousekeepingStatus" [(ngModel)]="draft.housekeepingStatus">
            <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
            @for (status of housekeepingStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('housekeeping', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-field">
          <span>{{ 'roomMaster.maintenanceStatus' | t }}</span>
          <select class="amenity-select" name="nextMaintenanceStatus" [(ngModel)]="draft.maintenanceStatus">
            <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
            @for (status of maintenanceStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('maintenance', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-field">
          <span>{{ 'roomMaster.operationalStatus' | t }}</span>
          <select class="amenity-select" name="nextOperationalStatus" [(ngModel)]="draft.operationalStatus">
            <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
            @for (status of operationalStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('operational', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-field">
          <span>{{ 'roomMaster.availableForBooking' | t }}</span>
          <select class="amenity-select" name="nextAvailableForBooking" [(ngModel)]="draft.availableForBooking">
            <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
            <option value="true">{{ 'common.yes' | t }}</option>
            <option value="false">{{ 'common.no' | t }}</option>
          </select>
        </label>
        <label class="amenity-field status-reason">
          <span>{{ 'roomStatusUpdate.reason' | t }}</span>
          <input class="amenity-input" name="statusReason" maxlength="500" [(ngModel)]="draft.reason" />
        </label>
        <label class="status-checkbox">
          <input type="checkbox" name="overrideAllowed" [(ngModel)]="draft.overrideAllowed" />
          {{ 'roomStatusUpdate.overrideAllowed' | t }}
        </label>
        <section class="status-update-actions">
          <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="resetDraft()">{{ 'roomStatusUpdate.clearUpdate' | t }}</button>
          <button class="amenity-primary-button" type="submit" [disabled]="saving() || selectedRows().length === 0 || !hasStatusChange()">
            {{ 'roomStatusUpdate.applyStatus' | t }}
          </button>
        </section>
      </form>

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomMaster.loadingRooms' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomMaster.unableToLoadRooms' | t" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state [title]="'roomMaster.noRoomsFound' | t" [message]="'roomStatusUpdate.emptyRooms' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll status-table-scroll" tabindex="0" [attr.aria-label]="'roomStatusUpdate.table' | t">
            <table class="amenity-grid room-status-grid">
              <thead>
                <tr>
                  <th class="select-cell">
                    <input
                      type="checkbox"
                      [checked]="allFilteredSelected()"
                      [indeterminate]="someFilteredSelected()"
                      (change)="toggleFiltered($any($event.target).checked)"
                      [attr.aria-label]="'roomStatusUpdate.selectVisible' | t"
                    />
                  </th>
                  <th>{{ 'master.hotelName' | t }}</th>
                  <th>{{ 'roomMaster.building' | t }}</th>
                  <th>{{ 'roomMaster.floor' | t }}</th>
                  <th>{{ 'roomMaster.roomNumber' | t }}</th>
                  <th>{{ 'master.roomType' | t }}</th>
                  <th>{{ 'roomMaster.occupancyStatus' | t }}</th>
                  <th>{{ 'roomMaster.housekeepingStatus' | t }}</th>
                  <th>{{ 'roomMaster.maintenanceStatus' | t }}</th>
                  <th>{{ 'roomMaster.operationalStatus' | t }}</th>
                  <th>{{ 'roomMaster.availableForBooking' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (room of pagedRows(); track room.rowKey) {
                  <tr [class.selected]="selected().has(room.roomId)">
                    <td class="select-cell">
                      <input
                        type="checkbox"
                        [checked]="selected().has(room.roomId)"
                        (change)="toggleRoom(room.roomId, $any($event.target).checked)"
                        [attr.aria-label]="room.roomNumber"
                      />
                    </td>
                    <td>{{ room.hotelName }}</td>
                    <td>{{ room.buildingName }}</td>
                    <td>{{ room.floorName }}</td>
                    <td>
                      <strong>{{ room.roomNumber }}</strong>
                      @if (room.roomName) {
                        <span class="room-subtext">{{ room.roomName }}</span>
                      }
                    </td>
                    <td>{{ room.roomTypeName }}</td>
                    <td><span class="status-badge occupancy">{{ statusTranslationKey('occupancy', room.occupancyStatus) | t }}</span></td>
                    <td><span class="status-badge housekeeping">{{ statusTranslationKey('housekeeping', room.housekeepingStatus) | t }}</span></td>
                    <td><span class="status-badge maintenance">{{ statusTranslationKey('maintenance', room.maintenanceStatus) | t }}</span></td>
                    <td><span class="status-badge operational">{{ statusTranslationKey('operational', room.operationalStatus) | t }}</span></td>
                    <td>{{ room.isAvailableForBooking ? ('common.yes' | t) : ('common.no' | t) }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="filteredRows().length"
            [pageIndex]="pageIndex()"
            [pageSize]="pageSize()"
            [pageSizeOptions]="[20, 50, 100]"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
})
export class RoomStatusUpdateComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  readonly operationalStatuses = OPERATIONAL_STATUSES;
  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rows = signal<RoomStatusRow[]>([]);
  readonly buildingsByHotel = signal(new Map<string, BuildingSelector[]>());
  readonly floorsByHotel = signal(new Map<string, FloorMaster[]>());
  readonly roomTypesByHotel = signal(new Map<string, RoomTypeMaster[]>());
  readonly selected = signal(new Set<string>());
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  readonly search = signal('');
  readonly hotelFilter = signal('');
  readonly buildingFilter = signal(0);
  readonly floorFilter = signal(0);
  readonly roomTypeFilter = signal('');
  readonly occupancyFilter = signal('');
  readonly housekeepingFilter = signal('');
  readonly maintenanceFilter = signal('');
  readonly operationalFilter = signal('');
  readonly availableFilter = signal('');
  readonly pageNumber = signal(1);
  readonly pageSize = signal(20);
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  draft: StatusDraft = this.emptyDraft();

  readonly filterBuildings = computed(() => this.availableBuildings(this.hotelFilter()));
  readonly filterFloors = computed(() => this.availableFloors(this.hotelFilter(), this.buildingFilter()));
  readonly filterRoomTypes = computed(() => this.availableRoomTypes(this.hotelFilter()));

  readonly filteredRows = computed(() => {
    const search = this.search().trim().toUpperCase();
    const hotelId = this.hotelFilter();
    const buildingId = this.buildingFilter();
    const floorId = this.floorFilter();
    const roomTypeId = this.roomTypeFilter();
    const occupancy = this.occupancyFilter();
    const housekeeping = this.housekeepingFilter();
    const maintenance = this.maintenanceFilter();
    const operational = this.operationalFilter();
    const available = this.availableFilter();

    return this.rows().filter(row => {
      const searchable = `${row.hotelName} ${row.hotelCode} ${row.buildingName} ${row.floorName} ${row.roomNumber} ${row.roomName ?? ''} ${row.roomTypeName}`.toUpperCase();
      return (!hotelId || row.hotelId === hotelId) &&
        (!buildingId || row.buildingId === buildingId) &&
        (!floorId || row.floorId === floorId) &&
        (!roomTypeId || row.roomTypeId === roomTypeId) &&
        (!occupancy || row.occupancyStatus === occupancy) &&
        (!housekeeping || row.housekeepingStatus === housekeeping) &&
        (!maintenance || row.maintenanceStatus === maintenance) &&
        (!operational || row.operationalStatus === operational) &&
        (!available || row.isAvailableForBooking === (available === 'yes')) &&
        (!search || searchable.includes(search));
    });
  });

  readonly selectedRows = computed(() => {
    const selected = this.selected();
    return this.rows().filter(row => selected.has(row.roomId));
  });

  readonly pageCount = computed(() => Math.max(1, Math.ceil(this.filteredRows().length / this.pageSize())));

  readonly pageIndex = computed(() => Math.min(this.pageNumber(), this.pageCount()) - 1);

  readonly pagedRows = computed(() => {
    const start = this.pageIndex() * this.pageSize();
    return this.filteredRows().slice(start, start + this.pageSize());
  });

  readonly allFilteredSelected = computed(() => {
    const rows = this.pagedRows();
    return rows.length > 0 && rows.every(row => this.selected().has(row.roomId));
  });

  readonly someFilteredSelected = computed(() => {
    const rows = this.pagedRows();
    return rows.some(row => this.selected().has(row.roomId)) && !this.allFilteredSelected();
  });

  readonly hasStatusChange = computed(() =>
    Boolean(
      this.draft.occupancyStatus ||
      this.draft.housekeepingStatus ||
      this.draft.maintenanceStatus ||
      this.draft.operationalStatus ||
      this.draft.availableForBooking
    )
  );

  constructor() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set(null);

    this.hotelsApi.listHotels({ page: 1, size: 100 }).subscribe({
      next: hotels => {
        this.hotels.set(hotels.items);
        if (hotels.items.length === 0) {
          this.resetHotelScopedData();
          this.loading.set(false);
          return;
        }

        const detailRequests = hotels.items.map(hotel => this.loadHotelDetails(hotel.hotelId));
        forkJoin(detailRequests).subscribe({
          next: details => {
            const buildings = new Map<string, BuildingSelector[]>();
            const floors = new Map<string, FloorMaster[]>();
            const roomTypes = new Map<string, RoomTypeMaster[]>();
            const rows: RoomStatusRow[] = [];

            hotels.items.forEach((hotel, index) => {
              const detail = details[index];
              buildings.set(hotel.hotelId, detail.buildings);
              floors.set(hotel.hotelId, detail.floors.items);
              roomTypes.set(hotel.hotelId, detail.roomTypes.items);
              rows.push(
                ...detail.rooms.items.map(room => ({
                  ...room,
                  hotelCode: hotel.hotelCode,
                  rowKey: `${hotel.hotelId}:${room.roomId}`,
                }))
              );
            });

            this.buildingsByHotel.set(buildings);
            this.floorsByHotel.set(floors);
            this.roomTypesByHotel.set(roomTypes);
            this.rows.set(this.sortRows(rows));
            this.pruneSelection();
            this.loading.set(false);
          },
          error: () => {
            this.error.set(this.t('roomStatusUpdate.loadFailed', 'Could not load room status data.'));
            this.loading.set(false);
          },
        });
      },
      error: () => {
        this.error.set(this.t('roomStatusUpdate.loadFailed', 'Could not load room status data.'));
        this.loading.set(false);
      },
    });
  }

  changeHotelFilter(hotelId: string) {
    this.hotelFilter.set(hotelId);
    this.buildingFilter.set(0);
    this.floorFilter.set(0);
    this.roomTypeFilter.set('');
  }

  changeBuildingFilter(buildingId: number) {
    this.buildingFilter.set(Number(buildingId) || 0);
    this.floorFilter.set(0);
  }

  toggleRoom(roomId: string, checked: boolean) {
    const next = new Set(this.selected());
    checked ? next.add(roomId) : next.delete(roomId);
    this.selected.set(next);
  }

  toggleFiltered(checked: boolean) {
    const next = new Set(this.selected());
    for (const row of this.pagedRows()) {
      checked ? next.add(row.roomId) : next.delete(row.roomId);
    }
    this.selected.set(next);
  }

  changePage(event: AmenityPageEvent) {
    this.pageNumber.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
  }

  applyStatusUpdate() {
    const selectedRows = this.selectedRows();
    if (selectedRows.length === 0) {
      this.showToast(this.t('roomStatusUpdate.validation.selectRooms', 'Select at least one room.'), 'error', 4200);
      return;
    }

    const hotelIds = new Set(selectedRows.map(row => row.hotelId));
    if (hotelIds.size !== 1) {
      this.showToast(this.t('roomStatusUpdate.validation.singleHotel', 'Select rooms from one hotel at a time.'), 'error', 4200);
      return;
    }

    if (!this.hasStatusChange()) {
      this.showToast(this.t('roomStatusUpdate.validation.chooseStatus', 'Choose at least one status to update.'), 'error', 4200);
      return;
    }

    const hotelId = [...hotelIds][0];
    const request: RoomStatusUpdateRequest = {
      hotelId,
      roomIds: selectedRows.map(row => row.roomId),
      occupancyStatus: this.nullableStatus(this.draft.occupancyStatus),
      housekeepingStatus: this.nullableStatus(this.draft.housekeepingStatus),
      maintenanceStatus: this.nullableStatus(this.draft.maintenanceStatus),
      operationalStatus: this.nullableStatus(this.draft.operationalStatus),
      isAvailableForBooking: this.draft.availableForBooking === '' ? null : this.draft.availableForBooking === 'true',
      reason: this.draft.reason.trim() || null,
      overrideAllowed: this.draft.overrideAllowed,
    };

    this.saving.set(true);
    this.roomApi.updateRoomStatuses(hotelId, request).subscribe({
      next: result => {
        this.saving.set(false);
        this.selected.set(new Set());
        this.showToast(this.t('roomStatusUpdate.updateSummary', '{updated} rooms updated. {skipped} skipped.', {
          updated: result.updatedCount,
          skipped: result.skippedCount,
        }));
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomStatusUpdate.updateFailed', 'Room status update failed.')), 'error', 4200);
      },
    });
  }

  resetDraft() {
    this.draft = this.emptyDraft();
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  statusTranslationKey(group: string, status: string) {
    return `roomStatus.${group}.${status}`;
  }

  private loadHotelDetails(hotelId: string) {
    return forkJoin({
      buildings: this.roomApi.listBuildings(hotelId),
      floors: this.roomApi.listFloors(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
      roomTypes: this.roomApi.listRoomTypes(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
      rooms: this.roomApi.listRooms(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
    });
  }

  private resetHotelScopedData() {
    this.rows.set([]);
    this.buildingsByHotel.set(new Map());
    this.floorsByHotel.set(new Map());
    this.roomTypesByHotel.set(new Map());
    this.selected.set(new Set());
  }

  private pruneSelection() {
    const validRoomIds = new Set(this.rows().map(row => row.roomId));
    this.selected.set(new Set([...this.selected()].filter(roomId => validRoomIds.has(roomId))));
  }

  private availableBuildings(hotelId: string) {
    const hotels = hotelId ? [hotelId] : this.hotels().map(hotel => hotel.hotelId);
    return hotels.flatMap(id => this.buildingsByHotel().get(id) ?? []);
  }

  private availableFloors(hotelId: string, buildingId = 0) {
    const hotels = hotelId ? [hotelId] : this.hotels().map(hotel => hotel.hotelId);
    return hotels
      .flatMap(id => this.floorsByHotel().get(id) ?? [])
      .filter(floor => !buildingId || floor.buildingId === buildingId);
  }

  private availableRoomTypes(hotelId: string) {
    const hotels = hotelId ? [hotelId] : this.hotels().map(hotel => hotel.hotelId);
    return hotels.flatMap(id => this.roomTypesByHotel().get(id) ?? []);
  }

  private nullableStatus(value: string) {
    return value.trim() || null;
  }

  private emptyDraft(): StatusDraft {
    return {
      occupancyStatus: '',
      housekeepingStatus: '',
      maintenanceStatus: '',
      operationalStatus: '',
      availableForBooking: '',
      reason: '',
      overrideAllowed: false,
    };
  }

  private sortRows(rows: RoomStatusRow[]) {
    return rows.sort((left, right) =>
      left.hotelName.localeCompare(right.hotelName) ||
      left.buildingName.localeCompare(right.buildingName) ||
      left.floorName.localeCompare(right.floorName) ||
      left.displayOrder - right.displayOrder ||
      left.roomNumber.localeCompare(right.roomNumber)
    );
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2400) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
