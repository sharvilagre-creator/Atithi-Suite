import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject, forkJoin, takeUntil } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { HotelBookingPolicySettingsService } from '../../../core/services/hotel-booking-policy-settings.service';
import { TranslationService } from '../../../core/services/translation.service';
import type { HotelPropertyListItem, HotelPropertyLookup } from '../../../core/models/hotel-property.model';
import type {
  HotelBookingPolicySettingsRequest,
  HotelBookingPolicySettingsRow,
  HotelBookingPolicySettingsStatus,
} from '../../../core/models/hotel-booking-policy-settings.model';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { apiErrorMessage } from '../../amenities-master/amenity-form-errors';
import { BookingPolicySettingsDialogComponent } from './booking-policy-settings-dialog.component';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

@Component({
  selector: 'app-booking-policy-settings',
  standalone: true,
  imports: [FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, BookingPolicySettingsDialogComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar booking-policy-toolbar">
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
          <button type="button" class="amenity-primary-button" (click)="openDialog()">{{ 'hotelSettings.addBookingPolicy' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'hotelSettings.loadingBookingPolicies' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'hotelSettings.unableToLoadBookingPolicies' | t" [message]="error()!" />
      } @else if (rows().length === 0) {
        <app-amenity-empty-state [title]="'hotelSettings.noBookingPoliciesFound' | t" [message]="'hotelSettings.emptyBookingPolicies' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid booking-policy-grid">
              <thead>
                <tr>
                  <th scope="col">{{ 'master.hotelName' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.idProofRequired' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.idProofRequiredAt' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.minimumGuestAge' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.childrenAllowed' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.petsAllowed' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.smokingAllowed' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.defaultCancellationPolicy' | t }}</th>
                  <th scope="col">{{ 'hotelSettings.defaultNoShowPolicy' | t }}</th>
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
                    <td>{{ row.idProofRequired ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ idProofAtTranslationKey(row.idProofRequiredAt) | t }}</td>
                    <td>{{ row.minimumGuestAge }}</td>
                    <td>{{ row.childrenAllowed ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ row.petsAllowed ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ row.smokingAllowed ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ row.defaultCancellationPolicyName || '-' }}</td>
                    <td>{{ row.defaultNoShowPolicyName || '-' }}</td>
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
        <app-booking-policy-settings-dialog
          [setting]="editingSetting()"
          [hotels]="hotels()"
          [cancellationPolicies]="cancellationPolicies()"
          (saved)="saveSetting($event)"
          (cancel)="closeDialog($event)"
        />
      }
    </section>
  `,
  styles: [
    `
      .booking-policy-toolbar {
        grid-template-columns: minmax(320px, 44%) minmax(150px, 190px) auto;
      }

      .booking-policy-grid {
        min-width: 1380px;
      }

      .booking-policy-grid td strong,
      .booking-policy-grid td small {
        display: block;
      }

      .booking-policy-grid td small {
        margin-top: 3px;
        color: #606060;
        font-size: 11px;
      }

      .booking-policy-grid th,
      .booking-policy-grid td {
        overflow-wrap: anywhere;
      }

      .booking-policy-grid .amenity-actions {
        display: flex;
        gap: 8px;
        white-space: nowrap;
      }

      @media (max-width: 900px) {
        .booking-policy-toolbar {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class BookingPolicySettingsComponent implements OnInit, OnDestroy {
  private readonly hotelPropertyService = inject(HotelPropertyService);
  private readonly settingsService = inject(HotelBookingPolicySettingsService);
  private readonly translations = inject(TranslationService);
  private readonly destroy$ = new Subject<void>();
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly rows = signal<HotelBookingPolicySettingsRow[]>([]);
  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly cancellationPolicies = signal<HotelPropertyLookup[]>([]);
  readonly totalCount = signal(0);
  readonly dialogOpen = signal(false);
  readonly editingSetting = signal<HotelBookingPolicySettingsRow | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);

  search = '';
  status: HotelBookingPolicySettingsStatus | '' = 'Active';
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
      cancellationPolicies: this.hotelPropertyService.listCancellationPolicies(),
    })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: result => {
          this.rows.set(result.settings.items);
          this.totalCount.set(result.settings.totalCount);
          this.hotels.set(result.hotels.items);
          this.cancellationPolicies.set(result.cancellationPolicies);
          this.loading.set(false);
        },
        error: err => {
          this.error.set(apiErrorMessage(err, this.t('hotelSettings.bookingPolicyLoadFailed', 'Booking policy settings could not be loaded.')));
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

  openDialog(setting: HotelBookingPolicySettingsRow | null = null) {
    this.editingSetting.set(setting);
    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm(this.t('hotelSettings.discardBookingPolicyChanges', 'Discard unsaved booking policy settings changes?'))) return;
    this.dialogOpen.set(false);
    this.editingSetting.set(null);
  }

  saveSetting(request: HotelBookingPolicySettingsRequest) {
    const current = this.editingSetting();
    const save = current
      ? this.settingsService.updateSetting(current.id, request)
      : this.settingsService.createSetting(request);

    save.pipe(takeUntil(this.destroy$)).subscribe({
      next: () => {
        this.dialogOpen.set(false);
        this.editingSetting.set(null);
        this.showToast(current ? this.t('hotelSettings.bookingPolicyUpdated', 'Booking policy settings updated.') : this.t('hotelSettings.bookingPolicyAdded', 'Booking policy settings added.'));
        this.load();
      },
      error: err => this.showToast(apiErrorMessage(err, this.t('hotelSettings.bookingPolicySaveFailed', 'Booking policy settings could not be saved.')), 'error', 4200),
    });
  }

  deleteSetting(row: HotelBookingPolicySettingsRow) {
    if (!window.confirm(this.t('hotelSettings.deleteBookingPolicyConfirm', 'Delete booking policy settings for {name}?', { name: row.hotelName }))) return;
    this.settingsService
      .deleteSetting(row.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.showToast(this.t('hotelSettings.bookingPolicyDeleted', 'Booking policy settings deleted.'));
          this.load();
        },
        error: err => this.showToast(apiErrorMessage(err, this.t('hotelSettings.bookingPolicyDeleteFailed', 'Booking policy settings could not be deleted.')), 'error', 4200),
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

  idProofAtTranslationKey(value: string) {
    return `hotelSettings.idProofAt.${value}`;
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
