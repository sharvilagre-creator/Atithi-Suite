import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject, forkJoin, takeUntil } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { HotelBookingPolicySettingsService } from '../../../core/services/hotel-booking-policy-settings.service';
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

@Component({
  selector: 'app-booking-policy-settings',
  standalone: true,
  imports: [FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, BookingPolicySettingsDialogComponent],
  template: `
    <section class="amenity-panel">
      <header class="amenity-panel-toolbar booking-policy-toolbar">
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
          <button type="button" class="amenity-primary-button" (click)="openDialog()">Add Policy</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading booking policy settings"></span></section>
      } @else if (error()) {
        <app-amenity-empty-state title="Unable to load booking policy settings" [message]="error()!" />
      } @else if (rows().length === 0) {
        <app-amenity-empty-state title="No booking policy settings found" message="Add policy settings for a hotel or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll">
            <table class="amenity-grid booking-policy-grid">
              <thead>
                <tr>
                  <th scope="col">Hotel Name</th>
                  <th scope="col">ID Proof Required</th>
                  <th scope="col">ID Proof Required At</th>
                  <th scope="col">Minimum Guest Age</th>
                  <th scope="col">Children Allowed</th>
                  <th scope="col">Pets Allowed</th>
                  <th scope="col">Smoking Allowed</th>
                  <th scope="col">Default Cancellation Policy</th>
                  <th scope="col">Default No-show Policy</th>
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
                    <td>{{ row.idProofRequired ? 'Yes' : 'No' }}</td>
                    <td>{{ row.idProofRequiredAt }}</td>
                    <td>{{ row.minimumGuestAge }}</td>
                    <td>{{ row.childrenAllowed ? 'Yes' : 'No' }}</td>
                    <td>{{ row.petsAllowed ? 'Yes' : 'No' }}</td>
                    <td>{{ row.smokingAllowed ? 'Yes' : 'No' }}</td>
                    <td>{{ row.defaultCancellationPolicyName || '-' }}</td>
                    <td>{{ row.defaultNoShowPolicyName || '-' }}</td>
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
          this.error.set(apiErrorMessage(err, 'Booking policy settings could not be loaded.'));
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
    if (dirty && !window.confirm('Discard unsaved booking policy settings changes?')) return;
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
        this.showToast(current ? 'Booking policy settings updated.' : 'Booking policy settings added.');
        this.load();
      },
      error: err => this.showToast(apiErrorMessage(err, 'Booking policy settings could not be saved.'), 'error', 4200),
    });
  }

  deleteSetting(row: HotelBookingPolicySettingsRow) {
    if (!window.confirm(`Delete booking policy settings for ${row.hotelName}?`)) return;
    this.settingsService
      .deleteSetting(row.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.showToast('Booking policy settings deleted.');
          this.load();
        },
        error: err => this.showToast(apiErrorMessage(err, 'Booking policy settings could not be deleted.'), 'error', 4200),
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
