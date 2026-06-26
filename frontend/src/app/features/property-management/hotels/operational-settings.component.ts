import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject, forkJoin, takeUntil } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { HotelOperationalSettingsService } from '../../../core/services/hotel-operational-settings.service';
import { TranslationService } from '../../../core/services/translation.service';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type {
  HotelOperationalSettingsRequest,
  HotelOperationalSettingsRow,
  HotelOperationalSettingsStatus,
} from '../../../core/models/hotel-operational-settings.model';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { apiErrorMessage } from '../../amenities-master/amenity-form-errors';
import { OperationalSettingsDialogComponent } from './operational-settings-dialog.component';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

@Component({
  selector: 'app-operational-settings',
  standalone: true,
  imports: [FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, OperationalSettingsDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar operational-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [(ngModel)]="search"
            #searchBox
            [placeholder]="'hotelList.searchPlaceholder' | t"
            (keyup.enter)="applyFilters(searchBox.value)"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'common.status' | t }}</span>
          <select class="amenity-select" [(ngModel)]="status" (change)="applyFilters(search)">
            <option value="">{{ 'common.all' | t }}</option>
            <option value="Active">{{ 'master.value.active' | t }}</option>
            <option value="Inactive">{{ 'master.value.inactive' | t }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button type="button" class="amenity-primary-button" (click)="applyFilters(searchBox.value)">{{ 'common.search' | t }}</button>
          <button type="button" class="amenity-primary-button" (click)="openDialog()">{{ 'hotelSettings.addOperationalSetting' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'hotelSettings.loadingOperationalSettings' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'hotelSettings.unableToLoadOperationalSettings' | t" [message]="error()!" />
      } @else if (rows().length === 0) {
        <app-amenity-empty-state [title]="'hotelSettings.noOperationalSettingsFound' | t" [message]="'hotelSettings.emptyOperationalSettings' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid operational-settings-grid">
              <thead>
                <tr>
                  <th scope="col">{{ 'master.hotelName' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.checkInTime' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.checkoutTime' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.minimumNights' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.maximumNights' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.sameDayBooking' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.overbookingAllowed' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.autoRoomAssignment' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.defaultCheckoutRoomStatus' | t }}</th>
                  <th scope="col">{{ 'common.status' | t }}</th>
                  <th scope="col">{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of rows(); track row.id) {
                  <tr>
                    <td>
                      <strong>{{ row.hotelName }}</strong>
                      <small>{{ row.hotelCode }}</small>
                    </td>
                    <td>{{ row.defaultCheckInTime }}</td>
                    <td>{{ row.defaultCheckoutTime }}</td>
                    <td>{{ row.minimumBookingNights }}</td>
                    <td>{{ row.maximumBookingNights ?? '-' }}</td>
                    <td>{{ row.sameDayBookingAllowed ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ row.overbookingAllowed ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ row.autoRoomAssignment ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ roomStatusTranslationKey(row.defaultRoomStatusOnCheckout) | t }}</td>
                    <td>{{ statusTranslationKey(row.status) | t }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="openDialog(row)">{{ 'common.edit' | t }}</button>
                      <button class="amenity-row-action warn delete-icon-action" type="button" (click)="deleteSetting(row)">{{ 'common.delete' | t }}</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
          <app-amenity-pager
            [length]="totalCount()"
            [pageIndex]="page - 1"
            [pageSize]="size"
            [pageSizeOptions]="[8, 20, 50, 100]"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (dialogOpen()) {
        <app-operational-settings-dialog
          [setting]="editingSetting()"
          [hotels]="hotels()"
          (saved)="saveSetting($event)"
          (cancel)="closeDialog($event)"
        />
      }
    </section>
  `,
  styles: [
    `
      .operational-toolbar {
        grid-template-columns: minmax(320px, 44%) minmax(150px, 190px) auto;
      }

      .operational-settings-grid {
        min-width: 1320px;
      }

      .operational-settings-grid td strong,
      .operational-settings-grid td small {
        display: block;
      }

      .operational-settings-grid td small {
        margin-top: 3px;
        color: #606060;
        font-size: 11px;
      }

      .operational-settings-grid th,
      .operational-settings-grid td {
        overflow-wrap: anywhere;
      }

      .operational-settings-grid .amenity-actions {
        display: flex;
        gap: 8px;
        white-space: nowrap;
      }

      @media (max-width: 900px) {
        .operational-toolbar {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class OperationalSettingsComponent implements OnInit, OnDestroy {
  private readonly hotelPropertyService = inject(HotelPropertyService);
  private readonly settingsService = inject(HotelOperationalSettingsService);
  private readonly translations = inject(TranslationService);
  private readonly destroy$ = new Subject<void>();
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly rows = signal<HotelOperationalSettingsRow[]>([]);
  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly totalCount = signal(0);
  readonly dialogOpen = signal(false);
  readonly editingSetting = signal<HotelOperationalSettingsRow | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);

  search = '';
  status: HotelOperationalSettingsStatus | '' = 'Active';
  page = 1;
  size = 8;

  ngOnInit() {
    this.load();
  }

  ngOnDestroy() {
    this.destroy$.next();
    this.destroy$.complete();
    if (this.toastTimer) clearTimeout(this.toastTimer);
  }

  load() {
    this.loading.set(true);
    this.error.set(null);
    forkJoin({
      settings: this.settingsService.listSettings({
        page: this.page,
        size: this.size,
        search: this.search,
        status: this.status,
        sort: 'hotelName:asc',
      }),
      hotels: this.hotelPropertyService.listHotels({ page: 1, size: 100, status: 'Active', sort: 'hotelName:asc' }),
    })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: result => {
          this.rows.set(result.settings.items);
          this.totalCount.set(result.settings.totalCount);
          this.hotels.set(result.hotels.items);
          this.loading.set(false);
        },
        error: err => {
          this.error.set(apiErrorMessage(err, this.t('hotelSettings.operationalLoadFailed', 'Operational settings could not be loaded.')));
          this.loading.set(false);
        },
      });
  }

  applyFilters(search: string) {
    this.search = search.trim();
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.size = event.pageSize;
    this.load();
  }

  openDialog(setting: HotelOperationalSettingsRow | null = null) {
    this.editingSetting.set(setting);
    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm(this.t('hotelSettings.discardOperationalChanges', 'Discard unsaved operational settings changes?'))) return;
    this.dialogOpen.set(false);
    this.editingSetting.set(null);
  }

  saveSetting(request: HotelOperationalSettingsRequest) {
    const current = this.editingSetting();
    const save = current
      ? this.settingsService.updateSetting(current.id, request)
      : this.settingsService.createSetting(request);

    save.pipe(takeUntil(this.destroy$)).subscribe({
      next: () => {
        this.dialogOpen.set(false);
        this.editingSetting.set(null);
        this.showToast(current ? this.t('hotelSettings.operationalUpdated', 'Operational settings updated.') : this.t('hotelSettings.operationalAdded', 'Operational settings added.'));
        this.load();
      },
      error: err => this.showToast(apiErrorMessage(err, this.t('hotelSettings.operationalSaveFailed', 'Operational settings could not be saved.')), 'error', 4200),
    });
  }

  deleteSetting(row: HotelOperationalSettingsRow) {
    if (!window.confirm(this.t('hotelSettings.deleteOperationalConfirm', 'Delete operational settings for {name}?', { name: row.hotelName }))) return;
    this.settingsService
      .deleteSetting(row.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.showToast(this.t('hotelSettings.operationalDeleted', 'Operational settings deleted.'));
          this.load();
        },
        error: err => this.showToast(apiErrorMessage(err, this.t('hotelSettings.operationalDeleteFailed', 'Operational settings could not be deleted.')), 'error', 4200),
      });
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2400) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }

  statusTranslationKey(status: string) {
    return status === 'Inactive' ? 'master.value.inactive' : 'master.value.active';
  }

  roomStatusTranslationKey(status: string) {
    return `hotelSettings.checkoutRoomStatus.${status}`;
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
