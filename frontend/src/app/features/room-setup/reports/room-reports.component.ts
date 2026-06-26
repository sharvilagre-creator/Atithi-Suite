import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type {
  RoomAssignmentHistoryReportRow,
  RoomMaintenanceHistoryReportRow,
  RoomReportGroupRow,
  RoomReportQuery,
  RoomReportRow,
} from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

type RoomReportType =
  | 'room-list'
  | 'status'
  | 'floor-wise'
  | 'room-type-wise'
  | 'housekeeping-status'
  | 'out-of-order'
  | 'out-of-service'
  | 'maintenance-history'
  | 'assignment-history';

const OCCUPANCY_STATUSES = ['Vacant', 'Occupied', 'Reserved', 'DueIn', 'DueOut', 'CheckedOut'];
const HOUSEKEEPING_STATUSES = ['Clean', 'Dirty', 'InCleaning', 'Inspected', 'Blocked'];
const MAINTENANCE_STATUSES = ['None', 'UnderMaintenance', 'OutOfService', 'OutOfOrder'];
const OPERATIONAL_STATUSES = ['Active', 'Inactive'];

@Component({
  selector: 'app-room-reports',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel room-report-panel">
      <header class="amenity-panel-toolbar report-toolbar">
        <label class="amenity-toolbar-field">
          <span>{{ 'roomReports.report' | t }}</span>
          <select class="amenity-select" [ngModel]="reportType()" (ngModelChange)="changeReport($event)">
            @for (option of reportOptions; track option.value) {
              <option [value]="option.value">{{ option.labelKey | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'master.hotel' | t }}</span>
          <select class="amenity-select" [ngModel]="hotelId()" (ngModelChange)="hotelId.set($event)">
            <option value="">{{ 'master.allHotels' | t }}</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            [placeholder]="'roomReports.searchPlaceholder' | t"
            [attr.aria-label]="'roomReports.searchPlaceholder' | t"
            (ngModelChange)="search.set($event)"
            (keyup.enter)="loadReport()"
          />
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="loadReport()">{{ 'common.search' | t }}</button>
        </section>
      </header>

      <section class="report-filters">
        <label class="amenity-toolbar-field">
          <span>{{ 'roomReports.fromDate' | t }}</span>
          <input class="amenity-input" type="date" [ngModel]="fromDate()" (ngModelChange)="fromDate.set($event)" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomReports.toDate' | t }}</span>
          <input class="amenity-input" type="date" [ngModel]="toDate()" (ngModelChange)="toDate.set($event)" />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.occupancy' | t }}</span>
          <select class="amenity-select" [ngModel]="occupancyStatus()" (ngModelChange)="occupancyStatus.set($event)">
            <option value="">{{ 'roomMaster.allOccupancy' | t }}</option>
            @for (status of occupancyStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('occupancy', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.housekeeping' | t }}</span>
          <select class="amenity-select" [ngModel]="housekeepingStatus()" (ngModelChange)="housekeepingStatus.set($event)">
            <option value="">{{ 'roomMaster.allHousekeeping' | t }}</option>
            @for (status of housekeepingStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('housekeeping', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.maintenance' | t }}</span>
          <select class="amenity-select" [ngModel]="maintenanceStatus()" (ngModelChange)="maintenanceStatus.set($event)">
            <option value="">{{ 'roomMaster.allMaintenance' | t }}</option>
            @for (status of maintenanceStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('maintenance', status) | t }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.operational' | t }}</span>
          <select class="amenity-select" [ngModel]="operationalStatus()" (ngModelChange)="operationalStatus.set($event)">
            <option value="">{{ 'roomMaster.allOperational' | t }}</option>
            @for (status of operationalStatuses; track status) {
              <option [value]="status">{{ statusTranslationKey('operational', status) | t }}</option>
            }
          </select>
        </label>
      </section>

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomReports.loading' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomReports.unableToLoad' | t" [message]="error()!" />
      } @else if (empty()) {
        <app-amenity-empty-state [title]="'roomReports.emptyTitle' | t" [message]="'roomReports.emptyMessage' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll report-table-scroll" tabindex="0" [attr.aria-label]="'roomReports.table' | t">
            @if (groupReport()) {
              <table class="amenity-grid report-grid">
                <thead>
                  <tr>
                    <th>{{ 'roomReports.group' | t }}</th>
                    <th>{{ 'roomReports.totalRooms' | t }}</th>
                    <th>{{ 'roomReports.availableRooms' | t }}</th>
                    <th>{{ 'roomReports.occupiedRooms' | t }}</th>
                    <th>{{ 'roomReports.dirtyRooms' | t }}</th>
                    <th>{{ 'roomReports.outOfOrderRooms' | t }}</th>
                    <th>{{ 'roomReports.outOfServiceRooms' | t }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of groupRows(); track row.groupKey) {
                    <tr>
                      <td><strong>{{ row.groupName }}</strong></td>
                      <td>{{ row.totalRooms }}</td>
                      <td>{{ row.availableRooms }}</td>
                      <td>{{ row.occupiedRooms }}</td>
                      <td>{{ row.dirtyRooms }}</td>
                      <td>{{ row.outOfOrderRooms }}</td>
                      <td>{{ row.outOfServiceRooms }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            } @else if (maintenanceReport()) {
              <table class="amenity-grid report-grid">
                <thead>
                  <tr>
                    <th>{{ 'roomMaster.roomNumber' | t }}</th>
                    <th>{{ 'master.hotelName' | t }}</th>
                    <th>{{ 'roomReports.previousMaintenance' | t }}</th>
                    <th>{{ 'roomReports.newMaintenance' | t }}</th>
                    <th>{{ 'roomStatusUpdate.reason' | t }}</th>
                    <th>{{ 'roomReports.changedOn' | t }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of maintenanceRows(); track row.id) {
                    <tr>
                      <td><strong>{{ row.roomNumber }}</strong></td>
                      <td>{{ row.hotelName }}</td>
                      <td>{{ row.previousMaintenanceStatus || '-' }}</td>
                      <td>{{ row.newMaintenanceStatus || '-' }}</td>
                      <td>{{ row.reason || '-' }}</td>
                      <td>{{ row.createdOnUtc | date: 'medium' }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            } @else if (assignmentReport()) {
              <table class="amenity-grid report-grid">
                <thead>
                  <tr>
                    <th>{{ 'roomMaster.roomNumber' | t }}</th>
                    <th>{{ 'master.hotelName' | t }}</th>
                    <th>{{ 'master.roomType' | t }}</th>
                    <th>{{ 'roomReports.guest' | t }}</th>
                    <th>{{ 'roomReports.stayDates' | t }}</th>
                    <th>{{ 'roomReports.bookingStatus' | t }}</th>
                    <th>{{ 'roomReports.pricePerNight' | t }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of assignmentRows(); track row.bookingRoomId) {
                    <tr>
                      <td><strong>{{ row.roomNumber }}</strong></td>
                      <td>{{ row.hotelName }}</td>
                      <td>{{ row.roomTypeName }}</td>
                      <td>{{ row.guestName || '-' }}</td>
                      <td>{{ row.checkInDate }} - {{ row.checkOutDate }}</td>
                      <td>{{ row.bookingStatus }}</td>
                      <td>{{ row.pricePerNight | number: '1.2-2' }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            } @else {
              <table class="amenity-grid report-grid">
                <thead>
                  <tr>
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
                  @for (row of roomRows(); track row.roomId) {
                    <tr>
                      <td>{{ row.hotelName }}</td>
                      <td>{{ row.buildingName }}</td>
                      <td>{{ row.floorName }}</td>
                      <td>
                        <strong>{{ row.roomNumber }}</strong>
                        @if (row.roomName) {
                          <span class="room-subtext">{{ row.roomName }}</span>
                        }
                      </td>
                      <td>{{ row.roomTypeName }}</td>
                      <td>{{ statusTranslationKey('occupancy', row.occupancyStatus) | t }}</td>
                      <td>{{ statusTranslationKey('housekeeping', row.housekeepingStatus) | t }}</td>
                      <td>{{ statusTranslationKey('maintenance', row.maintenanceStatus) | t }}</td>
                      <td>{{ statusTranslationKey('operational', row.operationalStatus) | t }}</td>
                      <td>{{ row.isAvailableForBooking ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            }
          </section>
          <app-amenity-pager
            [length]="totalCount()"
            [pageIndex]="page() - 1"
            [pageSize]="pageSize()"
            [pageSizeOptions]="[25, 50, 100]"
            [exportTitle]="activeReportLabel()"
            [exportFileName]="'room-report'"
            (page)="changePage($event)"
          />
        </section>
      }
    </section>
  `,
  styles: [`
    .room-report-panel { display: grid; gap: 16px; }
    .report-toolbar,
    .report-filters { display: flex; flex-wrap: wrap; gap: 12px; align-items: end; }
    .report-table-scroll { max-height: 560px; }
    .report-grid th,
    .report-grid td { white-space: nowrap; }
  `],
})
export class RoomReportsComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly reportOptions: Array<{ value: RoomReportType; labelKey: string; fallback: string }> = [
    { value: 'room-list', labelKey: 'roomReports.option.roomList', fallback: 'Room List' },
    { value: 'status', labelKey: 'roomReports.option.status', fallback: 'Room Status' },
    { value: 'floor-wise', labelKey: 'roomReports.option.floorWise', fallback: 'Floor Wise' },
    { value: 'room-type-wise', labelKey: 'roomReports.option.roomTypeWise', fallback: 'Room Type Wise' },
    { value: 'housekeeping-status', labelKey: 'roomReports.option.housekeepingStatus', fallback: 'Housekeeping Status' },
    { value: 'out-of-order', labelKey: 'roomReports.option.outOfOrder', fallback: 'Out Of Order' },
    { value: 'out-of-service', labelKey: 'roomReports.option.outOfService', fallback: 'Out Of Service' },
    { value: 'maintenance-history', labelKey: 'roomReports.option.maintenanceHistory', fallback: 'Maintenance History' },
    { value: 'assignment-history', labelKey: 'roomReports.option.assignmentHistory', fallback: 'Assignment History' },
  ];
  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  readonly operationalStatuses = OPERATIONAL_STATUSES;
  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly reportType = signal<RoomReportType>('room-list');
  readonly hotelId = signal('');
  readonly search = signal('');
  readonly fromDate = signal('');
  readonly toDate = signal('');
  readonly occupancyStatus = signal('');
  readonly housekeepingStatus = signal('');
  readonly maintenanceStatus = signal('');
  readonly operationalStatus = signal('');
  readonly page = signal(1);
  readonly pageSize = signal(25);
  readonly totalCount = signal(0);
  readonly roomRows = signal<RoomReportRow[]>([]);
  readonly groupRows = signal<RoomReportGroupRow[]>([]);
  readonly maintenanceRows = signal<RoomMaintenanceHistoryReportRow[]>([]);
  readonly assignmentRows = signal<RoomAssignmentHistoryReportRow[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly groupReport = computed(() =>
    ['floor-wise', 'room-type-wise', 'housekeeping-status'].includes(this.reportType())
  );
  readonly maintenanceReport = computed(() => this.reportType() === 'maintenance-history');
  readonly assignmentReport = computed(() => this.reportType() === 'assignment-history');
  readonly empty = computed(() =>
    this.roomRows().length === 0 &&
    this.groupRows().length === 0 &&
    this.maintenanceRows().length === 0 &&
    this.assignmentRows().length === 0
  );
  readonly activeReportLabel = computed(() =>
    this.activeReportOption() ? this.t(this.activeReportOption()!.labelKey, this.activeReportOption()!.fallback) : this.t('roomReports.exportTitle', 'Room Report')
  );

  constructor() {
    this.loadHotels();
  }

  loadHotels() {
    this.hotelsApi.listHotels({ page: 1, size: 100, status: 'Active' }).subscribe({
      next: result => {
        this.hotels.set(result.items);
        this.hotelId.set(result.items[0]?.hotelId ?? '');
        this.loadReport();
      },
      error: () => {
        this.error.set(this.t('roomReports.unableToLoadHotels', 'Unable to load hotels.'));
      },
    });
  }

  changeReport(value: RoomReportType) {
    this.reportType.set(value);
    this.page.set(1);
    this.loadReport();
  }

  changePage(event: AmenityPageEvent) {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
    this.loadReport();
  }

  loadReport() {
    this.loading.set(true);
    this.error.set(null);
    this.clearRows();
    const query = this.buildQuery();

    switch (this.reportType()) {
      case 'floor-wise':
        this.roomApi.getFloorWiseRoomReport(query).subscribe(this.groupResultHandlers());
        break;
      case 'room-type-wise':
        this.roomApi.getRoomTypeWiseReport(query).subscribe(this.groupResultHandlers());
        break;
      case 'housekeeping-status':
        this.roomApi.getHousekeepingStatusReport(query).subscribe(this.groupResultHandlers());
        break;
      case 'out-of-order':
        this.roomApi.getOutOfOrderRoomsReport(query).subscribe(this.roomResultHandlers());
        break;
      case 'out-of-service':
        this.roomApi.getOutOfServiceRoomsReport(query).subscribe(this.roomResultHandlers());
        break;
      case 'maintenance-history':
        this.roomApi.getRoomMaintenanceHistoryReport(query).subscribe(this.maintenanceResultHandlers());
        break;
      case 'assignment-history':
        this.roomApi.getRoomAssignmentHistoryReport(query).subscribe(this.assignmentResultHandlers());
        break;
      case 'status':
        this.roomApi.getRoomStatusReport(query).subscribe(this.roomResultHandlers());
        break;
      default:
        this.roomApi.getRoomListReport(query).subscribe(this.roomResultHandlers());
        break;
    }
  }

  statusTranslationKey(group: string, status: string) {
    return `roomStatus.${group}.${status}`;
  }

  private buildQuery(): Partial<RoomReportQuery> {
    return {
      hotelId: this.hotelId() || null,
      page: this.page(),
      size: this.pageSize(),
      search: this.search().trim() || undefined,
      fromDate: this.fromDate() || null,
      toDate: this.toDate() || null,
      occupancyStatus: this.occupancyStatus() || null,
      housekeepingStatus: this.housekeepingStatus() || null,
      maintenanceStatus: this.maintenanceStatus() || null,
      operationalStatus: this.operationalStatus() || null,
    };
  }

  private clearRows() {
    this.roomRows.set([]);
    this.groupRows.set([]);
    this.maintenanceRows.set([]);
    this.assignmentRows.set([]);
  }

  private roomResultHandlers() {
    return {
      next: (result: { items: RoomReportRow[]; totalCount: number }) => {
        this.roomRows.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: (error: unknown) => this.reportLoadFailed(error),
    };
  }

  private groupResultHandlers() {
    return {
      next: (result: { items: RoomReportGroupRow[]; totalCount: number }) => {
        this.groupRows.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: (error: unknown) => this.reportLoadFailed(error),
    };
  }

  private maintenanceResultHandlers() {
    return {
      next: (result: { items: RoomMaintenanceHistoryReportRow[]; totalCount: number }) => {
        this.maintenanceRows.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: (error: unknown) => this.reportLoadFailed(error),
    };
  }

  private assignmentResultHandlers() {
    return {
      next: (result: { items: RoomAssignmentHistoryReportRow[]; totalCount: number }) => {
        this.assignmentRows.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: (error: unknown) => this.reportLoadFailed(error),
    };
  }

  private reportLoadFailed(error: unknown) {
    this.error.set(roomSetupErrorMessage(error, this.t('roomReports.unableToLoad', 'Unable to load room report.')));
    this.loading.set(false);
  }

  private t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }

  private activeReportOption() {
    return this.reportOptions.find(option => option.value === this.reportType());
  }
}
