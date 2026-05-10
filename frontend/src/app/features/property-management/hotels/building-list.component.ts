import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  HOTEL_PROPERTY_VALIDATION,
  type CreateHotelWizardRequest,
  type HotelBuildingRequest,
  type HotelPropertyListItem,
} from '../../../core/models/hotel-property.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';

interface BuildingListRow extends HotelBuildingRequest {
  hotelId: string;
  hotelCode: string;
  hotelName: string;
  rowKey: string;
}

interface BuildingDraft extends HotelBuildingRequest {
  hotelId: string;
}

interface EditingBuildingKey {
  hotelId: string;
  id?: number;
  buildingCode: string;
}

@Component({
  selector: 'app-building-list',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityToastComponent],
  styleUrl: './building-list.component.css',
  template: `
    <section class="amenity-panel building-list-panel">
      <header class="amenity-panel-toolbar building-toolbar">
        <label class="amenity-toolbar-field">
          <input
            class="amenity-input"
            type="search"
            [ngModel]="search()"
            placeholder="Search by Hotel / Building"
            (ngModelChange)="search.set($event)"
          />
        </label>
        <label class="amenity-toolbar-field">
          <span>Hotel</span>
          <select [ngModel]="hotelFilter()" (ngModelChange)="hotelFilter.set($event)">
            <option value="">All Hotels</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>Status</span>
          <select [ngModel]="statusFilter()" (ngModelChange)="statusFilter.set($event)">
            <option value="">All Status</option>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" (click)="load()">Search</button>
          <button class="amenity-primary-button" type="button" [disabled]="loading()" (click)="openDialog()">Add Building</button>
        </section>
      </header>

      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      @if (loading()) {
        <section class="amenity-loading"><span class="amenity-spinner" aria-label="Loading buildings"></span></section>
      } @else if (error()) {
        <app-amenity-empty-state title="Unable to load buildings" [message]="error()!" />
      } @else if (filteredRows().length === 0) {
        <app-amenity-empty-state title="No buildings found" message="Add buildings for a hotel or adjust the filters." />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll building-table-scroll">
            <table class="amenity-grid building-property-grid">
              <thead>
                <tr>
                  <th>Hotel Name</th>
                  <th>Building Code</th>
                  <th>Building Name</th>
                  <th>Description</th>
                  <th>Display Order</th>
                  <th>Status</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                @for (building of filteredRows(); track building.rowKey) {
                  <tr>
                    <td>{{ building.hotelName }}</td>
                    <td>{{ building.buildingCode }}</td>
                    <td>{{ building.buildingName }}</td>
                    <td>{{ building.description || '-' }}</td>
                    <td>{{ building.displayOrder }}</td>
                    <td>{{ building.status }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action" type="button" (click)="openDialog(building)">Edit</button>
                      <button class="amenity-row-action warn" type="button" (click)="removeBuilding(building)">Delete</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
        </section>
      }

      @if (dialogOpen()) {
        <section class="amenity-modal-backdrop" role="presentation" (click)="closeDialog(true)">
          <section
            class="amenity-modal building-modal"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="editingBuildingKey ? 'Edit Building' : 'Add Building'"
            (click)="$event.stopPropagation()"
          >
            <h2 class="amenity-modal-title">{{ editingBuildingKey ? 'Edit Building' : 'Add Building' }}</h2>
            <form class="amenity-dialog-form" #buildingForm="ngForm" (ngSubmit)="saveBuilding()">
              <section class="amenity-modal-body">
                <section class="building-dialog-grid">
                  <label class="amenity-field">
                    <span>Hotel <b>*</b></span>
                    <select
                      class="amenity-select"
                      name="buildingHotelId"
                      required
                      [disabled]="!!editingBuildingKey"
                      [(ngModel)]="buildingDraft.hotelId"
                      (ngModelChange)="changeDraftHotel($event)"
                    >
                      <option value="">Select Hotel</option>
                      @for (hotel of hotels(); track hotel.hotelId) {
                        <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-field"><span>Building Code <b>*</b></span><input class="amenity-input" name="buildingCode" required maxlength="30" [(ngModel)]="buildingDraft.buildingCode" /></label>
                  <label class="amenity-field"><span>Building / Wing Name <b>*</b></span><input class="amenity-input" name="buildingName" required maxlength="150" [(ngModel)]="buildingDraft.buildingName" /></label>
                  <label class="amenity-field span-3"><span>Description</span><textarea class="amenity-input" name="buildingDescription" rows="3" [(ngModel)]="buildingDraft.description"></textarea></label>
                  <label class="amenity-field"><span>Display Order</span><input class="amenity-input" type="number" min="0" name="buildingDisplayOrder" [(ngModel)]="buildingDraft.displayOrder" /></label>
                  <label class="amenity-field"><span>Status <b>*</b></span><select class="amenity-select" name="buildingStatus" required [(ngModel)]="buildingDraft.status"><option>Active</option><option>Inactive</option></select></label>
                </section>
              </section>
              <footer class="amenity-modal-actions">
                <button class="amenity-cancel-button" type="button" [disabled]="saving()" (click)="closeDialog(!!buildingForm.dirty)">Cancel</button>
                <button class="amenity-primary-button" type="submit" [disabled]="saving()">Save</button>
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
  private hotelDrafts = new Map<string, CreateHotelWizardRequest>();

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
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  buildingDraft: BuildingDraft = this.emptyBuilding();
  editingBuildingKey: EditingBuildingKey | null = null;

  readonly filteredRows = computed(() => {
    const search = this.search().trim().toUpperCase();
    const hotelId = this.hotelFilter();
    const status = this.statusFilter();

    return this.rows().filter(row => {
      const matchesHotel = !hotelId || row.hotelId === hotelId;
      const matchesStatus = !status || row.status === status;
      const searchable = `${row.hotelName} ${row.hotelCode} ${row.buildingCode} ${row.buildingName}`.toUpperCase();
      return matchesHotel && matchesStatus && (!search || searchable.includes(search));
    });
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
          this.hotelDrafts.clear();
          this.rows.set([]);
          this.buildingDraft = this.emptyBuilding();
          this.loading.set(false);
          return;
        }

        forkJoin(result.items.map(hotel => this.hotelsApi.getHotel(hotel.hotelId))).subscribe({
          next: drafts => {
            this.hotelDrafts = new Map(result.items.map((hotel, index) => [hotel.hotelId, drafts[index]]));
            this.refreshRows();
            this.ensureDraftHotel();
            this.loading.set(false);
          },
          error: () => {
            this.error.set('Could not load building details.');
            this.loading.set(false);
          },
        });
      },
      error: () => {
        this.error.set('Could not load hotels.');
        this.loading.set(false);
      },
    });
  }

  changeDraftHotel(hotelId: string) {
    if (this.editingBuildingKey) return;
    this.buildingDraft.hotelId = hotelId;
    this.buildingDraft.displayOrder = this.nextDisplayOrder(hotelId);
  }

  openDialog(building: BuildingListRow | null = null) {
    if (building) {
      this.editingBuildingKey = {
        hotelId: building.hotelId,
        id: building.id,
        buildingCode: building.buildingCode,
      };
      this.buildingDraft = {
        hotelId: building.hotelId,
        id: building.id,
        buildingCode: building.buildingCode,
        buildingName: building.buildingName,
        description: building.description,
        displayOrder: building.displayOrder,
        status: building.status,
      };
    } else {
      this.editingBuildingKey = null;
      this.buildingDraft = this.emptyBuilding(this.hotels()[0]?.hotelId || '');
    }
    this.dialogOpen.set(true);
  }

  closeDialog(dirty = false) {
    if (dirty && !window.confirm('Discard unsaved building changes?')) return;
    this.dialogOpen.set(false);
    this.cancelBuildingEdit();
  }

  saveBuilding() {
    const hotelId = this.buildingDraft.hotelId;
    const hotelDraft = this.hotelDrafts.get(hotelId);
    const building = this.normalizedBuilding(this.buildingDraft);

    if (!hotelId || !hotelDraft) {
      this.showToast('Hotel is required.', 'error', 4200);
      return;
    }
    if (!building.buildingCode || !building.buildingName) {
      this.showToast('Building code and building name are required.', 'error', 4200);
      return;
    }
    if (!HOTEL_PROPERTY_VALIDATION.hotelCodePattern.test(building.buildingCode)) {
      this.showToast('Building code may contain uppercase letters, numbers, hyphen, and underscore only.', 'error', 4200);
      return;
    }

    const existingIndex = this.findBuildingIndex(hotelDraft.buildings, this.editingBuildingKey);
    const duplicate = hotelDraft.buildings.some((row, index) => {
      if (index === existingIndex) return false;
      return row.buildingCode.toUpperCase() === building.buildingCode;
    });
    if (duplicate) {
      this.showToast('Building code must be unique for this hotel.', 'error', 4200);
      return;
    }

    if (this.editingBuildingKey) {
      if (existingIndex < 0) {
        this.showToast('Selected building could not be found.', 'error', 4200);
        return;
      }
      hotelDraft.buildings[existingIndex] = { ...hotelDraft.buildings[existingIndex], ...building };
    } else {
      hotelDraft.buildings.push(building);
    }

    this.persistHotel(hotelId, hotelDraft, this.editingBuildingKey ? 'Building updated.' : 'Building added.');
  }

  removeBuilding(building: BuildingListRow) {
    if (!window.confirm(`Delete ${building.buildingName}?`)) return;
    const hotelDraft = this.hotelDrafts.get(building.hotelId);
    if (!hotelDraft) {
      this.showToast('Selected hotel could not be found.', 'error', 4200);
      return;
    }

    const index = this.findBuildingIndex(hotelDraft.buildings, building);
    if (index < 0) {
      this.showToast('Selected building could not be found.', 'error', 4200);
      return;
    }

    hotelDraft.buildings.splice(index, 1);
    this.persistHotel(building.hotelId, hotelDraft, 'Building deleted.');
  }

  cancelBuildingEdit() {
    const hotelId = this.buildingDraft.hotelId || this.hotels()[0]?.hotelId || '';
    this.editingBuildingKey = null;
    this.buildingDraft = this.emptyBuilding(hotelId);
  }

  private persistHotel(hotelId: string, hotelDraft: CreateHotelWizardRequest, successMessage: string) {
    const request: CreateHotelWizardRequest = {
      ...hotelDraft,
      buildings: hotelDraft.buildings.map(row => this.normalizedBuilding(row)),
    };

    this.saving.set(true);
    this.hotelsApi.updateHotel(hotelId, request).subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.cancelBuildingEdit();
        this.showToast(successMessage);
        this.load();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(error?.error?.message ?? 'Building save failed. Please verify required fields.', 'error', 4200);
        this.load();
      },
    });
  }

  private refreshRows() {
    const rows = this.hotels().flatMap(hotel => {
      const draft = this.hotelDrafts.get(hotel.hotelId);
      return (draft?.buildings ?? []).map((building, index) => ({
        ...building,
        hotelId: hotel.hotelId,
        hotelCode: hotel.hotelCode,
        hotelName: hotel.hotelName,
        rowKey: `${hotel.hotelId}:${building.id ?? index}:${building.buildingCode}`,
      }));
    });

    this.rows.set(
      rows.sort((left, right) =>
        left.hotelName.localeCompare(right.hotelName) ||
        left.displayOrder - right.displayOrder ||
        left.buildingCode.localeCompare(right.buildingCode)
      )
    );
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
    const buildings = this.hotelDrafts.get(hotelId)?.buildings ?? [];
    return buildings.length ? Math.max(...buildings.map(row => Number(row.displayOrder ?? 0))) + 1 : 0;
  }

  private normalizedBuilding(building: HotelBuildingRequest): HotelBuildingRequest {
    return {
      id: building.id,
      buildingCode: building.buildingCode.trim().toUpperCase(),
      buildingName: building.buildingName.trim(),
      description: building.description?.trim() || undefined,
      displayOrder: Math.max(0, Number(building.displayOrder ?? 0)),
      status: building.status === 'Inactive' ? 'Inactive' : 'Active',
    };
  }

  private findBuildingIndex(buildings: HotelBuildingRequest[], key: EditingBuildingKey | BuildingListRow | null) {
    if (!key) return -1;
    if (key.id) {
      return buildings.findIndex(row => row.id === key.id);
    }
    return buildings.findIndex(row => row.buildingCode.toUpperCase() === key.buildingCode.toUpperCase());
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
