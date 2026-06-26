import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, type Observable } from 'rxjs';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type { BuildingSelector, FloorMaster, UpsertFloorRequest } from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../../amenities-master/shared/amenity-pager.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';

interface FloorListRow extends FloorMaster {
  hotelCode: string;
  hotelName: string;
  rowKey: string;
}

interface FloorDraft extends UpsertFloorRequest {
  hotelId: string;
}

@Component({
  selector: 'app-property-floor-list',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityPagerComponent, AmenityToastComponent, PmsScreenLoaderComponent],
  styleUrl: './floor-list.component.css',
  template: `
    <section class="amenity-panel floor-list-panel">
      <header class="amenity-panel-toolbar floor-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            [placeholder]="'propertySetup.searchFloors' | t"
            (ngModelChange)="search.set($event); resetListPage()"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'master.hotel' | t }}</span>
          <select [ngModel]="hotelFilter()" (ngModelChange)="changeHotelFilter($event)">
            <option value="">{{ 'master.allHotels' | t }}</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.buildingWing' | t }}</span>
          <select [ngModel]="buildingFilter()" (ngModelChange)="buildingFilter.set($event); resetListPage()">
            <option [ngValue]="0">{{ 'roomMaster.allBuildings' | t }}</option>
            @for (building of filterBuildings(); track building.id) {
              <option [ngValue]="building.id">{{ building.buildingName }}</option>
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
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="openDialog()">{{ 'propertySetup.addFloor' | t }}</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'propertySetup.loadingFloors' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'propertySetup.unableToLoadFloors' | t" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state [title]="'propertySetup.noFloorsFound' | t" [message]="'propertySetup.emptyFloors' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll floor-table-scroll">
            <table class="amenity-grid floor-property-grid">
              <thead>
                <tr>
                  <th>{{ 'master.hotelName' | t }}</th>
                  <th>{{ 'propertySetup.buildingName' | t }}</th>
                  <th>{{ 'propertySetup.floorCode' | t }}</th>
                  <th>{{ 'propertySetup.floorName' | t }}</th>
                  <th>{{ 'propertySetup.floorNumber' | t }}</th>
                  <th>{{ 'common.displayOrder' | t }}</th>
                  <th>{{ 'common.status' | t }}</th>
                  <th>{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (floor of pagedRows(); track floor.rowKey) {
                  <tr>
                    <td>{{ floor.hotelName }}</td>
                    <td>{{ floor.buildingName || '-' }}</td>
                    <td>{{ floor.floorCode }}</td>
                    <td>{{ floor.floorName }}</td>
                    <td>{{ floor.floorNumber ?? '-' }}</td>
                    <td>{{ floor.displayOrder }}</td>
                    <td>{{ statusTranslationKey(floor.status) | t }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action edit-icon-action" type="button" (click)="openDialog(floor)">{{ 'common.edit' | t }}</button>
                      <button class="amenity-row-action warn delete-icon-action" type="button" (click)="removeFloor(floor)">{{ 'common.delete' | t }}</button>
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
            [exportTitle]="'Floors'"
            [exportFileName]="'floors'"
            (page)="changePage($event)"
          />
        </section>
      }

      @if (dialogOpen()) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section
            class="amenity-modal floor-modal"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="editingFloor ? ('propertySetup.editFloor' | t) : ('propertySetup.addFloor' | t)"
            (click)="$event.stopPropagation()"
          >
            <h2 class="amenity-modal-title">{{ editingFloor ? ('propertySetup.editFloor' | t) : ('propertySetup.addFloor' | t) }}</h2>
            <form class="amenity-dialog-form" #floorForm="ngForm" (ngSubmit)="saveFloor()">
              <section class="amenity-modal-body">
                <section class="floor-dialog-grid">
                  <label class="amenity-field">
                    <span>{{ 'master.hotel' | t }} <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="floorHotelId"
                      required
                      [disabled]="!!editingFloor"
                      [(ngModel)]="floorDraft.hotelId"
                      (ngModelChange)="changeDraftHotel($event)"
                    >
                      <option value="">{{ 'master.selectHotel' | t }}</option>
                      @for (hotel of hotels(); track hotel.hotelId) {
                        <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'roomMaster.buildingWing' | t }} <b>*</b></span>
                    <select class="amenity-select" name="buildingId" required [(ngModel)]="floorDraft.buildingId">
                      <option [ngValue]="0">{{ 'roomMaster.selectBuildingWing' | t }}</option>
                      @for (building of draftBuildings(); track building.id) {
                        <option [ngValue]="building.id">{{ building.buildingName }} ({{ building.buildingCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'propertySetup.floorCode' | t }} <b>*</b></span>
                    <input class="amenity-input" name="floorCode" required maxlength="30" [(ngModel)]="floorDraft.floorCode" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'propertySetup.floorName' | t }} <b>*</b></span>
                    <input class="amenity-input" name="floorName" required maxlength="100" [(ngModel)]="floorDraft.floorName" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'propertySetup.floorNumber' | t }}</span>
                    <input class="amenity-input" type="number" name="floorNumber" [(ngModel)]="floorDraft.floorNumber" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'common.displayOrder' | t }}</span>
                    <input class="amenity-input" type="number" min="0" name="displayOrder" [(ngModel)]="floorDraft.displayOrder" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ 'common.status' | t }} <b>*</b></span>
                    <select class="amenity-select" name="status" required [(ngModel)]="floorDraft.status">
                      <option value="Active">{{ 'master.value.active' | t }}</option>
                      <option value="Inactive">{{ 'master.value.inactive' | t }}</option>
                    </select>
                  </label>
                  <label class="amenity-field span-3">
                    <span>{{ 'common.description' | t }}</span>
                    <textarea class="amenity-input" name="description" rows="3" [(ngModel)]="floorDraft.description"></textarea>
                  </label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="closeDialog(!!floorForm.dirty)">{{ 'common.cancel' | t }}</button>
                <button class="amenity-primary-button" type="submit" [disabled]="saving()">{{ 'common.save' | t }}</button>
              </footer>
            </form>
          </section>
        </section>
      }
    </section>
  `,
})
export class PropertyFloorListComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rows = signal<FloorListRow[]>([]);
  readonly buildingsByHotel = signal(new Map<string, BuildingSelector[]>());
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  readonly dialogOpen = signal(false);
  readonly search = signal('');
  readonly hotelFilter = signal('');
  readonly buildingFilter = signal(0);
  readonly statusFilter = signal('');
  readonly page = signal(1);
  readonly pageSize = signal(20);
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  floorDraft: FloorDraft = this.emptyFloor();
  editingFloor: FloorListRow | null = null;

  readonly filterBuildings = computed(() => {
    const hotelId = this.hotelFilter();
    const maps = this.buildingsByHotel();
    const buildings = hotelId
      ? maps.get(hotelId) ?? []
      : Array.from(maps.values()).flat();

    return buildings
      .filter((building, index, all) => all.findIndex(row => row.id === building.id) === index)
      .sort((left, right) => left.buildingName.localeCompare(right.buildingName));
  });

  readonly filteredRows = computed(() => {
    const search = this.search().trim().toUpperCase();
    const hotelId = this.hotelFilter();
    const buildingId = this.buildingFilter();
    const status = this.statusFilter();

    return this.rows().filter(row => {
      const matchesHotel = !hotelId || row.hotelId === hotelId;
      const matchesBuilding = !buildingId || row.buildingId === buildingId;
      const matchesStatus = !status || row.status === status;
      const searchable = `${row.hotelName} ${row.hotelCode} ${row.buildingName ?? ''} ${row.floorCode} ${row.floorName}`.toUpperCase();
      return matchesHotel && matchesBuilding && matchesStatus && (!search || searchable.includes(search));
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
          this.buildingsByHotel.set(new Map());
          this.floorDraft = this.emptyFloor();
          this.loading.set(false);
          return;
        }

        forkJoin(
          result.items.map(hotel =>
            forkJoin({
              buildings: this.roomApi.listBuildings(hotel.hotelId),
              floors: this.roomApi.listFloors(hotel.hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }),
            })
          )
        ).subscribe({
          next: details => {
            const buildings = new Map<string, BuildingSelector[]>();
            const rows: FloorListRow[] = [];

            result.items.forEach((hotel, index) => {
              buildings.set(hotel.hotelId, details[index].buildings);
              rows.push(
                ...details[index].floors.items.map(floor => ({
                  ...floor,
                  hotelCode: hotel.hotelCode,
                  hotelName: hotel.hotelName,
                  rowKey: `${hotel.hotelId}:${floor.id}`,
                }))
              );
            });

            this.buildingsByHotel.set(buildings);
            this.rows.set(this.sortRows(rows));
            this.ensureDraftHotel();
            this.loading.set(false);
          },
          error: () => {
            this.error.set(this.t('propertySetup.couldNotLoadFloors', 'Could not load floor details.'));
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

  changeHotelFilter(hotelId: string) {
    this.hotelFilter.set(hotelId);
    this.buildingFilter.set(0);
    this.resetListPage();
  }

  changeDraftHotel(hotelId: string) {
    if (this.editingFloor) return;
    this.floorDraft.hotelId = hotelId;
    this.floorDraft.buildingId = this.firstBuildingId(hotelId);
    this.floorDraft.displayOrder = this.nextDisplayOrder(hotelId);
  }

  changePage(event: AmenityPageEvent) {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
  }

  resetListPage() {
    this.page.set(1);
  }

  draftBuildings() {
    return this.buildingsByHotel().get(this.floorDraft.hotelId) ?? [];
  }

  openDialog(floor: FloorListRow | null = null) {
    if (floor) {
      this.editingFloor = floor;
      this.floorDraft = {
        hotelId: floor.hotelId,
        buildingId: floor.buildingId,
        floorCode: floor.floorCode,
        floorName: floor.floorName,
        floorNumber: floor.floorNumber,
        description: floor.description,
        displayOrder: floor.displayOrder,
        status: floor.status,
      };
    } else {
      this.editingFloor = null;
      const hotelId = this.hotelFilter() || this.hotels()[0]?.hotelId || '';
      this.floorDraft = this.emptyFloor(hotelId);
    }

    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm(this.t('propertySetup.discardFloorChanges', 'Discard unsaved floor changes?'))) return;
    this.dialogOpen.set(false);
    this.cancelFloorEdit();
  }

  saveFloor() {
    const hotelId = this.floorDraft.hotelId;
    const request = this.normalizedFloor(this.floorDraft);

    if (!hotelId) {
      this.showToast(this.t('propertySetup.hotelRequired', 'Hotel is required.'), 'error', 4200);
      return;
    }
    if (!request.buildingId) {
      this.showToast(this.t('propertySetup.buildingRequiredField', 'Building / Wing is required.'), 'error', 4200);
      return;
    }
    if (!request.floorCode || !request.floorName) {
      this.showToast(this.t('propertySetup.floorRequired', 'Floor code and floor name are required.'), 'error', 4200);
      return;
    }

    const successMessage = this.editingFloor
      ? this.t('propertySetup.floorUpdated', 'Floor updated.')
      : this.t('propertySetup.floorAdded', 'Floor added.');
    this.saving.set(true);
    const request$: Observable<unknown> = this.editingFloor
      ? this.roomApi.updateFloor(hotelId, this.editingFloor.id, request)
      : this.roomApi.createFloor(hotelId, request);

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.cancelFloorEdit();
        this.showToast(successMessage);
        this.load();
      },
      error: (error: { error?: { message?: string } }) => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? this.t('propertySetup.floorSaveFailed', 'Floor save failed. Please verify required fields.'), 'error', 4200);
      },
    });
  }

  removeFloor(floor: FloorListRow) {
    if (!window.confirm(this.t('common.deleteConfirm', 'Delete {name}?', { name: floor.floorName }))) return;

    this.saving.set(true);
    this.roomApi.deleteFloor(floor.hotelId, floor.id).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast(this.t('propertySetup.floorDeleted', 'Floor deleted.'));
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? this.t('propertySetup.floorDeleteFailed', 'Floor delete failed.'), 'error', 4200);
      },
    });
  }

  cancelFloorEdit() {
    const hotelId = this.hotelFilter() || this.floorDraft.hotelId || this.hotels()[0]?.hotelId || '';
    this.editingFloor = null;
    this.floorDraft = this.emptyFloor(hotelId);
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  statusTranslationKey(status: string) {
    return status === 'Inactive' ? 'master.value.inactive' : 'master.value.active';
  }

  private ensureDraftHotel() {
    if (!this.floorDraft.hotelId && this.hotels()[0]) {
      this.floorDraft = this.emptyFloor(this.hotels()[0].hotelId);
    }
  }

  private emptyFloor(hotelId = ''): FloorDraft {
    return {
      hotelId,
      buildingId: this.firstBuildingId(hotelId),
      floorCode: '',
      floorName: '',
      floorNumber: null,
      description: '',
      displayOrder: this.nextDisplayOrder(hotelId),
      status: 'Active',
    };
  }

  private firstBuildingId(hotelId: string) {
    return this.buildingsByHotel().get(hotelId)?.find(building => building.status === 'Active')?.id ?? 0;
  }

  private nextDisplayOrder(hotelId: string) {
    const floors = this.rows().filter(row => row.hotelId === hotelId);
    return floors.length ? Math.max(...floors.map(row => Number(row.displayOrder ?? 0))) + 1 : 0;
  }

  private normalizedFloor(floor: FloorDraft): UpsertFloorRequest {
    return {
      buildingId: Number(floor.buildingId ?? 0),
      floorCode: floor.floorCode.trim().toUpperCase(),
      floorName: floor.floorName.trim(),
      floorNumber: floor.floorNumber === null || floor.floorNumber === undefined ? null : Number(floor.floorNumber),
      description: floor.description?.trim() || undefined,
      displayOrder: Math.max(0, Number(floor.displayOrder ?? 0)),
      status: floor.status === 'Inactive' ? 'Inactive' : 'Active',
    };
  }

  private sortRows(rows: FloorListRow[]) {
    return rows.sort((left, right) =>
      left.hotelName.localeCompare(right.hotelName) ||
      (left.buildingName ?? '').localeCompare(right.buildingName ?? '') ||
      left.displayOrder - right.displayOrder ||
      left.floorCode.localeCompare(right.floorCode)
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
