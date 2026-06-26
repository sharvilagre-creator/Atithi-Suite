import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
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
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

interface RoomDraft extends UpsertRoomMasterRequest {
  hotelId: string;
}

const OCCUPANCY_STATUSES = ['Vacant', 'Occupied', 'Reserved', 'DueIn', 'DueOut', 'CheckedOut'];
const HOUSEKEEPING_STATUSES = ['Clean', 'Dirty', 'InCleaning', 'Inspected', 'Blocked'];
const MAINTENANCE_STATUSES = ['None', 'UnderMaintenance', 'OutOfService', 'OutOfOrder'];
const OPERATIONAL_STATUSES = ['Active', 'Inactive'];

@Component({
  selector: 'app-room-form',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityToastComponent, PmsScreenLoaderComponent],
  styleUrl: './room-list.component.css',
  template: `
    <section class="amenity-panel room-list-panel">
      <header class="amenity-panel-toolbar room-toolbar">
        <h2 class="amenity-modal-title">{{ roomId() ? ('roomMaster.editRoom' | t) : ('roomMaster.addRoom' | t) }}</h2>
        <section class="toolbar-actions">
          <button class="amenity-cancel-button" type="button" (click)="back()">{{ 'common.cancel' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="toast.set(null)" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomMaster.loadingRooms' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomMaster.roomSaveFailed' | t" [message]="error()!" />
      } @else {
        <form class="amenity-dialog-form" #roomForm="ngForm" (ngSubmit)="save()">
          <section class="amenity-modal-body">
            <section class="room-dialog-grid">
              <label class="amenity-field">
                <span>{{ 'master.hotel' | t }} <b>*</b></span>
                <select class="amenity-select" name="hotelId" required [disabled]="!!roomId()" [(ngModel)]="roomDraft.hotelId" (ngModelChange)="changeHotel($event)">
                  <option value="">{{ 'master.selectHotel' | t }}</option>
                  @for (hotel of hotels(); track hotel.hotelId) {
                    <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.buildingWing' | t }} <b>*</b></span>
                <select class="amenity-select" name="buildingId" required [(ngModel)]="roomDraft.buildingId" (ngModelChange)="changeBuilding($event)">
                  <option [ngValue]="0">{{ 'roomMaster.selectBuildingWing' | t }}</option>
                  @for (building of buildings(); track building.id) {
                    <option [ngValue]="building.id">{{ building.buildingName }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.floor' | t }} <b>*</b></span>
                <select class="amenity-select" name="floorId" required [(ngModel)]="roomDraft.floorId">
                  <option [ngValue]="0">{{ 'roomMaster.selectFloor' | t }}</option>
                  @for (floor of floorsForBuilding(); track floor.id) {
                    <option [ngValue]="floor.id">{{ floor.floorName }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'master.roomType' | t }} <b>*</b></span>
                <select class="amenity-select" name="roomTypeId" required [(ngModel)]="roomDraft.roomTypeId">
                  <option value="">{{ 'master.selectRoomType' | t }}</option>
                  @for (roomType of roomTypes(); track roomType.roomTypeId) {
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
                    <option [value]="status">{{ status }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.housekeepingStatus' | t }} <b>*</b></span>
                <select class="amenity-select" name="housekeepingStatus" required [(ngModel)]="roomDraft.housekeepingStatus">
                  @for (status of housekeepingStatuses; track status) {
                    <option [value]="status">{{ status }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.maintenanceStatus' | t }} <b>*</b></span>
                <select class="amenity-select" name="maintenanceStatus" required [(ngModel)]="roomDraft.maintenanceStatus">
                  @for (status of maintenanceStatuses; track status) {
                    <option [value]="status">{{ status }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.operationalStatus' | t }} <b>*</b></span>
                <select class="amenity-select" name="operationalStatus" required [(ngModel)]="roomDraft.operationalStatus">
                  @for (status of operationalStatuses; track status) {
                    <option [value]="status">{{ status }}</option>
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
            <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="back()">{{ 'common.cancel' | t }}</button>
            <button class="amenity-primary-button" type="submit" [disabled]="saving()">{{ 'common.save' | t }}</button>
          </footer>
        </form>
      }
    </section>
  `,
})
export class RoomFormComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  readonly operationalStatuses = OPERATIONAL_STATUSES;
  readonly roomId = signal<string | null>(null);
  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly bedTypes = signal<BedType[]>([]);
  readonly roomViewTypes = signal<RoomViewType[]>([]);
  readonly buildings = signal<BuildingSelector[]>([]);
  readonly floors = signal<FloorMaster[]>([]);
  readonly roomTypes = signal<RoomTypeMaster[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);

  roomDraft: RoomDraft = this.emptyRoom('');

  constructor() {
    this.roomId.set(this.route.snapshot.paramMap.get('roomId'));
    this.loadReferenceData();
  }

  floorsForBuilding() {
    return this.floors().filter(floor => !this.roomDraft.buildingId || floor.buildingId === this.roomDraft.buildingId);
  }

  changeHotel(hotelId: string) {
    if (this.roomId()) return;
    this.roomDraft = this.emptyRoom(hotelId);
    if (hotelId) this.loadHotelSetup(hotelId);
  }

  changeBuilding(buildingId: number) {
    this.roomDraft.buildingId = Number(buildingId) || 0;
    this.roomDraft.floorId = this.floorsForBuilding()[0]?.id ?? 0;
  }

  save() {
    const validation = this.validate();
    if (validation) {
      this.toast.set({ message: validation, type: 'error' });
      return;
    }

    this.saving.set(true);
    const hotelId = this.roomDraft.hotelId;
    const request = this.normalizedRequest();
    const save$: Observable<unknown> = this.roomId()
      ? this.roomApi.updateRoom(hotelId, this.roomId()!, request)
      : this.roomApi.createRoom(hotelId, request);

    save$.subscribe({
      next: () => this.back(),
      error: error => {
        this.saving.set(false);
        this.toast.set({
          message: roomSetupErrorMessage(error, this.t('roomMaster.roomSaveFailed', 'Room save failed. Please verify required fields.')),
          type: 'error',
        });
      },
    });
  }

  back() {
    void this.router.navigate(this.roomId() ? ['../../'] : ['../'], { relativeTo: this.route });
  }

  private loadReferenceData() {
    this.loading.set(true);
    forkJoin({
      hotels: this.hotelsApi.listHotels({ page: 1, size: 100 }),
      bedTypes: this.roomApi.listBedTypes({ page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
      viewTypes: this.roomApi.listRoomViewTypes({ page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
    }).subscribe({
      next: result => {
        this.hotels.set(result.hotels.items);
        this.bedTypes.set(result.bedTypes.items);
        this.roomViewTypes.set(result.viewTypes.items);
        const roomId = this.roomId();
        if (roomId) {
          this.loadRoom(roomId);
          return;
        }

        const hotelId = result.hotels.items[0]?.hotelId ?? '';
        this.roomDraft = this.emptyRoom(hotelId);
        if (hotelId) this.loadHotelSetup(hotelId);
        else this.loading.set(false);
      },
      error: () => {
        this.error.set(this.t('roomMaster.couldNotLoadRoomSetupData', 'Could not load room setup data.'));
        this.loading.set(false);
      },
    });
  }

  private loadRoom(roomId: string) {
    this.roomApi.getRoom(roomId).subscribe({
      next: room => this.loadHotelSetup(room.hotelId, () => {
        this.roomDraft = this.fromRoom(room);
      }),
      error: () => {
        this.error.set(this.t('roomMaster.unableToLoadRooms', 'Unable to load rooms.'));
        this.loading.set(false);
      },
    });
  }

  private loadHotelSetup(hotelId: string, afterLoad?: () => void) {
    this.loading.set(true);
    forkJoin({
      buildings: this.roomApi.listBuildings(hotelId),
      floors: this.roomApi.listFloors(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
      roomTypes: this.roomApi.listRoomTypes(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
    }).subscribe({
      next: result => {
        this.buildings.set(result.buildings);
        this.floors.set(result.floors.items);
        this.roomTypes.set(result.roomTypes.items);
        if (!this.roomDraft.buildingId) this.roomDraft.buildingId = result.buildings[0]?.id ?? 0;
        if (!this.roomDraft.floorId) this.roomDraft.floorId = this.floorsForBuilding()[0]?.id ?? result.floors.items[0]?.id ?? 0;
        if (!this.roomDraft.roomTypeId) this.roomDraft.roomTypeId = result.roomTypes.items[0]?.roomTypeId ?? '';
        afterLoad?.();
        this.loading.set(false);
      },
      error: () => {
        this.error.set(this.t('roomMaster.couldNotLoadRoomDetails', 'Could not load room details.'));
        this.loading.set(false);
      },
    });
  }

  private validate() {
    if (!this.roomDraft.hotelId) return this.t('master.selectHotel', 'Select hotel.');
    if (!this.roomDraft.buildingId) return this.t('roomMaster.selectBuildingWing', 'Select Building / Wing.');
    if (!this.roomDraft.floorId) return this.t('roomMaster.selectFloor', 'Select Floor.');
    if (!this.roomDraft.roomTypeId) return this.t('master.selectRoomType', 'Select Room Type.');
    if (!this.roomDraft.roomNumber.trim()) return this.t('roomMaster.roomNumberRequired', 'Room number is required.');
    if ((this.roomDraft.maxExtraBeds ?? 0) < 0) return this.t('roomMaster.maxExtraBedsInvalid', 'Max extra beds cannot be negative.');
    return null;
  }

  private normalizedRequest(): UpsertRoomMasterRequest {
    return {
      ...this.roomDraft,
      hotelId: this.roomDraft.hotelId,
      roomNumber: this.roomDraft.roomNumber.trim(),
      roomName: trimToNull(this.roomDraft.roomName),
      roomDisplayName: trimToNull(this.roomDraft.roomDisplayName),
      roomDescription: trimToNull(this.roomDraft.roomDescription),
      phoneExtension: trimToNull(this.roomDraft.phoneExtension),
      keyCardNumber: trimToNull(this.roomDraft.keyCardNumber),
      remarks: trimToNull(this.roomDraft.remarks),
      maxExtraBeds: this.roomDraft.extraBedAllowed ? Number(this.roomDraft.maxExtraBeds) || 0 : 0,
      displayOrder: Number(this.roomDraft.displayOrder) || 0,
    };
  }

  private fromRoom(room: RoomMaster): RoomDraft {
    return {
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
  }

  private emptyRoom(hotelId: string): RoomDraft {
    return {
      hotelId,
      buildingId: 0,
      floorId: 0,
      roomTypeId: '',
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
      displayOrder: 0,
      remarks: '',
    };
  }

  private t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}

function trimToNull(value: string | null | undefined) {
  const trimmed = value?.trim();
  return trimmed ? trimmed : null;
}
