import { CommonModule } from '@angular/common';
import { Component, OnDestroy, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { forkJoin, type Observable } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type {
  BedType,
  BuildingSelector,
  FloorMaster,
  RoomMaster,
  RoomTypeMaster,
  RoomViewType,
  UpsertRoomMasterRequest,
} from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { RoomStatusDialogComponent } from '../room-status/room-status-dialog.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

interface RoomListRow extends RoomMaster {
  hotelCode: string;
  rowKey: string;
}

interface RoomDraft extends UpsertRoomMasterRequest {
  hotelId: string;
}

const OCCUPANCY_STATUSES = ['Vacant', 'Occupied', 'Reserved', 'DueIn', 'DueOut', 'CheckedOut'];
const HOUSEKEEPING_STATUSES = ['Clean', 'Dirty', 'InCleaning', 'Inspected', 'Blocked'];
const MAINTENANCE_STATUSES = ['None', 'UnderMaintenance', 'OutOfService', 'OutOfOrder'];
const OPERATIONAL_STATUSES = ['Active', 'Inactive'];

@Component({
  selector: 'app-room-list',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, RoomStatusDialogComponent, PmsScreenLoaderComponent],
  styleUrl: './room-list.component.css',
  template: `
    <section class="amenity-panel room-list-panel">
      <header class="amenity-panel-toolbar room-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            [placeholder]="'roomMaster.searchPlaceholder' | t"
            [attr.aria-label]="'roomMaster.searchPlaceholder' | t"
            (ngModelChange)="search.set($event); resetListPage()"
            (keyup.enter)="load()"
          />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ 'common.search' | t }}</button>
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="openDialog()">{{ 'roomMaster.addRoom' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomMaster.loadingRooms' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomMaster.unableToLoadRooms' | t" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state [title]="'roomMaster.noRoomsFound' | t" [message]="'roomMaster.emptyRooms' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll room-table-scroll" tabindex="0" [attr.aria-label]="'roomMaster.table' | t">
            <table class="amenity-grid room-property-grid">
              <thead>
                <tr>
                  <th>{{ 'master.hotelName' | t }}</th>
                  <th>{{ 'roomMaster.building' | t }}</th>
                  <th>{{ 'roomMaster.floor' | t }}</th>
                  <th>{{ 'roomMaster.roomNumber' | t }}</th>
                  <th>{{ 'master.roomType' | t }}</th>
                  <th>{{ 'roomMaster.bedType' | t }}</th>
                  <th>{{ 'roomMaster.viewType' | t }}</th>
                  <th>{{ 'roomMaster.occupancyStatus' | t }}</th>
                  <th>{{ 'roomMaster.housekeepingStatus' | t }}</th>
                  <th>{{ 'roomMaster.maintenanceStatus' | t }}</th>
                  <th>{{ 'roomMaster.operationalStatus' | t }}</th>
                  <th>{{ 'roomMaster.availableForBooking' | t }}</th>
                  <th>{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (room of pagedRows(); track room.rowKey) {
                  <tr>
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
                    <td>{{ room.bedTypeName || '-' }}</td>
                    <td>{{ room.roomViewTypeName || '-' }}</td>
                    <td>{{ statusTranslationKey('occupancy', room.occupancyStatus) | t }}</td>
                    <td>{{ statusTranslationKey('housekeeping', room.housekeepingStatus) | t }}</td>
                    <td>{{ statusTranslationKey('maintenance', room.maintenanceStatus) | t }}</td>
                    <td>{{ statusTranslationKey('operational', room.operationalStatus) | t }}</td>
                    <td>{{ room.isAvailableForBooking ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action" type="button" (click)="openStatusDialog(room)">{{ 'roomStatusUpdate.applyStatus' | t }}</button>
                      <button class="amenity-row-action" type="button" (click)="openPhotos(room)">{{ 'roomPhoto.photos' | t }}</button>
                      <button class="amenity-row-action" type="button" (click)="openAmenities(room)">{{ 'roomAmenity.amenities' | t }}</button>
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="openDialog(room)">{{ 'common.edit' | t }}</button>
                      <button class="amenity-row-action warn delete-icon-action" type="button" (click)="removeRoom(room)">{{ 'common.delete' | t }}</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="filteredRows().length"
            [pageIndex]="page() - 1"
            [pageSize]="pageSize()"
            [pageSizeOptions]="[20, 50, 100]"
            [exportTitle]="'Rooms'"
            [exportFileName]="'rooms'"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (dialogOpen()) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section
            class="amenity-modal room-modal"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="editingRoom ? ('roomMaster.editRoom' | t) : ('roomMaster.addRoom' | t)"
            (click)="$event.stopPropagation()"
          >
            <h2 class="amenity-modal-title">{{ editingRoom ? ('roomMaster.editRoom' | t) : ('roomMaster.addRoom' | t) }}</h2>
            <form class="amenity-dialog-form" #roomForm="ngForm" (ngSubmit)="saveRoom()">
              <section class="amenity-modal-body">
                <section class="room-dialog-grid">
                  <label class="amenity-field">
                    <span>{{ 'master.hotel' | t }} <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="roomHotelId"
                      required
                      [disabled]="!!editingRoom"
                      [(ngModel)]="roomDraft.hotelId"
                      (ngModelChange)="changeDraftHotel($event)"
                    >
                      <option value="">{{ 'master.selectHotel' | t }}</option>
                      @for (hotel of hotels(); track hotel.hotelId) {
                        <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.buildingWing' | t }} <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="buildingId"
                      required
                      [(ngModel)]="roomDraft.buildingId"
                      (ngModelChange)="changeDraftBuilding($event)"
                    >
                      <option [ngValue]="0">{{ 'roomMaster.selectBuildingWing' | t }}</option>
                      @for (building of draftBuildings(); track building.id) {
                        <option [ngValue]="building.id">{{ building.buildingName }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.floor' | t }} <b>*</b></span>
                    <select class="amenity-select" name="floorId" required [(ngModel)]="roomDraft.floorId">
                      <option [ngValue]="0">{{ 'roomMaster.selectFloor' | t }}</option>
                      @for (floor of draftFloors(); track floor.id) {
                        <option [ngValue]="floor.id">{{ floor.floorName }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'master.roomType' | t }} <b>*</b></span>
                    <select class="amenity-select" name="roomTypeId" required [(ngModel)]="roomDraft.roomTypeId">
                      <option value="">{{ 'master.selectRoomType' | t }}</option>
                      @for (roomType of draftRoomTypes(); track roomType.roomTypeId) {
                        <option [value]="roomType.roomTypeId">{{ roomType.roomTypeName }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.roomNumber' | t }} <b>*</b></span>
                    <input class="amenity-input" name="roomNumber" required maxlength="50" [(ngModel)]="roomDraft.roomNumber" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.roomName' | t }}</span>
                    <input class="amenity-input" name="roomName" maxlength="100" [(ngModel)]="roomDraft.roomName" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.roomDisplayName' | t }}</span>
                    <input class="amenity-input" name="roomDisplayName" maxlength="150" [(ngModel)]="roomDraft.roomDisplayName" />
                  </label>
                  <label class="amenity-field span-3">
                    <span>{{ 'roomMaster.roomDescription' | t }}</span>
                    <textarea class="amenity-input" name="roomDescription" rows="3" [(ngModel)]="roomDraft.roomDescription"></textarea>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.bedType' | t }}</span>
                    <select class="amenity-select" name="bedTypeId" [(ngModel)]="roomDraft.bedTypeId">
                      <option [ngValue]="null">{{ 'roomMaster.selectBedType' | t }}</option>
                      @for (bedType of bedTypes(); track bedType.id) {
                        <option [ngValue]="bedType.id">{{ bedType.bedTypeName }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.roomViewType' | t }}</span>
                    <select class="amenity-select" name="roomViewTypeId" [(ngModel)]="roomDraft.roomViewTypeId">
                      <option [ngValue]="null">{{ 'roomMaster.selectViewType' | t }}</option>
                      @for (viewType of roomViewTypes(); track viewType.id) {
                        <option [ngValue]="viewType.id">{{ viewType.viewTypeName }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.phoneExtension' | t }}</span>
                    <input class="amenity-input" name="phoneExtension" maxlength="20" [(ngModel)]="roomDraft.phoneExtension" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.keyCardNumber' | t }}</span>
                    <input class="amenity-input" name="keyCardNumber" maxlength="100" [(ngModel)]="roomDraft.keyCardNumber" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.areaSqFt' | t }}</span>
                    <input class="amenity-input" type="number" min="0" step="0.01" name="areaSqFt" [(ngModel)]="roomDraft.areaSqFt" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.areaSqMtr' | t }}</span>
                    <input class="amenity-input" type="number" min="0" step="0.01" name="areaSqMtr" [(ngModel)]="roomDraft.areaSqMtr" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.maxExtraBeds' | t }}</span>
                    <input class="amenity-input" type="number" min="0" name="maxExtraBeds" [(ngModel)]="roomDraft.maxExtraBeds" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.occupancyStatus' | t }} <b>*</b></span>
                    <select class="amenity-select" name="occupancyStatus" required [(ngModel)]="roomDraft.occupancyStatus">
                      @for (status of occupancyStatuses; track status) {
                        <option [value]="status">{{ statusTranslationKey('occupancy', status) | t }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.housekeepingStatus' | t }} <b>*</b></span>
                    <select class="amenity-select" name="housekeepingStatus" required [(ngModel)]="roomDraft.housekeepingStatus">
                      @for (status of housekeepingStatuses; track status) {
                        <option [value]="status">{{ statusTranslationKey('housekeeping', status) | t }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.maintenanceStatus' | t }} <b>*</b></span>
                    <select class="amenity-select" name="maintenanceStatus" required [(ngModel)]="roomDraft.maintenanceStatus">
                      @for (status of maintenanceStatuses; track status) {
                        <option [value]="status">{{ statusTranslationKey('maintenance', status) | t }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.operationalStatus' | t }} <b>*</b></span>
                    <select class="amenity-select" name="operationalStatus" required [(ngModel)]="roomDraft.operationalStatus">
                      @for (status of operationalStatuses; track status) {
                        <option [value]="status">{{ statusTranslationKey('operational', status) | t }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'common.displayOrder' | t }}</span>
                    <input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="roomDraft.displayOrder" />
                  </label>
                  <section class="room-check-grid span-3">
                    <label><input type="checkbox" name="smokingAllowed" [(ngModel)]="roomDraft.smokingAllowed" /> {{ 'roomMaster.smokingAllowed' | t }}</label>
                    <label><input type="checkbox" name="extraBedAllowed" [(ngModel)]="roomDraft.extraBedAllowed" /> {{ 'roomMaster.extraBedAllowed' | t }}</label>
                    <label><input type="checkbox" name="isAvailableForBooking" [(ngModel)]="roomDraft.isAvailableForBooking" /> {{ 'roomMaster.availableForBooking' | t }}</label>
                    <label><input type="checkbox" name="isFeatured" [(ngModel)]="roomDraft.isFeatured" /> {{ 'roomMaster.featured' | t }}</label>
                  </section>
                  <label class="amenity-field span-3">
                    <span>{{ 'master.remarks' | t }}</span>
                    <textarea class="amenity-input" name="remarks" rows="2" [(ngModel)]="roomDraft.remarks"></textarea>
                  </label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="closeDialog(!!roomForm.dirty)">{{ 'common.cancel' | t }}</button>
                <button class="amenity-primary-button" type="submit" [disabled]="saving()">{{ 'common.save' | t }}</button>
              </footer>
            </form>
          </section>
        </section>
      }

      @if (statusDialogRoom(); as statusRoom) {
        <app-room-status-dialog
          [room]="statusRoom"
          (saved)="handleStatusSaved($event)"
          (close)="statusDialogRoom.set(null)"
        />
      }
    </section>
  `,
})
export class RoomListComponent implements OnDestroy {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private unregisterShellFilters: (() => void) | null = null;

  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  readonly operationalStatuses = OPERATIONAL_STATUSES;
  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rows = signal<RoomListRow[]>([]);
  readonly bedTypes = signal<BedType[]>([]);
  readonly roomViewTypes = signal<RoomViewType[]>([]);
  readonly buildingsByHotel = signal(new Map<string, BuildingSelector[]>());
  readonly floorsByHotel = signal(new Map<string, FloorMaster[]>());
  readonly roomTypesByHotel = signal(new Map<string, RoomTypeMaster[]>());
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  readonly dialogOpen = signal(false);
  readonly statusDialogRoom = signal<RoomListRow | null>(null);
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
  readonly page = signal(1);
  readonly pageSize = signal(20);
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  roomDraft: RoomDraft = this.emptyRoom();
  editingRoom: RoomListRow | null = null;

  readonly filterBuildings = computed(() => this.availableBuildings(this.hotelFilter()));
  readonly filterFloors = computed(() => {
    const hotelId = this.hotelFilter();
    const buildingId = this.buildingFilter();
    return this.availableFloors(hotelId, buildingId);
  });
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

  readonly pagedRows = computed(() => {
    const start = (this.page() - 1) * this.pageSize();
    return this.filteredRows().slice(start, start + this.pageSize());
  });

  constructor() {
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
    if (this.toastTimer) {
      clearTimeout(this.toastTimer);
    }
  }

  load() {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      hotels: this.hotelsApi.listHotels({ page: 1, size: 100 }),
      bedTypes: this.roomApi.listBedTypes({ page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
      viewTypes: this.roomApi.listRoomViewTypes({ page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
    }).subscribe({
      next: result => {
        this.hotels.set(result.hotels.items);
        this.bedTypes.set(result.bedTypes.items);
        this.roomViewTypes.set(result.viewTypes.items);
        if (result.hotels.items.length === 0) {
          this.resetHotelScopedData();
          this.registerShellFilters();
          this.loading.set(false);
          return;
        }

        const detailRequests = result.hotels.items.map(hotel => this.loadHotelDetails(hotel.hotelId));
        forkJoin(detailRequests).subscribe({
          next: details => {
            const buildings = new Map<string, BuildingSelector[]>();
            const floors = new Map<string, FloorMaster[]>();
            const roomTypes = new Map<string, RoomTypeMaster[]>();
            const rows: RoomListRow[] = [];

            result.hotels.items.forEach((hotel, index) => {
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
            this.ensureDraftHotel();
            this.registerShellFilters();
            this.loading.set(false);
          },
          error: () => {
            this.error.set(this.t('roomMaster.couldNotLoadRoomDetails', 'Could not load room details.'));
            this.loading.set(false);
          },
        });
      },
      error: () => {
        this.error.set(this.t('roomMaster.couldNotLoadRoomSetupData', 'Could not load room setup data.'));
        this.loading.set(false);
      },
    });
  }

  changeHotelFilter(hotelId: string) {
    this.hotelFilter.set(hotelId);
    this.buildingFilter.set(0);
    this.floorFilter.set(0);
    this.roomTypeFilter.set('');
    this.resetListPage();
    this.registerShellFilters();
  }

  changeBuildingFilter(buildingId: number) {
    this.buildingFilter.set(Number(buildingId) || 0);
    this.floorFilter.set(0);
    this.resetListPage();
    this.registerShellFilters();
  }

  changePage(event: AmenityPageEvent) {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
  }

  resetListPage() {
    this.page.set(1);
  }

  changeDraftHotel(hotelId: string) {
    if (this.editingRoom) return;
    this.roomDraft = this.emptyRoom(hotelId);
  }

  changeDraftBuilding(buildingId: number) {
    this.roomDraft.buildingId = Number(buildingId) || 0;
    this.roomDraft.floorId = this.firstFloorId(this.roomDraft.hotelId, this.roomDraft.buildingId);
  }

  draftBuildings() {
    return this.availableBuildings(this.roomDraft.hotelId);
  }

  draftFloors() {
    return this.availableFloors(this.roomDraft.hotelId, this.roomDraft.buildingId);
  }

  draftRoomTypes() {
    return this.availableRoomTypes(this.roomDraft.hotelId);
  }

  openDialog(room: RoomListRow | null = null) {
    if (room) {
      this.editingRoom = room;
      this.roomDraft = {
        hotelId: room.hotelId,
        buildingId: room.buildingId,
        floorId: room.floorId,
        roomTypeId: room.roomTypeId,
        roomNumber: room.roomNumber,
        roomName: room.roomName ?? '',
        roomDisplayName: room.roomDisplayName ?? '',
        roomDescription: room.roomDescription ?? '',
        bedTypeId: room.bedTypeId ?? null,
        roomViewTypeId: room.roomViewTypeId ?? null,
        phoneExtension: room.phoneExtension ?? '',
        keyCardNumber: room.keyCardNumber ?? '',
        areaSqFt: room.areaSqFt ?? null,
        areaSqMtr: room.areaSqMtr ?? null,
        smokingAllowed: room.smokingAllowed,
        extraBedAllowed: room.extraBedAllowed,
        maxExtraBeds: room.maxExtraBeds,
        occupancyStatus: room.occupancyStatus,
        housekeepingStatus: room.housekeepingStatus,
        maintenanceStatus: room.maintenanceStatus,
        operationalStatus: room.operationalStatus,
        isAvailableForBooking: room.isAvailableForBooking,
        isFeatured: room.isFeatured,
        displayOrder: room.displayOrder,
        remarks: room.remarks ?? '',
      };
    } else {
      this.editingRoom = null;
      const hotelId = this.hotelFilter() || this.hotels()[0]?.hotelId || '';
      this.roomDraft = this.emptyRoom(hotelId);
    }

    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm(this.t('roomMaster.discardUnsavedRoomChanges', 'Discard unsaved room changes?'))) return;
    this.dialogOpen.set(false);
    this.cancelRoomEdit();
  }

  saveRoom() {
    const hotelId = this.roomDraft.hotelId;
    const request = this.normalizedRoom(this.roomDraft);
    const validationMessage = this.validateRoom(hotelId, request);
    if (validationMessage) {
      this.showToast(validationMessage, 'error', 4200);
      return;
    }

    this.saving.set(true);
    const successMessage = this.editingRoom
      ? this.t('roomMaster.roomUpdated', 'Room updated.')
      : this.t('roomMaster.roomAdded', 'Room added.');
    const request$: Observable<unknown> = this.editingRoom
      ? this.roomApi.updateRoom(hotelId, this.editingRoom.roomId, request)
      : this.roomApi.createRoom(hotelId, request);

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.cancelRoomEdit();
        this.showToast(successMessage);
        this.refreshHotelDetails(hotelId);
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomMaster.roomSaveFailed', 'Room save failed. Please verify required fields.')), 'error', 4200);
      },
    });
  }

  removeRoom(room: RoomListRow) {
    if (!window.confirm(this.t('roomMaster.deleteRoomConfirm', 'Delete room {roomNumber}?', { roomNumber: room.roomNumber }))) return;

    this.saving.set(true);
    this.roomApi.deleteRoom(room.hotelId, room.roomId).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast(this.t('roomMaster.roomDeleted', 'Room deleted.'));
        this.refreshHotelDetails(room.hotelId);
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomMaster.roomDeleteFailed', 'Room delete failed.')), 'error', 4200);
      },
    });
  }

  openStatusDialog(room: RoomListRow) {
    this.statusDialogRoom.set(room);
  }

  openPhotos(room: RoomListRow) {
    void this.router.navigate(['../photo-upload'], {
      relativeTo: this.route,
      queryParams: { hotelId: room.hotelId, roomId: room.roomId },
    });
  }

  openAmenities(room: RoomListRow) {
    void this.router.navigate(['../amenities'], {
      relativeTo: this.route,
      queryParams: { roomId: room.roomId },
    });
  }

  handleStatusSaved(result: { hotelId: string }) {
    this.statusDialogRoom.set(null);
    this.showToast(this.t('roomStatusUpdate.statusUpdated', 'Room status updated.'));
    this.refreshHotelDetails(result.hotelId);
  }

  cancelRoomEdit() {
    const hotelId = this.hotelFilter() || this.roomDraft.hotelId || this.hotels()[0]?.hotelId || '';
    this.editingRoom = null;
    this.roomDraft = this.emptyRoom(hotelId);
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private loadHotelDetails(hotelId: string) {
    return forkJoin({
      buildings: this.roomApi.listBuildings(hotelId),
      floors: this.roomApi.listFloors(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
      roomTypes: this.roomApi.listRoomTypes(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
      rooms: this.roomApi.listRooms(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
    });
  }

  private refreshHotelDetails(hotelId: string) {
    if (!hotelId) {
      this.load();
      return;
    }

    this.loading.set(true);
    this.loadHotelDetails(hotelId).subscribe({
      next: detail => {
        const hotel = this.hotels().find(item => item.hotelId === hotelId);
        const buildings = new Map(this.buildingsByHotel());
        const floors = new Map(this.floorsByHotel());
        const roomTypes = new Map(this.roomTypesByHotel());
        const rows = this.rows().filter(row => row.hotelId !== hotelId);

        buildings.set(hotelId, detail.buildings);
        floors.set(hotelId, detail.floors.items);
        roomTypes.set(hotelId, detail.roomTypes.items);
        rows.push(
          ...detail.rooms.items.map(room => ({
            ...room,
            hotelCode: hotel?.hotelCode ?? '',
            rowKey: `${hotelId}:${room.roomId}`,
          }))
        );

        this.buildingsByHotel.set(buildings);
        this.floorsByHotel.set(floors);
        this.roomTypesByHotel.set(roomTypes);
        this.rows.set(this.sortRows(rows));
        this.ensureDraftHotel();
        this.registerShellFilters();
        this.loading.set(false);
      },
      error: () => {
        this.error.set(this.t('roomMaster.couldNotLoadRoomDetails', 'Could not load room details.'));
        this.loading.set(false);
      },
    });
  }

  private resetHotelScopedData() {
    this.rows.set([]);
    this.buildingsByHotel.set(new Map());
    this.floorsByHotel.set(new Map());
    this.roomTypesByHotel.set(new Map());
    this.roomDraft = this.emptyRoom();
  }

  private ensureDraftHotel() {
    if (!this.roomDraft.hotelId && this.hotels()[0]) {
      this.roomDraft = this.emptyRoom(this.hotels()[0].hotelId);
    }
  }

  private emptyRoom(hotelId = ''): RoomDraft {
    const buildingId = this.firstBuildingId(hotelId);
    return {
      hotelId,
      buildingId,
      floorId: this.firstFloorId(hotelId, buildingId),
      roomTypeId: this.firstRoomTypeId(hotelId),
      roomNumber: '',
      roomName: '',
      roomDisplayName: '',
      roomDescription: '',
      bedTypeId: null,
      roomViewTypeId: null,
      phoneExtension: '',
      keyCardNumber: '',
      areaSqFt: null,
      areaSqMtr: null,
      smokingAllowed: false,
      extraBedAllowed: false,
      maxExtraBeds: 0,
      occupancyStatus: 'Vacant',
      housekeepingStatus: 'Clean',
      maintenanceStatus: 'None',
      operationalStatus: 'Active',
      isAvailableForBooking: true,
      isFeatured: false,
      displayOrder: this.nextDisplayOrder(hotelId),
      remarks: '',
    };
  }

  private normalizedRoom(room: RoomDraft): UpsertRoomMasterRequest {
    return {
      hotelId: room.hotelId,
      buildingId: Number(room.buildingId) || 0,
      floorId: Number(room.floorId) || 0,
      roomTypeId: room.roomTypeId,
      roomNumber: room.roomNumber.trim(),
      roomName: room.roomName?.trim() || undefined,
      roomDisplayName: room.roomDisplayName?.trim() || undefined,
      roomDescription: room.roomDescription?.trim() || undefined,
      bedTypeId: room.bedTypeId ? Number(room.bedTypeId) : null,
      roomViewTypeId: room.roomViewTypeId ? Number(room.roomViewTypeId) : null,
      phoneExtension: room.phoneExtension?.trim() || undefined,
      keyCardNumber: room.keyCardNumber?.trim() || undefined,
      areaSqFt: nullableNumber(room.areaSqFt),
      areaSqMtr: nullableNumber(room.areaSqMtr),
      smokingAllowed: Boolean(room.smokingAllowed),
      extraBedAllowed: Boolean(room.extraBedAllowed),
      maxExtraBeds: Math.max(0, Number(room.maxExtraBeds ?? 0)),
      occupancyStatus: this.validStatus(room.occupancyStatus, OCCUPANCY_STATUSES),
      housekeepingStatus: this.validStatus(room.housekeepingStatus, HOUSEKEEPING_STATUSES),
      maintenanceStatus: this.validStatus(room.maintenanceStatus, MAINTENANCE_STATUSES),
      operationalStatus: this.validStatus(room.operationalStatus, OPERATIONAL_STATUSES),
      isAvailableForBooking: Boolean(room.isAvailableForBooking),
      isFeatured: Boolean(room.isFeatured),
      displayOrder: Math.max(0, Number(room.displayOrder ?? 0)),
      remarks: room.remarks?.trim() || undefined,
    };
  }

  private validateRoom(hotelId: string, request: UpsertRoomMasterRequest) {
    if (!hotelId) return this.t('roomMaster.validation.hotelRequired', 'Hotel is required.');
    if (!request.buildingId) return this.t('roomMaster.validation.buildingRequired', 'Building / Wing is required.');
    if (!request.floorId) return this.t('roomMaster.validation.floorRequired', 'Floor is required.');
    if (!request.roomTypeId) return this.t('roomMaster.validation.roomTypeRequired', 'Room type is required.');
    if (!request.roomNumber) return this.t('roomMaster.validation.roomNumberRequired', 'Room number is required.');
    if (request.areaSqFt !== null && request.areaSqFt !== undefined && request.areaSqFt <= 0) return this.t('roomMaster.validation.areaSqFtPositive', 'Area sq ft must be greater than zero.');
    if (request.areaSqMtr !== null && request.areaSqMtr !== undefined && request.areaSqMtr <= 0) return this.t('roomMaster.validation.areaSqMtrPositive', 'Area sq mtr must be greater than zero.');
    return null;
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

  private firstBuildingId(hotelId: string) {
    return this.availableBuildings(hotelId)[0]?.id ?? 0;
  }

  private firstFloorId(hotelId: string, buildingId: number) {
    return this.availableFloors(hotelId, buildingId)[0]?.id ?? 0;
  }

  private firstRoomTypeId(hotelId: string) {
    return this.availableRoomTypes(hotelId)[0]?.roomTypeId ?? '';
  }

  private nextDisplayOrder(hotelId: string) {
    const rooms = this.rows().filter(row => row.hotelId === hotelId);
    return rooms.length ? Math.max(...rooms.map(row => Number(row.displayOrder ?? 0))) + 1 : 0;
  }

  private validStatus(value: string, allowed: string[]) {
    return allowed.find(status => status === value) ?? allowed[0];
  }

  private registerShellFilters(): void {
    const config = this.roomShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private roomShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'room-setup-rooms',
      title: this.t('roomMaster.filtersTitle', 'Room filters'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
        },
        {
          id: 'buildingId',
          label: this.t('roomMaster.building', 'Building'),
          type: 'select',
          options: this.buildingOptions(),
        },
        {
          id: 'floorId',
          label: this.t('roomMaster.floor', 'Floor'),
          type: 'select',
          options: this.floorOptions(),
        },
        {
          id: 'roomTypeId',
          label: this.t('master.roomType', 'Room Type'),
          type: 'select',
          options: this.roomTypeOptions(),
          width: 'lg',
        },
        {
          id: 'occupancyStatus',
          label: this.t('roomMaster.occupancy', 'Occupancy'),
          type: 'select',
          options: this.statusOptions('occupancy', this.occupancyStatuses, this.t('roomMaster.allOccupancy', 'All occupancy')),
        },
        {
          id: 'housekeepingStatus',
          label: this.t('roomMaster.housekeeping', 'Housekeeping'),
          type: 'select',
          options: this.statusOptions('housekeeping', this.housekeepingStatuses, this.t('roomMaster.allHousekeeping', 'All housekeeping')),
        },
        {
          id: 'maintenanceStatus',
          label: this.t('roomMaster.maintenance', 'Maintenance'),
          type: 'select',
          options: this.statusOptions('maintenance', this.maintenanceStatuses, this.t('roomMaster.allMaintenance', 'All maintenance')),
        },
        {
          id: 'operationalStatus',
          label: this.t('roomMaster.operational', 'Operational'),
          type: 'select',
          options: this.statusOptions('operational', this.operationalStatuses, this.t('roomMaster.allOperational', 'All operational')),
        },
        {
          id: 'isAvailableForBooking',
          label: this.t('roomMaster.booking', 'Booking'),
          type: 'select',
          options: [
            { label: this.t('roomMaster.allBooking', 'All booking'), value: '' },
            { label: this.t('roomMaster.available', 'Available'), value: 'yes' },
            { label: this.t('roomMaster.notAvailable', 'Not available'), value: 'no' },
          ],
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelFilter(),
      buildingId: this.buildingFilter() ? String(this.buildingFilter()) : '',
      floorId: this.floorFilter() ? String(this.floorFilter()) : '',
      roomTypeId: this.roomTypeFilter(),
      occupancyStatus: this.occupancyFilter(),
      housekeepingStatus: this.housekeepingFilter(),
      maintenanceStatus: this.maintenanceFilter(),
      operationalStatus: this.operationalFilter(),
      isAvailableForBooking: this.availableFilter(),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const nextHotelId = values['hotelId'] || '';
    const hotelChanged = nextHotelId !== this.hotelFilter();
    const nextBuildingId = hotelChanged ? 0 : numberFilter(values['buildingId']);
    const buildingChanged = nextBuildingId !== this.buildingFilter();

    this.hotelFilter.set(nextHotelId);
    this.buildingFilter.set(nextBuildingId);
    this.floorFilter.set(hotelChanged || buildingChanged ? 0 : numberFilter(values['floorId']));
    this.roomTypeFilter.set(hotelChanged ? '' : values['roomTypeId'] || '');
    this.occupancyFilter.set(values['occupancyStatus'] || '');
    this.housekeepingFilter.set(values['housekeepingStatus'] || '');
    this.maintenanceFilter.set(values['maintenanceStatus'] || '');
    this.operationalFilter.set(values['operationalStatus'] || '');
    this.availableFilter.set(values['isAvailableForBooking'] || '');
    this.resetListPage();
    this.registerShellFilters();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allHotels', 'All hotels'), value: '' },
      ...this.hotels().map(hotel => ({ label: hotel.hotelName, value: hotel.hotelId })),
    ];
  }

  private buildingOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('roomMaster.allBuildings', 'All buildings'), value: '' },
      ...this.filterBuildings().map(building => ({ label: building.buildingName, value: String(building.id) })),
    ];
  }

  private floorOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('roomMaster.allFloors', 'All floors'), value: '' },
      ...this.filterFloors().map(floor => ({ label: floor.floorName, value: String(floor.id) })),
    ];
  }

  private roomTypeOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.allRoomTypes', 'All room types'), value: '' },
      ...this.filterRoomTypes().map(roomType => ({ label: roomType.roomTypeName, value: roomType.roomTypeId })),
    ];
  }

  private statusOptions(group: string, statuses: string[], allLabel: string): ShellTopFilterOption[] {
    return [
      { label: allLabel, value: '' },
      ...statuses.map(status => ({ label: this.t(this.statusTranslationKey(group, status), status), value: status })),
    ];
  }

  statusTranslationKey(group: string, status: string) {
    return `roomStatus.${group}.${status}`;
  }

  private sortRows(rows: RoomListRow[]) {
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

function nullableNumber(value: number | string | null | undefined) {
  if (value === null || value === undefined || String(value) === '') return null;
  return Number(value);
}

function numberFilter(value: string | undefined) {
  return Number(value || 0) || 0;
}
