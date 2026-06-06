import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { BuildingSelector, FloorMaster, RoomTypeMaster } from '../../../core/models/room-setup.model';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

export interface RoomFilterValue {
  search: string;
  hotelId: string;
  buildingId: number;
  floorId: number;
  roomTypeId: string;
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  isAvailableForBooking: '' | 'yes' | 'no';
}

@Component({
  selector: 'app-room-filter',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe],
  template: `
    <header class="amenity-panel-toolbar room-toolbar">
      <label class="amenity-toolbar-field">
        <input
          class="amenity-input"
          type="search"
          [ngModel]="value.search"
          [placeholder]="'roomMaster.searchPlaceholder' | t"
          [attr.aria-label]="'roomMaster.searchPlaceholder' | t"
          (ngModelChange)="patch({ search: $event })"
          (keyup.enter)="searchRequested.emit()"
        />
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'master.hotel' | t }}</span>
        <select [ngModel]="value.hotelId" (ngModelChange)="patch({ hotelId: $event, buildingId: 0, floorId: 0, roomTypeId: '' })">
          <option value="">{{ 'master.allHotels' | t }}</option>
          @for (hotel of hotels; track hotel.hotelId) {
            <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
          }
        </select>
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'roomMaster.building' | t }}</span>
        <select [ngModel]="value.buildingId" (ngModelChange)="patch({ buildingId: numeric($event), floorId: 0 })">
          <option [ngValue]="0">{{ 'roomMaster.allBuildings' | t }}</option>
          @for (building of buildings; track building.id) {
            <option [ngValue]="building.id">{{ building.buildingName }}</option>
          }
        </select>
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'roomMaster.floor' | t }}</span>
        <select [ngModel]="value.floorId" (ngModelChange)="patch({ floorId: numeric($event) })">
          <option [ngValue]="0">{{ 'roomMaster.allFloors' | t }}</option>
          @for (floor of floors; track floor.id) {
            <option [ngValue]="floor.id">{{ floor.floorName }}</option>
          }
        </select>
      </label>
      <section class="toolbar-actions">
        <button class="amenity-primary-button" type="button" (click)="searchRequested.emit()">{{ 'common.search' | t }}</button>
        <button class="amenity-primary-button" type="button" (click)="addRequested.emit()">{{ 'roomMaster.addRoom' | t }}</button>
      </section>
    </header>

    <section class="room-secondary-filters">
      <label class="amenity-toolbar-field">
        <span>{{ 'master.roomType' | t }}</span>
        <select [ngModel]="value.roomTypeId" (ngModelChange)="patch({ roomTypeId: $event })">
          <option value="">{{ 'master.allRoomTypes' | t }}</option>
          @for (roomType of roomTypes; track roomType.roomTypeId) {
            <option [value]="roomType.roomTypeId">{{ roomType.roomTypeName }}</option>
          }
        </select>
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'roomMaster.occupancy' | t }}</span>
        <select [ngModel]="value.occupancyStatus" (ngModelChange)="patch({ occupancyStatus: $event })">
          <option value="">{{ 'roomMaster.allOccupancy' | t }}</option>
          @for (status of occupancyStatuses; track status) {
            <option [value]="status">{{ status }}</option>
          }
        </select>
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'roomMaster.housekeeping' | t }}</span>
        <select [ngModel]="value.housekeepingStatus" (ngModelChange)="patch({ housekeepingStatus: $event })">
          <option value="">{{ 'roomMaster.allHousekeeping' | t }}</option>
          @for (status of housekeepingStatuses; track status) {
            <option [value]="status">{{ status }}</option>
          }
        </select>
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'roomMaster.maintenance' | t }}</span>
        <select [ngModel]="value.maintenanceStatus" (ngModelChange)="patch({ maintenanceStatus: $event })">
          <option value="">{{ 'roomMaster.allMaintenance' | t }}</option>
          @for (status of maintenanceStatuses; track status) {
            <option [value]="status">{{ status }}</option>
          }
        </select>
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'roomMaster.operational' | t }}</span>
        <select [ngModel]="value.operationalStatus" (ngModelChange)="patch({ operationalStatus: $event })">
          <option value="">{{ 'roomMaster.allOperational' | t }}</option>
          @for (status of operationalStatuses; track status) {
            <option [value]="status">{{ status }}</option>
          }
        </select>
      </label>
      <label class="amenity-toolbar-field">
        <span>{{ 'roomMaster.booking' | t }}</span>
        <select [ngModel]="value.isAvailableForBooking" (ngModelChange)="patch({ isAvailableForBooking: $event })">
          <option value="">{{ 'roomMaster.allBooking' | t }}</option>
          <option value="yes">{{ 'roomMaster.available' | t }}</option>
          <option value="no">{{ 'roomMaster.notAvailable' | t }}</option>
        </select>
      </label>
    </section>
  `,
})
export class RoomFilterComponent {
  @Input({ required: true }) value!: RoomFilterValue;
  @Input() hotels: HotelPropertyListItem[] = [];
  @Input() buildings: BuildingSelector[] = [];
  @Input() floors: FloorMaster[] = [];
  @Input() roomTypes: RoomTypeMaster[] = [];
  @Input() occupancyStatuses: string[] = [];
  @Input() housekeepingStatuses: string[] = [];
  @Input() maintenanceStatuses: string[] = [];
  @Input() operationalStatuses: string[] = [];

  @Output() valueChange = new EventEmitter<RoomFilterValue>();
  @Output() searchRequested = new EventEmitter<void>();
  @Output() addRequested = new EventEmitter<void>();

  patch(patch: Partial<RoomFilterValue>) {
    this.valueChange.emit({ ...this.value, ...patch });
  }

  numeric(value: string | number) {
    return Number(value) || 0;
  }
}
