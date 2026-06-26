import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, type Observable } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type { RoomTypeMaster, UpsertRoomTypeMasterRequest } from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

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
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, TranslatePipe, PmsScreenLoaderComponent],
  styleUrl: './room-type-list.component.css',
  template: `
    <section class="amenity-panel room-type-list-panel">
      <header class="amenity-panel-toolbar room-type-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            [placeholder]="'roomType.searchPlaceholder' | t"
            [attr.aria-label]="'roomType.searchPlaceholder' | t"
            (ngModelChange)="search.set($event); resetListPage()"
            (keyup.enter)="load()"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomType.hotel' | t }}</span>
          <select [ngModel]="hotelFilter()" (ngModelChange)="changeHotelFilter($event)">
            <option value="">{{ 'roomType.allHotels' | t }}</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'common.status' | t }}</span>
          <select [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event); resetListPage()">
            <option value="">{{ 'roomType.allStatus' | t }}</option>
            <option value="Active">{{ 'roomType.active' | t }}</option>
            <option value="Inactive">{{ 'roomType.inactive' | t }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ 'common.search' | t }}</button>
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="openDialog()">{{ 'roomType.add' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomType.loading' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomType.loadErrorTitle' | t" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state [title]="'roomType.emptyTitle' | t" [message]="'roomType.emptyMessage' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll room-type-table-scroll" tabindex="0" [attr.aria-label]="'roomType.table' | t">
            <table class="amenity-grid room-type-property-grid">
              <thead>
                <tr>
                  <th>{{ 'roomType.hotelName' | t }}</th>
                  <th>{{ 'roomType.code' | t }}</th>
                  <th>{{ 'roomType.name' | t }}</th>
                  <th>{{ 'roomType.baseOccupancy' | t }}</th>
                  <th>{{ 'roomType.maxOccupancy' | t }}</th>
                  <th>{{ 'roomType.maxAdults' | t }}</th>
                  <th>{{ 'roomType.maxChildren' | t }}</th>
                  <th>{{ 'roomType.baseRate' | t }}</th>
                  <th>{{ 'common.status' | t }}</th>
                  <th>{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (roomType of pagedRows(); track roomType.rowKey) {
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
                    <td>{{ statusTranslationKey(roomType.status) | t }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="openDialog(roomType)">{{ 'common.edit' | t }}</button>
                      <button class="amenity-row-action warn delete-icon-action" type="button" (click)="removeRoomType(roomType)">{{ 'common.delete' | t }}</button>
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
            [exportTitle]="'Room Types'"
            [exportFileName]="'room-types'"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (dialogOpen()) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section
            class="amenity-modal room-type-modal"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="editingRoomType ? t('roomType.edit') : t('roomType.add')"
            (click)="$event.stopPropagation()"
          >
            <h2 class="amenity-modal-title">{{ editingRoomType ? t('roomType.edit') : t('roomType.add') }}</h2>
            <form class="amenity-dialog-form" #roomTypeForm="ngForm" (ngSubmit)="saveRoomType()">
              <section class="amenity-modal-body">
                <section class="room-type-dialog-grid">
                  <label class="amenity-field">
                    <span>{{ 'roomType.hotel' | t }} <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="roomTypeHotelId"
                      required
                      [disabled]="!!editingRoomType"
                      [(ngModel)]="roomTypeDraft.hotelId"
                      (ngModelChange)="changeDraftHotel($event)"
                    >
                      <option value="">{{ 'roomType.selectHotel' | t }}</option>
                      @for (hotel of hotels(); track hotel.hotelId) {
                        <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomType.code' | t }} <b>*</b></span>
                    <input class="amenity-input" name="roomTypeCode" required maxlength="30" [(ngModel)]="roomTypeDraft.roomTypeCode" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomType.name' | t }} <b>*</b></span>
                    <input class="amenity-input" name="roomTypeName" required maxlength="100" [(ngModel)]="roomTypeDraft.roomTypeName" />
                  </label>
                  <label class="amenity-field span-3">
                    <span>{{ 'common.description' | t }}</span>
                    <textarea class="amenity-input" name="description" rows="3" [(ngModel)]="roomTypeDraft.description"></textarea>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomType.baseOccupancy' | t }} <b>*</b></span>
                    <input class="amenity-input" type="number" min="1" name="baseOccupancy" required [(ngModel)]="roomTypeDraft.baseOccupancy" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomType.maxOccupancy' | t }} <b>*</b></span>
                    <input class="amenity-input" type="number" min="1" name="maxOccupancy" required [(ngModel)]="roomTypeDraft.maxOccupancy" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomType.maxAdults' | t }} <b>*</b></span>
                    <input class="amenity-input" type="number" min="1" name="maxAdults" required [(ngModel)]="roomTypeDraft.maxAdults" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomType.maxChildren' | t }} <b>*</b></span>
                    <input class="amenity-input" type="number" min="0" name="maxChildren" required [(ngModel)]="roomTypeDraft.maxChildren" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomType.baseRate' | t }}</span>
                    <input class="amenity-input" type="number" min="0" step="0.01" name="baseRate" [(ngModel)]="roomTypeDraft.baseRate" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'common.displayOrder' | t }}</span>
                    <input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="roomTypeDraft.displayOrder" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'common.status' | t }} <b>*</b></span>
                    <select class="amenity-select" name="status" required [(ngModel)]="roomTypeDraft.status">
                      <option value="Active">{{ 'roomType.active' | t }}</option>
                      <option value="Inactive">{{ 'roomType.inactive' | t }}</option>
                    </select>
                  </label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="closeDialog(!!roomTypeForm.dirty)">{{ 'common.cancel' | t }}</button>
                <button class="amenity-primary-button" type="submit" [disabled]="saving()">{{ 'common.save' | t }}</button>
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
  private readonly translations = inject(TranslationService);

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
  readonly page = signal(1);
  readonly pageSize = signal(20);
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

  readonly pagedRows = computed(() => {
    const start = (this.page() - 1) * this.pageSize();
    return this.filteredRows().slice(start, start + this.pageSize());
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
            this.error.set(this.t('roomType.loadDetailsError'));
            this.loading.set(false);
          },
        });
      },
      error: () => {
        this.error.set(this.t('roomType.loadHotelsError'));
        this.loading.set(false);
      },
    });
  }

  changeHotelFilter(hotelId: string) {
    this.hotelFilter.set(hotelId);
    this.resetListPage();
  }

  changePage(event: AmenityPageEvent) {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
  }

  resetListPage() {
    this.page.set(1);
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
    if (dirty && !window.confirm(this.t('roomType.discardChangesConfirm'))) return;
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

    const successMessage = this.editingRoomType ? this.t('roomType.updated') : this.t('roomType.added');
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
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomType.saveFailed')), 'error', 4200);
      },
    });
  }

  removeRoomType(roomType: RoomTypeListRow) {
    if (!window.confirm(this.t('roomType.deleteConfirm', { name: roomType.roomTypeName }))) return;

    this.saving.set(true);
    this.roomApi.deleteRoomType(roomType.hotelId, roomType.roomTypeId).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast(this.t('roomType.deleted'));
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomType.deleteFailed')), 'error', 4200);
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

  statusTranslationKey(status: string) {
    return status === 'Inactive' ? 'roomType.inactive' : 'roomType.active';
  }

  t(key: string, params?: Record<string, string | number>) {
    return this.translations.translate(key, params);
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
    if (!hotelId) return this.t('roomType.validation.hotelRequired');
    if (!request.roomTypeCode || !request.roomTypeName) return this.t('roomType.validation.codeNameRequired');
    if (request.maxOccupancy < request.baseOccupancy) return this.t('roomType.validation.maxOccupancy');
    if (request.maxAdults > request.maxOccupancy) return this.t('roomType.validation.maxAdults');
    if (request.maxChildren > request.maxOccupancy) return this.t('roomType.validation.maxChildren');
    if (request.baseRate !== null && request.baseRate !== undefined && request.baseRate < 0) return this.t('roomType.validation.baseRate');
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
