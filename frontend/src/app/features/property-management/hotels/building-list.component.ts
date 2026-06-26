import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, type Observable } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import { HOTEL_PROPERTY_VALIDATION } from '../../../core/models/hotel-property.model';
import type { BuildingSelector, UpsertBuildingRequest } from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';

interface BuildingListRow extends BuildingSelector {
  hotelCode: string;
  hotelName: string;
  rowKey: string;
}

interface BuildingDraft extends UpsertBuildingRequest {
  hotelId: string;
}

@Component({
  selector: 'app-building-list',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, PmsScreenLoaderComponent],
  styleUrl: './building-list.component.css',
  template: `
    <section class="amenity-panel building-list-panel">
      <header class="amenity-panel-toolbar building-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            [placeholder]="'propertySetup.searchBuildings' | t"
            (ngModelChange)="search.set($event); resetListPage()"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'master.hotel' | t }}</span>
          <select [ngModel]="hotelFilter()" (ngModelChange)="hotelFilter.set($event); resetListPage()">
            <option value="">{{ 'master.allHotels' | t }}</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'common.status' | t }}</span>
          <select [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event); resetListPage()">
            <option value="">{{ 'master.allStatus' | t }}</option>
            <option value="Active">{{ 'master.value.active' | t }}</option>
            <option value="Inactive">{{ 'master.value.inactive' | t }}</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">{{ 'common.search' | t }}</button>
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="openDialog()">
            {{ 'propertySetup.addBuilding' | t }}
          </button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'propertySetup.loadingBuildings' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'propertySetup.unableToLoadBuildings' | t" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state [title]="'propertySetup.noBuildingsFound' | t" [message]="'propertySetup.emptyBuildings' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll building-table-scroll">
            <table class="amenity-grid building-property-grid">
              <thead>
                <tr>
                  <th>{{ 'master.hotelName' | t }}</th>
                  <th>{{ 'propertySetup.buildingCode' | t }}</th>
                  <th>{{ 'propertySetup.buildingName' | t }}</th>
                  <th>{{ 'common.description' | t }}</th>
                  <th>{{ 'common.displayOrder' | t }}</th>
                  <th>{{ 'common.status' | t }}</th>
                  <th>{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (building of pagedRows(); track building.rowKey) {
                  <tr>
                    <td>{{ building.hotelName }}</td>
                    <td>{{ building.buildingCode }}</td>
                    <td>{{ building.buildingName }}</td>
                    <td>{{ building.description || '-' }}</td>
                    <td>{{ building.displayOrder }}</td>
                    <td>{{ statusTranslationKey(building.status) | t }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="openDialog(building)">{{ 'common.edit' | t }}</button>
                      <button class="amenity-row-action warn delete-icon-action" type="button" (click)="removeBuilding(building)">{{ 'common.delete' | t }}</button>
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
            [exportTitle]="'Buildings'"
            [exportFileName]="'buildings'"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (dialogOpen()) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section
            class="amenity-modal building-modal"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="editingBuilding ? ('propertySetup.editBuilding' | t) : ('propertySetup.addBuilding' | t)"
            (click)="$event.stopPropagation()"
          >
            <h2 class="amenity-modal-title">{{ editingBuilding ? ('propertySetup.editBuilding' | t) : ('propertySetup.addBuilding' | t) }}</h2>
            <form class="amenity-dialog-form" #buildingForm="ngForm" (ngSubmit)="saveBuilding()">
              <section class="amenity-modal-body">
                <section class="building-dialog-grid">
                  <label class="amenity-field">
                    <span>{{ 'master.hotel' | t }} <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="buildingHotelId"
                      required
                      [disabled]="!!editingBuilding"
                      [(ngModel)]="buildingDraft.hotelId"
                      (ngModelChange)="changeDraftHotel($event)"
                    >
                      <option value="">{{ 'master.selectHotel' | t }}</option>
                      @for (hotel of hotels(); track hotel.hotelId) {
                        <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'propertySetup.buildingCode' | t }} <b>*</b></span>
                    <input class="amenity-input" name="buildingCode" required maxlength="30" [(ngModel)]="buildingDraft.buildingCode" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'propertySetup.buildingName' | t }} <b>*</b></span>
                    <input class="amenity-input" name="buildingName" required maxlength="100" [(ngModel)]="buildingDraft.buildingName" />
                  </label>
                  <label class="amenity-field span-3">
                    <span>{{ 'common.description' | t }}</span>
                    <textarea class="amenity-input" name="buildingDescription" rows="3" [(ngModel)]="buildingDraft.description"></textarea>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'common.displayOrder' | t }}</span>
                    <input class="amenity-input" type="number" min="0" name="buildingDisplayOrder" [(ngModel)]="buildingDraft.displayOrder" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'common.status' | t }} <b>*</b></span>
                    <select class="amenity-select" name="buildingStatus" required [(ngModel)]="buildingDraft.status">
                      <option value="Active">{{ 'master.value.active' | t }}</option>
                      <option value="Inactive">{{ 'master.value.inactive' | t }}</option>
                    </select>
                  </label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="closeDialog(!!buildingForm.dirty)">
                  {{ 'common.cancel' | t }}
                </button>
                <button class="amenity-primary-button" type="submit" [disabled]="saving()">{{ 'common.save' | t }}</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class BuildingListComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rows = signal<BuildingListRow[]>([]);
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

  buildingDraft: BuildingDraft = this.emptyBuilding();
  editingBuilding: BuildingListRow | null = null;

  readonly filteredRows = computed(() => {
    const search = this.search().trim().toUpperCase();
    const hotelId = this.hotelFilter();
    const status = this.statusFilter();

    return this.rows().filter(row => {
      const matchesHotel = !hotelId || row.hotelId === hotelId;
      const matchesStatus = !status || row.status === status;
      const searchable = `${row.hotelName} ${row.hotelCode} ${row.buildingCode} ${row.buildingName} ${row.description ?? ''}`.toUpperCase();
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
          this.buildingDraft = this.emptyBuilding();
          this.loading.set(false);
          return;
        }

        forkJoin(result.items.map(hotel => this.roomApi.listBuildings(hotel.hotelId))).subscribe({
          next: buildingLists => {
            const rows = result.items.flatMap((hotel, index) =>
              buildingLists[index].map(building => ({
                ...building,
                hotelCode: hotel.hotelCode,
                hotelName: hotel.hotelName,
                rowKey: `${hotel.hotelId}:${building.id}`,
              }))
            );
            this.rows.set(this.sortRows(rows));
            this.ensureDraftHotel();
            this.loading.set(false);
          },
          error: () => {
            this.error.set(this.t('propertySetup.couldNotLoadBuildings', 'Could not load building details.'));
            this.loading.set(false);
          },
        });
      },
      error: () => {
        this.error.set(this.t('propertySetup.couldNotLoadHotels', 'Could not load hotels.'));
        this.loading.set(false);
      },
    });
  }

  changeDraftHotel(hotelId: string) {
    if (this.editingBuilding) return;
    this.buildingDraft.hotelId = hotelId;
    this.buildingDraft.displayOrder = this.nextDisplayOrder(hotelId);
  }

  changePage(event: AmenityPageEvent) {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
  }

  resetListPage() {
    this.page.set(1);
  }

  openDialog(building: BuildingListRow | null = null) {
    if (building) {
      this.editingBuilding = building;
      this.buildingDraft = {
        hotelId: building.hotelId,
        buildingCode: building.buildingCode,
        buildingName: building.buildingName,
        description: building.description ?? '',
        displayOrder: building.displayOrder,
        status: building.status,
      };
    } else {
      this.editingBuilding = null;
      this.buildingDraft = this.emptyBuilding(this.hotelFilter() || this.hotels()[0]?.hotelId || '');
    }
    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm(this.t('propertySetup.discardBuildingChanges', 'Discard unsaved building changes?'))) return;
    this.dialogOpen.set(false);
    this.cancelBuildingEdit();
  }

  saveBuilding() {
    const hotelId = this.buildingDraft.hotelId;
    const building = this.normalizedBuilding(this.buildingDraft);

    if (!hotelId) {
      this.showToast(this.t('propertySetup.hotelRequired', 'Hotel is required.'), 'error', 4200);
      return;
    }
    if (!building.buildingCode || !building.buildingName) {
      this.showToast(this.t('propertySetup.buildingRequired', 'Building code and building name are required.'), 'error', 4200);
      return;
    }
    if (!HOTEL_PROPERTY_VALIDATION.hotelCodePattern.test(building.buildingCode)) {
      this.showToast(
        this.t('propertySetup.buildingCodePattern', 'Building code may contain uppercase letters, numbers, hyphen, and underscore only.'),
        'error',
        4200
      );
      return;
    }

    const duplicate = this.rows().some(row =>
      row.hotelId === hotelId &&
      row.id !== this.editingBuilding?.id &&
      row.buildingCode.toUpperCase() === building.buildingCode
    );
    if (duplicate) {
      this.showToast(this.t('propertySetup.buildingCodeUnique', 'Building code must be unique for this hotel.'), 'error', 4200);
      return;
    }

    const isEdit = Boolean(this.editingBuilding);
    const request$: Observable<unknown> = this.editingBuilding
      ? this.roomApi.updateBuilding(hotelId, this.editingBuilding.id, building)
      : this.roomApi.createBuilding(hotelId, building);

    this.saving.set(true);
    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.cancelBuildingEdit();
        this.showToast(isEdit ? this.t('propertySetup.buildingUpdated', 'Building updated.') : this.t('propertySetup.buildingAdded', 'Building added.'));
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? this.t('propertySetup.buildingSaveFailed', 'Building save failed. Please verify required fields.'), 'error', 4200);
      },
    });
  }

  removeBuilding(building: BuildingListRow) {
    if (!window.confirm(this.t('common.deleteConfirm', 'Delete {name}?', { name: building.buildingName }))) return;

    this.saving.set(true);
    this.roomApi.deleteBuilding(building.hotelId, building.id).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast(this.t('propertySetup.buildingDeleted', 'Building deleted.'));
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? this.t('propertySetup.buildingDeleteFailed', 'Building delete failed.'), 'error', 4200);
      },
    });
  }

  cancelBuildingEdit() {
    const hotelId = this.hotelFilter() || this.buildingDraft.hotelId || this.hotels()[0]?.hotelId || '';
    this.editingBuilding = null;
    this.buildingDraft = this.emptyBuilding(hotelId);
  }

  statusTranslationKey(status: string) {
    return status === 'Inactive' ? 'master.value.inactive' : 'master.value.active';
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private ensureDraftHotel() {
    if (!this.buildingDraft.hotelId && this.hotels()[0]) {
      this.buildingDraft = this.emptyBuilding(this.hotels()[0].hotelId);
    }
  }

  private emptyBuilding(hotelId = ''): BuildingDraft {
    return {
      hotelId,
      buildingCode: '',
      buildingName: '',
      description: '',
      displayOrder: this.nextDisplayOrder(hotelId),
      status: 'Active',
    };
  }

  private nextDisplayOrder(hotelId: string) {
    const buildings = this.rows().filter(row => row.hotelId === hotelId);
    return buildings.length ? Math.max(...buildings.map(row => Number(row.displayOrder ?? 0))) + 1 : 0;
  }

  private normalizedBuilding(building: BuildingDraft): UpsertBuildingRequest {
    return {
      buildingCode: building.buildingCode.trim().toUpperCase(),
      buildingName: building.buildingName.trim(),
      description: building.description?.trim() || undefined,
      displayOrder: Math.max(0, Number(building.displayOrder ?? 0)),
      status: building.status === 'Inactive' ? 'Inactive' : 'Active',
    };
  }

  private sortRows(rows: BuildingListRow[]) {
    return rows.sort((left, right) =>
      left.hotelName.localeCompare(right.hotelName) ||
      left.displayOrder - right.displayOrder ||
      left.buildingCode.localeCompare(right.buildingCode)
    );
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2400) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
