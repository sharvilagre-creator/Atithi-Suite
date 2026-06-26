import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type { RoomMaster, RoomStatusHistoryEntry } from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { RoomStatusService } from '../../../core/services/room-status.service';
import { TranslationService } from '../../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

@Component({
  selector: 'app-room-status-history',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel room-status-history-panel">
      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <span>{{ 'master.hotel' | t }}</span>
          <select class="amenity-select" [ngModel]="hotelId()" (ngModelChange)="changeHotel($event)">
            <option value="">{{ 'master.selectHotel' | t }}</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.roomNumber' | t }}</span>
          <select class="amenity-select" [ngModel]="roomId()" (ngModelChange)="changeRoom($event)">
            <option value="">{{ 'roomStatusHistory.selectRoom' | t }}</option>
            @for (room of rooms(); track room.roomId) {
              <option [value]="room.roomId">{{ room.roomNumber }} - {{ room.roomTypeName }}</option>
            }
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" [disabled]="!roomId() || loading()" (click)="loadHistory()">{{ 'common.refresh' | t }}</button>
        </section>
      </header>

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomStatusHistory.loading' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomStatusHistory.unableToLoad' | t" [message]="error()!" />
      } @else if (!roomId()) {
        <app-amenity-empty-state [title]="'roomStatusHistory.selectRoomTitle' | t" [message]="'roomStatusHistory.selectRoomMessage' | t" />
      } @else if (history().length === 0) {
        <app-amenity-empty-state [title]="'roomStatusHistory.emptyTitle' | t" [message]="'roomStatusHistory.emptyMessage' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll" tabindex="0" [attr.aria-label]="'roomStatusHistory.table' | t">
            <table class="amenity-grid status-history-grid">
              <thead>
                <tr>
                  <th>{{ 'roomReports.changedOn' | t }}</th>
                  <th>{{ 'roomMaster.occupancyStatus' | t }}</th>
                  <th>{{ 'roomMaster.housekeepingStatus' | t }}</th>
                  <th>{{ 'roomMaster.maintenanceStatus' | t }}</th>
                  <th>{{ 'roomMaster.operationalStatus' | t }}</th>
                  <th>{{ 'roomMaster.availableForBooking' | t }}</th>
                  <th>{{ 'roomStatusUpdate.reason' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (item of history(); track item.id) {
                  <tr>
                    <td>{{ item.createdOnUtc | date: 'medium' }}</td>
                    <td>{{ formatChange(item.previousOccupancyStatus, item.newOccupancyStatus) }}</td>
                    <td>{{ formatChange(item.previousHousekeepingStatus, item.newHousekeepingStatus) }}</td>
                    <td>{{ formatChange(item.previousMaintenanceStatus, item.newMaintenanceStatus) }}</td>
                    <td>{{ formatChange(item.previousOperationalStatus, item.newOperationalStatus) }}</td>
                    <td>{{ formatChange(formatAvailability(item.previousIsAvailableForBooking), formatAvailability(item.newIsAvailableForBooking)) }}</td>
                    <td>{{ item.reason || '-' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="totalCount()"
            [pageIndex]="page() - 1"
            [pageSize]="pageSize()"
            [pageSizeOptions]="[25, 50, 100]"
            [exportTitle]="'Room Status History'"
            [exportFileName]="'room-status-history'"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
  styles: [`
    .room-status-history-panel { display: grid; gap: 16px; }
    .status-history-grid th,
    .status-history-grid td { white-space: nowrap; }
  `],
})
export class RoomStatusHistoryComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly statusApi = inject(RoomStatusService);
  private readonly translations = inject(TranslationService);
  private readonly route = inject(ActivatedRoute);
  private readonly initialHotelId = this.route.snapshot.queryParamMap.get('hotelId') ?? '';
  private readonly initialRoomId = this.route.snapshot.queryParamMap.get('roomId') ?? '';

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rooms = signal<RoomMaster[]>([]);
  readonly history = signal<RoomStatusHistoryEntry[]>([]);
  readonly hotelId = signal('');
  readonly roomId = signal('');
  readonly page = signal(1);
  readonly pageSize = signal(25);
  readonly totalCount = signal(0);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  constructor() {
    this.loadHotels();
  }

  loadHotels() {
    this.hotelsApi.listHotels({ page: 1, size: 100, status: 'Active' }).subscribe({
      next: result => {
        this.hotels.set(result.items);
        const selectedHotel = result.items.some(hotel => hotel.hotelId === this.initialHotelId)
          ? this.initialHotelId
          : result.items[0]?.hotelId ?? '';
        if (selectedHotel) this.changeHotel(selectedHotel);
      },
      error: () => this.error.set(this.t('roomStatusHistory.unableToLoadHotels', 'Unable to load hotels.')),
    });
  }

  changeHotel(hotelId: string) {
    this.hotelId.set(hotelId);
    this.roomId.set('');
    this.rooms.set([]);
    this.history.set([]);
    if (!hotelId) return;

    this.loading.set(true);
    this.roomApi.listRooms(hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }).subscribe({
      next: result => {
        this.rooms.set(result.items);
        this.loading.set(false);
        const selectedRoom = result.items.some(room => room.roomId === this.initialRoomId)
          ? this.initialRoomId
          : result.items[0]?.roomId ?? '';
        if (selectedRoom) this.changeRoom(selectedRoom);
      },
      error: () => {
        this.error.set(this.t('roomStatusHistory.unableToLoadRooms', 'Unable to load rooms.'));
        this.loading.set(false);
      },
    });
  }

  changeRoom(roomId: string) {
    this.roomId.set(roomId);
    this.page.set(1);
    this.history.set([]);
    if (roomId) this.loadHistory();
  }

  changePage(event: AmenityPageEvent) {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
    this.loadHistory();
  }

  loadHistory() {
    const roomId = this.roomId();
    if (!roomId) return;

    this.loading.set(true);
    this.error.set(null);
    this.statusApi.getStatusHistory(roomId, { page: this.page(), size: this.pageSize() }).subscribe({
      next: result => {
        this.history.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: error => {
        this.error.set(roomSetupErrorMessage(error, this.t('roomStatusHistory.unableToLoad', 'Unable to load room status history.')));
        this.loading.set(false);
      },
    });
  }

  formatChange(previous?: string | null, next?: string | null) {
    return `${previous || '-'} -> ${next || '-'}`;
  }

  formatAvailability(value?: boolean | null) {
    if (value === undefined || value === null) return null;
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  private t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}
