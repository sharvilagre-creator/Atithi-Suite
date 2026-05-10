import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject, forkJoin, takeUntil } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { HotelOperationalSettingsService } from '../../../core/services/hotel-operational-settings.service';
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

@Component({
  selector: 'app-operational-settings',
  standalone: true,
  imports: [FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, OperationalSettingsDialogComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar operational-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [(ngModel)]="search"
            #searchBox
            placeholder="Search by Hotel Code / Hotel Name"
            (keyup.enter)="applyFilters(searchBox.value)"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select class="amenity-select" [(ngModel)]="status" (change)="applyFilters(search)">
            <option value="">All</option>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button type="button" class="amenity-primary-button" (click)="applyFilters(searchBox.value)">Search</button>
          <button type="button" class="amenity-primary-button" (click)="openDialog()">Add Setting</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading operational settings"></span></section>
      } @else if (error()) {
        <app-amenity-empty-state title="Unable to load operational settings" [message]="error()!" />
      } @else if (rows().length === 0) {
        <app-amenity-empty-state title="No operational settings found" message="Add settings for a hotel or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid operational-settings-grid">
              <thead>
                <tr>
                  <th scope="col">Hotel Name</th>
                  <th scope="col">Check-in Time</th>
                  <th scope="col">Checkout Time</th>
                  <th scope="col">Minimum Nights</th>
                  <th scope="col">Maximum Nights</th>
                  <th scope="col">Same Day Booking</th>
                  <th scope="col">Overbooking Allowed</th>
                  <th scope="col">Auto Room Assignment</th>
                  <th scope="col">Default Checkout Room Status</th>
                  <th scope="col">Status</th>
                  <th scope="col">Actions</th>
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
                    <td>{{ row.sameDayBookingAllowed ? 'Yes' : 'No' }}</td>
                    <td>{{ row.overbookingAllowed ? 'Yes' : 'No' }}</td>
                    <td>{{ row.autoRoomAssignment ? 'Yes' : 'No' }}</td>
                    <td>{{ row.defaultRoomStatusOnCheckout }}</td>
                    <td>{{ row.status }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action" type="button" (click)="openDialog(row)">Edit</button>
                      <button class="amenity-row-action warn" type="button" (click)="deleteSetting(row)">Delete</button>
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
          this.error.set(apiErrorMessage(err, 'Operational settings could not be loaded.'));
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
    if (dirty && !window.confirm('Discard unsaved operational settings changes?')) return;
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
        this.showToast(current ? 'Operational settings updated.' : 'Operational settings added.');
        this.load();
      },
      error: err => this.showToast(apiErrorMessage(err, 'Operational settings could not be saved.'), 'error', 4200),
    });
  }

  deleteSetting(row: HotelOperationalSettingsRow) {
    if (!window.confirm(`Delete operational settings for ${row.hotelName}?`)) return;
    this.settingsService
      .deleteSetting(row.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.showToast('Operational settings deleted.');
          this.load();
        },
        error: err => this.showToast(apiErrorMessage(err, 'Operational settings could not be deleted.'), 'error', 4200),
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
}
