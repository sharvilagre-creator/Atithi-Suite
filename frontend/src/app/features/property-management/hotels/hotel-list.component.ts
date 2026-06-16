import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, type Observable } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { TranslationService } from '../../../core/services/translation.service';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-hotel-list',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, AmenityPagerComponent],
  styleUrl: './hotel-list.component.css',
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar hotel-panel-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            #searchBox
            [(ngModel)]="search"
            [placeholder]="'hotelList.searchPlaceholder' | t"
            (keyup.enter)="applyFilters(searchBox.value)"
          />
        </label>
        <label class="amenity-toolbar-field">
          <select [(ngModel)]="status" (change)="load()">
            <option value="">{{ 'master.allStatus' | t }}</option>
            <option value="Draft">{{ 'hotelList.status.draft' | t }}</option>
            <option value="Active">{{ 'master.value.active' | t }}</option>
            <option value="Inactive">{{ 'master.value.inactive' | t }}</option>
            <option value="Suspended">{{ 'hotelList.status.suspended' | t }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button type="button" class="amenity-primary-button" (click)="applyFilters(searchBox.value)">{{ 'common.search' | t }}</button>
          @if (canCreateHotel()) {
            <a routerLink="add" class="amenity-primary-button">{{ 'hotelList.addHotel' | t }}</a>
          }
        </section>
      </header>

      @if (loading()) {
        <p class="legacy-empty-state">{{ 'hotelList.loadingHotels' | t }}</p>
      } @else if (error()) {
        <p class="legacy-error-state">{{ error() }}</p>
      } @else if (success()) {
        <p class="legacy-success-state">{{ success() }}</p>
      } @else if (hotels().length === 0) {
        <p class="legacy-empty-state">{{ 'hotelList.noHotelsFound' | t }}</p>
      }

      @if (!loading() && !error() && hotels().length > 0) {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll hotel-table-scroll">
            <table class="amenity-grid hotel-property-grid">
              <thead>
                <tr>
                  <th scope="col" class="col-code">{{ 'hotelList.hotelCode' | t }}</th>
                  <th scope="col" class="col-name">{{ 'master.hotelName' | t }}</th>
                  <th scope="col" class="col-type">{{ 'hotelList.propertyType' | t }}</th>
                  <th scope="col" class="col-star">{{ 'hotelList.starRating' | t }}</th>
                  <th scope="col" class="col-city">{{ 'hotelList.city' | t }}</th>
                  <th scope="col" class="col-phone">{{ 'hotelList.primaryPhone' | t }}</th>
                  <th scope="col" class="col-email">{{ 'hotelList.primaryEmail' | t }}</th>
                  <th scope="col" class="col-currency">{{ 'hotelList.defaultCurrency' | t }}</th>
                  <th scope="col" class="col-status">{{ 'common.status' | t }}</th>
                  <th scope="col" class="col-default">{{ 'hotelList.defaultHotel' | t }}</th>
                  <th scope="col" class="col-created">{{ 'hotelList.createdOn' | t }}</th>
                  <th scope="col" class="col-actions">{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (hotel of hotels(); track hotel.hotelId) {
                  <tr>
                    <td>{{ hotel.hotelCode }}</td>
                    <td>{{ hotel.hotelName }}</td>
                    <td>{{ hotel.propertyType || '-' }}</td>
                    <td>{{ hotel.starRating || '-' }}</td>
                    <td>{{ hotel.city || '-' }}</td>
                    <td>{{ hotel.primaryPhone || '-' }}</td>
                    <td>{{ hotel.primaryEmail || '-' }}</td>
                    <td>{{ hotel.defaultCurrencyCode }}</td>
                    <td>{{ hotelStatusTranslationKey(hotel.status) | t }}</td>
                    <td>
                      @if (hotel.isDefaultHotel) {
                        <span class="hotel-default-badge">{{ 'hotelList.defaultBadge' | t }}</span>
                      } @else {
                        {{ 'common.no' | t }}
                      }
                    </td>
                    <td>{{ hotel.createdOnUtc | date: 'dd-MMM-yyyy' }}</td>
                    <td class="amenity-actions">
                      @if (canEditHotel()) {
                        <a class="amenity-row-action edit-icon-action" [routerLink]="[hotel.hotelId, 'edit']">{{ 'common.edit' | t }}</a>
                      }
                      @if (canManageLifecycle()) {
                        <button
                          class="amenity-row-action warn"
                          type="button"
                          [disabled]="isRowBusy(hotel)"
                          [attr.aria-busy]="isRowBusy(hotel)"
                          (click)="toggleStatus(hotel)"
                        >
                          {{ hotel.status === 'Active' ? ('hotelList.inactivate' | t) : ('hotelList.activate' | t) }}
                        </button>
                        @if (hotel.isDefaultHotel) {
                          <span class="hotel-default-badge action-badge">{{ 'hotelList.defaultBadge' | t }}</span>
                        } @else {
                          <button
                            class="amenity-row-action"
                            type="button"
                            [disabled]="!canSetDefault(hotel) || isRowBusy(hotel)"
                            [title]="setDefaultTitle(hotel)"
                            (click)="setDefault(hotel)"
                          >
                            {{ 'hotelList.setDefault' | t }}
                          </button>
                        }
                      }
                      @if (canDeleteHotel()) {
                        <button
                          class="amenity-row-action warn delete-icon-action"
                          type="button"
                          [disabled]="isRowBusy(hotel)"
                          (click)="deleteHotel(hotel)"
                        >
                          {{ 'common.delete' | t }}
                        </button>
                      }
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
    </section>
  `,
})
export class HotelListComponent {
  private readonly auth = inject(AuthService);
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly translations = inject(TranslationService);

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly success = signal<string | null>(null);
  readonly busyHotelId = signal<string | null>(null);
  readonly totalCount = signal(0);
  readonly hasRows = computed(() => this.hotels().length > 0);
  readonly canCreateHotel = computed(() => this.auth.hasPermission('hotel.create'));
  readonly canEditHotel = computed(() => this.auth.hasAnyPermission([
    'hotel.standard.edit',
    'hotel.operations.edit',
    'hotel.policy.edit',
    'hotel.billing.edit',
    'hotel.sequence.manage',
    'hotel.media.edit',
    'hotel.structure.manage',
  ]));
  readonly canManageLifecycle = computed(() => this.auth.hasPermission('hotel.lifecycle.manage'));
  readonly canDeleteHotel = computed(() => this.auth.hasPermission('hotel.delete'));

  search = '';
  status = '';
  page = 1;
  size = 8;

  constructor() {
    this.load();
  }

  load(preserveSuccess = false) {
    this.loading.set(true);
    this.error.set(null);
    if (!preserveSuccess) {
      this.success.set(null);
    }
    this.hotelsApi
      .listHotels({ search: this.search, status: this.status, page: this.page, size: this.size })
      .subscribe({
        next: result => {
          this.hotels.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: () => {
          this.error.set(this.t('propertySetup.couldNotLoadHotels', 'Could not load hotels.'));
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

  toggleStatus(hotel: HotelPropertyListItem) {
    if (!this.canManageLifecycle() || this.isRowBusy(hotel)) return;
    if (hotel.status === 'Active' && hotel.isDefaultHotel && this.hasOtherActiveHotel(hotel)) {
      this.error.set(this.t(
        'hotelList.defaultInactivateBlocked',
        'Set another active hotel as default before inactivating this hotel.'
      ));
      this.success.set(null);
      return;
    }

    const activating = hotel.status !== 'Active';
    const request =
      activating
        ? this.hotelsApi.activateHotel(hotel.hotelId)
        : this.hotelsApi.inactivateHotel(hotel.hotelId);
    const successMessage = activating
      ? this.t('hotelList.activateSucceeded', 'Hotel activated.')
      : this.t('hotelList.inactivateSucceeded', 'Hotel inactivated.');
    this.runRowAction(hotel, request, successMessage, this.t('hotelList.statusUpdateFailed', 'Status update failed.'));
  }

  setDefault(hotel: HotelPropertyListItem) {
    if (!this.canManageLifecycle() || this.isRowBusy(hotel)) return;
    if (!this.canSetDefault(hotel)) {
      this.error.set(this.t('hotelList.defaultRequiresActive', 'Activate hotel before setting as default.'));
      this.success.set(null);
      return;
    }

    const confirmed = window.confirm(this.t(
      'hotelList.setDefaultConfirm',
      'Set {name} as the default hotel? This will clear the previous default hotel in this scope.',
      { name: hotel.hotelName }
    ));
    if (!confirmed) return;

    this.runRowAction(
      hotel,
      this.hotelsApi.setDefaultHotel(hotel.hotelId),
      this.t('hotelList.defaultUpdateSucceeded', 'Default hotel updated.'),
      this.t('hotelList.defaultUpdateFailed', 'Default hotel update failed.')
    );
  }

  deleteHotel(hotel: HotelPropertyListItem) {
    if (!this.canDeleteHotel() || this.isRowBusy(hotel)) return;
    if (!window.confirm(this.t('common.deleteConfirm', 'Delete {name}?', { name: hotel.hotelName }))) return;
    this.runRowAction(
      hotel,
      this.hotelsApi.deleteHotel(hotel.hotelId),
      this.t('hotelList.deleteSucceeded', 'Hotel deleted.'),
      this.t('hotelList.deleteFailed', 'Hotel delete failed.')
    );
  }

  hotelStatusTranslationKey(status: string) {
    if (status === 'Draft') return 'hotelList.status.draft';
    if (status === 'Suspended') return 'hotelList.status.suspended';
    return status === 'Inactive' ? 'master.value.inactive' : 'master.value.active';
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  canSetDefault(hotel: HotelPropertyListItem) {
    return hotel.status === 'Active' && !hotel.isDefaultHotel;
  }

  isRowBusy(hotel: HotelPropertyListItem) {
    return this.busyHotelId() === hotel.hotelId;
  }

  setDefaultTitle(hotel: HotelPropertyListItem) {
    if (hotel.isDefaultHotel) return this.t('hotelList.alreadyDefault', 'Already the default hotel.');
    if (hotel.status !== 'Active') return this.t('hotelList.defaultRequiresActive', 'Activate hotel before setting as default.');
    return this.t('hotelList.setDefault', 'Set as Default');
  }

  private hasOtherActiveHotel(hotel: HotelPropertyListItem) {
    return this.hotels().some(row => row.hotelId !== hotel.hotelId && row.status === 'Active');
  }

  private runRowAction(hotel: HotelPropertyListItem, request: Observable<void>, successMessage: string, errorMessage: string) {
    this.error.set(null);
    this.success.set(null);
    this.busyHotelId.set(hotel.hotelId);
    request
      .pipe(finalize(() => this.busyHotelId.set(null)))
      .subscribe({
        next: () => {
          this.success.set(successMessage);
          this.load(true);
        },
        error: error => this.error.set(this.errorMessage(error, errorMessage)),
      });
  }

  private errorMessage(error: unknown, fallback: string) {
    if (typeof error === 'object' && error !== null && 'error' in error) {
      const body = (error as { error?: { message?: string } }).error;
      if (body?.message) return body.message;
    }

    return fallback;
  }
}
