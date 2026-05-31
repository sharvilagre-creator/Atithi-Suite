import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type {
  BedType,
  BulkRoomCreateRequest,
  BuildingSelector,
  FloorMaster,
  RoomMaster,
  RoomTypeMaster,
  RoomViewType,
} from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

const OCCUPANCY_STATUSES = ['Vacant', 'Occupied', 'Reserved', 'DueIn', 'DueOut', 'CheckedOut'];
const HOUSEKEEPING_STATUSES = ['Clean', 'Dirty', 'InCleaning', 'Inspected', 'Blocked'];
const MAINTENANCE_STATUSES = ['None', 'UnderMaintenance', 'OutOfService', 'OutOfOrder'];
const OPERATIONAL_STATUSES = ['Active', 'Inactive'];

interface BulkRoomDraft {
  hotelId: string;
  buildingId: number;
  floorId: number;
  roomTypeId: string;
  bedTypeId: number | null;
  roomViewTypeId: number | null;
  roomNumberPrefix: string;
  roomNumberSuffix: string;
  startNumber: number;
  endNumber: number;
  numberPadding: number;
  roomNamePrefix: string;
  roomDisplayNamePrefix: string;
  roomDescription: string;
  phoneExtensionPrefix: string;
  keyCardPrefix: string;
  areaSqFt: number | null;
  areaSqMtr: number | null;
  smokingAllowed: boolean;
  extraBedAllowed: boolean;
  maxExtraBeds: number;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: boolean;
  isFeatured: boolean;
  displayOrderStart: number;
  remarks: string;
}

interface PreviewRoom {
  roomNumber: string;
  roomName: string;
  roomDisplayName: string;
  displayOrder: number;
  exists: boolean;
}

@Component({
  selector: 'app-bulk-room-creation',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityToastComponent],
  styleUrl: './bulk-room-creation.component.css',
  template: `
    <section class="amenity-panel bulk-room-panel">
      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      <section class="bulk-room-layout">
        <form class="bulk-room-form" #bulkForm="ngForm" (ngSubmit)="createRooms()">
          <header class="bulk-command-bar">
            <section class="bulk-command-summary">
              <strong>{{ requestedCount() }} {{ 'bulkRoom.previewCount' | t }}</strong>
              <span>{{ readyPreviewCount() }} {{ 'bulkRoom.ready' | t }} · {{ duplicatePreviewCount() }} {{ 'bulkRoom.exists' | t }}</span>
            </section>
            <button class="amenity-primary-button" type="submit" [disabled]="loading() || saving() || previewRows().length === 0">
              {{ saving() ? ('common.loading' | t) : ('bulkRoom.createRooms' | t) }}
            </button>
          </header>

          <section class="bulk-section">
            <h4>{{ 'bulkRoom.setup' | t }}</h4>
            <section class="bulk-grid">
              <label class="amenity-field">
                <span>{{ 'master.hotel' | t }} <b>*</b></span>
                <select class="amenity-select" name="hotelId" required [(ngModel)]="draft.hotelId" (ngModelChange)="changeHotel($event)">
                  <option value="">{{ 'master.selectHotel' | t }}</option>
                  @for (hotel of hotels(); track hotel.hotelId) {
                    <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.buildingWing' | t }} <b>*</b></span>
                <select class="amenity-select" name="buildingId" required [(ngModel)]="draft.buildingId" (ngModelChange)="changeBuilding($event)">
                  <option [ngValue]="0">{{ 'roomMaster.selectBuildingWing' | t }}</option>
                  @for (building of buildings(); track building.id) {
                    <option [ngValue]="building.id">{{ building.buildingName }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.floor' | t }} <b>*</b></span>
                <select class="amenity-select" name="floorId" required [(ngModel)]="draft.floorId">
                  <option [ngValue]="0">{{ 'roomMaster.selectFloor' | t }}</option>
                  @for (floor of floorsForBuilding(); track floor.id) {
                    <option [ngValue]="floor.id">{{ floor.floorName }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'master.roomType' | t }} <b>*</b></span>
                <select class="amenity-select" name="roomTypeId" required [(ngModel)]="draft.roomTypeId">
                  <option value="">{{ 'master.selectRoomType' | t }}</option>
                  @for (roomType of roomTypes(); track roomType.roomTypeId) {
                    <option [value]="roomType.roomTypeId">{{ roomType.roomTypeName }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.bedType' | t }}</span>
                <select class="amenity-select" name="bedTypeId" [(ngModel)]="draft.bedTypeId">
                  <option [ngValue]="null">{{ 'roomMaster.selectBedType' | t }}</option>
                  @for (bedType of bedTypes(); track bedType.id) {
                    <option [ngValue]="bedType.id">{{ bedType.bedTypeName }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.roomViewType' | t }}</span>
                <select class="amenity-select" name="roomViewTypeId" [(ngModel)]="draft.roomViewTypeId">
                  <option [ngValue]="null">{{ 'roomMaster.selectViewType' | t }}</option>
                  @for (viewType of roomViewTypes(); track viewType.id) {
                    <option [ngValue]="viewType.id">{{ viewType.viewTypeName }}</option>
                  }
                </select>
              </label>
            </section>
          </section>

          <section class="bulk-section">
            <h4>{{ 'bulkRoom.numbering' | t }}</h4>
            <section class="bulk-grid">
              <label class="amenity-field">
                <span>{{ 'bulkRoom.prefix' | t }}</span>
                <input class="amenity-input" name="roomNumberPrefix" maxlength="20" [(ngModel)]="draft.roomNumberPrefix" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.startNumber' | t }} <b>*</b></span>
                <input class="amenity-input" type="number" min="0" name="startNumber" required [(ngModel)]="draft.startNumber" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.endNumber' | t }} <b>*</b></span>
                <input class="amenity-input" type="number" min="0" name="endNumber" required [(ngModel)]="draft.endNumber" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.padding' | t }}</span>
                <input class="amenity-input" type="number" min="0" max="10" name="numberPadding" [(ngModel)]="draft.numberPadding" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.suffix' | t }}</span>
                <input class="amenity-input" name="roomNumberSuffix" maxlength="20" [(ngModel)]="draft.roomNumberSuffix" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.displayOrderStart' | t }}</span>
                <input class="amenity-input" type="number" min="0" name="displayOrderStart" [(ngModel)]="draft.displayOrderStart" />
              </label>
            </section>
          </section>

          <section class="bulk-section">
            <h4>{{ 'bulkRoom.defaults' | t }}</h4>
            <section class="bulk-grid">
              <label class="amenity-field">
                <span>{{ 'bulkRoom.roomNamePrefix' | t }}</span>
                <input class="amenity-input" name="roomNamePrefix" maxlength="60" [(ngModel)]="draft.roomNamePrefix" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.roomDisplayNamePrefix' | t }}</span>
                <input class="amenity-input" name="roomDisplayNamePrefix" maxlength="80" [(ngModel)]="draft.roomDisplayNamePrefix" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.phoneExtensionPrefix' | t }}</span>
                <input class="amenity-input" name="phoneExtensionPrefix" maxlength="10" [(ngModel)]="draft.phoneExtensionPrefix" />
              </label>
              <label class="amenity-field">
                <span>{{ 'bulkRoom.keyCardPrefix' | t }}</span>
                <input class="amenity-input" name="keyCardPrefix" maxlength="20" [(ngModel)]="draft.keyCardPrefix" />
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.areaSqFt' | t }}</span>
                <input class="amenity-input" type="number" min="0" step="0.01" name="areaSqFt" [(ngModel)]="draft.areaSqFt" />
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.areaSqMtr' | t }}</span>
                <input class="amenity-input" type="number" min="0" step="0.01" name="areaSqMtr" [(ngModel)]="draft.areaSqMtr" />
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.occupancyStatus' | t }}</span>
                <select class="amenity-select" name="occupancyStatus" [(ngModel)]="draft.occupancyStatus">
                  @for (status of occupancyStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('occupancy', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.housekeepingStatus' | t }}</span>
                <select class="amenity-select" name="housekeepingStatus" [(ngModel)]="draft.housekeepingStatus">
                  @for (status of housekeepingStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('housekeeping', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.maintenanceStatus' | t }}</span>
                <select class="amenity-select" name="maintenanceStatus" [(ngModel)]="draft.maintenanceStatus">
                  @for (status of maintenanceStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('maintenance', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.operationalStatus' | t }}</span>
                <select class="amenity-select" name="operationalStatus" [(ngModel)]="draft.operationalStatus">
                  @for (status of operationalStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('operational', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.maxExtraBeds' | t }}</span>
                <input class="amenity-input" type="number" min="0" name="maxExtraBeds" [(ngModel)]="draft.maxExtraBeds" />
              </label>
              <label class="amenity-field span-2">
                <span>{{ 'roomMaster.roomDescription' | t }}</span>
                <textarea class="amenity-input" rows="2" name="roomDescription" [(ngModel)]="draft.roomDescription"></textarea>
              </label>
              <label class="amenity-field span-2">
                <span>{{ 'master.remarks' | t }}</span>
                <textarea class="amenity-input" rows="2" name="remarks" [(ngModel)]="draft.remarks"></textarea>
              </label>
              <section class="bulk-checks span-2">
                <label><input type="checkbox" name="smokingAllowed" [(ngModel)]="draft.smokingAllowed" /> {{ 'roomMaster.smokingAllowed' | t }}</label>
                <label><input type="checkbox" name="extraBedAllowed" [(ngModel)]="draft.extraBedAllowed" /> {{ 'roomMaster.extraBedAllowed' | t }}</label>
                <label><input type="checkbox" name="isAvailableForBooking" [(ngModel)]="draft.isAvailableForBooking" /> {{ 'roomMaster.availableForBooking' | t }}</label>
                <label><input type="checkbox" name="isFeatured" [(ngModel)]="draft.isFeatured" /> {{ 'roomMaster.featured' | t }}</label>
              </section>
            </section>
          </section>

          <footer class="bulk-actions">
            <span class="bulk-count">{{ requestedCount() }} {{ 'bulkRoom.previewCount' | t }}</span>
            <button class="amenity-primary-button" type="submit" [disabled]="loading() || saving() || previewRows().length === 0">
              {{ saving() ? ('common.loading' | t) : ('bulkRoom.createRooms' | t) }}
            </button>
          </footer>
        </form>

        <section class="bulk-preview">
          <header class="bulk-preview-header">
            <h4>{{ 'bulkRoom.preview' | t }}</h4>
            @if (duplicatePreviewCount() > 0) {
              <span class="bulk-warning">{{ duplicatePreviewCount() }} {{ 'bulkRoom.alreadyExist' | t }}</span>
            }
          </header>
          <section class="amenity-table-wrap">
            <section class="amenity-table-scroll bulk-preview-scroll" tabindex="0" [attr.aria-label]="'bulkRoom.previewTable' | t">
              <table class="amenity-grid bulk-preview-grid">
                <thead>
                  <tr>
                    <th>{{ 'roomMaster.roomNumber' | t }}</th>
                    <th>{{ 'roomMaster.roomName' | t }}</th>
                    <th>{{ 'roomSetup.order' | t }}</th>
                    <th>{{ 'common.status' | t }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of previewRows(); track row.roomNumber) {
                    <tr [class.preview-existing]="row.exists">
                      <td><strong>{{ row.roomNumber }}</strong></td>
                      <td>{{ row.roomName || '-' }}</td>
                      <td>{{ row.displayOrder }}</td>
                      <td>
                        <span class="bulk-status" [class.existing]="row.exists">
                          {{ row.exists ? ('bulkRoom.exists' | t) : ('bulkRoom.ready' | t) }}
                        </span>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        </section>
      </section>
    </section>
  `,
})
export class BulkRoomCreationComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  readonly operationalStatuses = OPERATIONAL_STATUSES;
  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly buildings = signal<BuildingSelector[]>([]);
  readonly floors = signal<FloorMaster[]>([]);
  readonly roomTypes = signal<RoomTypeMaster[]>([]);
  readonly bedTypes = signal<BedType[]>([]);
  readonly roomViewTypes = signal<RoomViewType[]>([]);
  readonly existingRooms = signal<RoomMaster[]>([]);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  draft: BulkRoomDraft = this.emptyDraft();

  constructor() {
    this.load();
  }

  load() {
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
        const firstHotelId = result.hotels.items[0]?.hotelId ?? '';
        this.draft = this.emptyDraft(firstHotelId);
        if (firstHotelId) {
          this.loadHotelScope(firstHotelId);
        } else {
          this.loading.set(false);
        }
      },
      error: () => {
        this.loading.set(false);
        this.showToast(this.t('bulkRoom.loadFailed', 'Bulk room setup data could not be loaded.'), 'error', 4200);
      },
    });
  }

  changeHotel(hotelId: string) {
    this.draft = this.emptyDraft(hotelId);
    this.loadHotelScope(hotelId);
  }

  changeBuilding(buildingId: number) {
    this.draft.buildingId = Number(buildingId) || 0;
    this.draft.floorId = this.floorsForBuilding()[0]?.id ?? 0;
  }

  floorsForBuilding() {
    return this.floors().filter(floor => !this.draft.buildingId || floor.buildingId === this.draft.buildingId);
  }

  previewRows(): PreviewRoom[] {
    const start = Math.floor(Number(this.draft.startNumber));
    const end = Math.floor(Number(this.draft.endNumber));
    if (!Number.isFinite(start) || !Number.isFinite(end) || end < start) return [];

    const count = Math.min(end - start + 1, 200);
    const padding = Math.max(0, Math.min(10, Number(this.draft.numberPadding) || 0));
    const existing = new Set(this.existingRooms().map(room => room.roomNumber.toUpperCase()));
    return Array.from({ length: count }, (_, index) => {
      const number = start + index;
      const numeric = String(number).padStart(padding, '0');
      const roomNumber = `${this.draft.roomNumberPrefix || ''}${numeric}${this.draft.roomNumberSuffix || ''}`;
      return {
        roomNumber,
        roomName: this.generatedLabel(this.draft.roomNamePrefix, roomNumber),
        roomDisplayName: this.generatedLabel(this.draft.roomDisplayNamePrefix, roomNumber),
        displayOrder: Math.max(0, Number(this.draft.displayOrderStart) || 0) + index,
        exists: existing.has(roomNumber.toUpperCase()),
      };
    });
  }

  duplicatePreviewCount() {
    return this.previewRows().filter(row => row.exists).length;
  }

  readyPreviewCount() {
    return this.previewRows().filter(row => !row.exists).length;
  }

  requestedCount() {
    const start = Math.floor(Number(this.draft.startNumber));
    const end = Math.floor(Number(this.draft.endNumber));
    if (!Number.isFinite(start) || !Number.isFinite(end) || end < start) return 0;
    return end - start + 1;
  }

  createRooms() {
    const validation = this.validateDraft();
    if (validation) {
      this.showToast(validation, 'error', 4200);
      return;
    }

    const request = this.toRequest();
    this.saving.set(true);
    this.roomApi.bulkCreateRooms(this.draft.hotelId, request).subscribe({
      next: result => {
        this.saving.set(false);
        this.showToast(this.t('bulkRoom.createSummary', '{created} rooms created. {skipped} skipped.', {
          created: result.createdCount,
          skipped: result.skippedCount,
        }));
        this.loadHotelScope(this.draft.hotelId, false);
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('bulkRoom.createFailed', 'Bulk room creation failed.')), 'error', 4200);
      },
    });
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  statusTranslationKey(group: string, status: string) {
    return `roomStatus.${group}.${status}`;
  }

  private loadHotelScope(hotelId: string, showLoading = true) {
    if (!hotelId) return;
    if (showLoading) this.loading.set(true);
    forkJoin({
      buildings: this.roomApi.listBuildings(hotelId),
      floors: this.roomApi.listFloors(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
      roomTypes: this.roomApi.listRoomTypes(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc', status: 'Active' }),
      rooms: this.roomApi.listRooms(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
    }).subscribe({
      next: result => {
        this.buildings.set(result.buildings);
        this.floors.set(result.floors.items);
        this.roomTypes.set(result.roomTypes.items);
        this.existingRooms.set(result.rooms.items);
        this.ensureDraftScope();
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.showToast(this.t('bulkRoom.loadFailed', 'Bulk room setup data could not be loaded.'), 'error', 4200);
      },
    });
  }

  private ensureDraftScope() {
    if (!this.draft.buildingId) {
      this.draft.buildingId = this.buildings()[0]?.id ?? 0;
    }
    if (!this.draft.floorId) {
      this.draft.floorId = this.floorsForBuilding()[0]?.id ?? 0;
    }
    if (!this.draft.roomTypeId) {
      this.draft.roomTypeId = this.roomTypes()[0]?.roomTypeId ?? '';
    }
    this.draft.displayOrderStart = this.nextDisplayOrder();
  }

  private emptyDraft(hotelId = ''): BulkRoomDraft {
    return {
      hotelId,
      buildingId: 0,
      floorId: 0,
      roomTypeId: '',
      bedTypeId: null,
      roomViewTypeId: null,
      roomNumberPrefix: '',
      roomNumberSuffix: '',
      startNumber: 101,
      endNumber: 110,
      numberPadding: 0,
      roomNamePrefix: this.t('bulkRoom.defaultRoomPrefix', 'Room'),
      roomDisplayNamePrefix: this.t('bulkRoom.defaultRoomPrefix', 'Room'),
      roomDescription: '',
      phoneExtensionPrefix: '',
      keyCardPrefix: '',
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
      displayOrderStart: 0,
      remarks: '',
    };
  }

  private validateDraft() {
    if (!this.draft.hotelId) return this.t('roomMaster.validation.hotelRequired', 'Hotel is required.');
    if (!this.draft.buildingId) return this.t('roomMaster.validation.buildingRequired', 'Building / Wing is required.');
    if (!this.draft.floorId) return this.t('roomMaster.validation.floorRequired', 'Floor is required.');
    if (!this.draft.roomTypeId) return this.t('roomMaster.validation.roomTypeRequired', 'Room type is required.');
    if (!Number.isFinite(Number(this.draft.startNumber))) return this.t('bulkRoom.validation.startNumberRequired', 'Start number is required.');
    if (!Number.isFinite(Number(this.draft.endNumber))) return this.t('bulkRoom.validation.endNumberRequired', 'End number is required.');
    if (this.draft.startNumber < 0) return this.t('bulkRoom.validation.startNumber', 'Start number cannot be negative.');
    if (this.draft.endNumber < this.draft.startNumber) return this.t('bulkRoom.validation.endNumber', 'End number must be greater than or equal to start number.');
    if (this.requestedCount() > 200) return this.t('bulkRoom.validation.maxRooms', 'Create 200 rooms or fewer at a time.');
    if (this.previewRows().some(row => !row.roomNumber || row.roomNumber.length > 50)) return this.t('bulkRoom.validation.roomNumberLength', 'Generated room numbers must be 50 characters or fewer.');
    return null;
  }

  private toRequest(): BulkRoomCreateRequest {
    return {
      hotelId: this.draft.hotelId,
      buildingId: Number(this.draft.buildingId) || 0,
      floorId: Number(this.draft.floorId) || 0,
      roomTypeId: this.draft.roomTypeId,
      bedTypeId: this.draft.bedTypeId ? Number(this.draft.bedTypeId) : null,
      roomViewTypeId: this.draft.roomViewTypeId ? Number(this.draft.roomViewTypeId) : null,
      roomNumberPrefix: this.draft.roomNumberPrefix.trim() || null,
      roomNumberSuffix: this.draft.roomNumberSuffix.trim() || null,
      startNumber: Math.floor(Number(this.draft.startNumber) || 0),
      endNumber: Math.floor(Number(this.draft.endNumber) || 0),
      numberPadding: Math.max(0, Math.min(10, Number(this.draft.numberPadding) || 0)),
      roomNamePrefix: this.draft.roomNamePrefix.trim() || null,
      roomDisplayNamePrefix: this.draft.roomDisplayNamePrefix.trim() || null,
      roomDescription: this.draft.roomDescription.trim() || null,
      phoneExtensionPrefix: this.draft.phoneExtensionPrefix.trim() || null,
      keyCardPrefix: this.draft.keyCardPrefix.trim() || null,
      areaSqFt: nullableNumber(this.draft.areaSqFt),
      areaSqMtr: nullableNumber(this.draft.areaSqMtr),
      smokingAllowed: Boolean(this.draft.smokingAllowed),
      extraBedAllowed: Boolean(this.draft.extraBedAllowed),
      maxExtraBeds: Math.max(0, Number(this.draft.maxExtraBeds) || 0),
      occupancyStatus: this.draft.occupancyStatus,
      housekeepingStatus: this.draft.housekeepingStatus,
      maintenanceStatus: this.draft.maintenanceStatus,
      operationalStatus: this.draft.operationalStatus,
      isAvailableForBooking: Boolean(this.draft.isAvailableForBooking),
      isFeatured: Boolean(this.draft.isFeatured),
      displayOrderStart: Math.max(0, Number(this.draft.displayOrderStart) || 0),
      remarks: this.draft.remarks.trim() || null,
    };
  }

  private generatedLabel(prefix: string, roomNumber: string) {
    return prefix?.trim() ? `${prefix.trim()} ${roomNumber}` : '';
  }

  private nextDisplayOrder() {
    const values = this.existingRooms().map(room => Number(room.displayOrder ?? 0));
    return values.length ? Math.max(...values) + 1 : 0;
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2600) {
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
