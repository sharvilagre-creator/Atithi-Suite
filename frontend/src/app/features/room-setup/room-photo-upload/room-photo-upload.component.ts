import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import type { RoomMaster, RoomPhoto } from '../../../core/models/room-setup.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { RoomMediaService } from '../../../core/services/room-media.service';
import { TranslationService } from '../../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

interface PhotoDraft {
  altText: string;
  displayOrder: number | null;
  status: string;
}

@Component({
  selector: 'app-room-photo-upload',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityEmptyStateComponent, AmenityToastComponent, PmsScreenLoaderComponent],
  template: `
    <section class="amenity-panel room-media-panel">
      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      <header class="amenity-panel-toolbar">
        <label class="amenity-toolbar-field">
          <span>{{ 'master.hotel' | t }}</span>
          <select class="amenity-select" [ngModel]="selectedHotelId()" (ngModelChange)="changeHotel($event)">
            <option value="">{{ 'master.selectHotel' | t }}</option>
            @for (hotel of hotels(); track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="amenity-toolbar-field">
          <span>{{ 'roomMaster.roomNumber' | t }}</span>
          <select class="amenity-select" [ngModel]="selectedRoomId()" (ngModelChange)="changeRoom($event)">
            <option value="">{{ 'roomPhoto.selectRoom' | t }}</option>
            @for (room of rooms(); track room.roomId) {
              <option [value]="room.roomId">{{ room.roomNumber }} - {{ room.roomTypeName }}</option>
            }
          </select>
        </label>
        <section class="toolbar-actions">
          <button class="amenity-primary-button" type="button" [disabled]="!selectedRoomId() || loading()" (click)="loadPhotos()">
            {{ 'common.refresh' | t }}
          </button>
        </section>
      </header>

      <form class="amenity-dialog-form" (ngSubmit)="uploadPhoto()">
        <section class="amenity-modal-body">
          <section class="room-dialog-grid">
            <label class="amenity-field">
              <span>{{ 'roomPhoto.file' | t }}</span>
              <input class="amenity-input" type="file" accept="image/jpeg,image/png,image/webp" (change)="selectFile($event)" />
            </label>
            <label class="amenity-field">
              <span>{{ 'roomPhoto.altText' | t }}</span>
              <input class="amenity-input" name="altText" maxlength="250" [(ngModel)]="draft.altText" />
            </label>
            <label class="amenity-field">
              <span>{{ 'master.displayOrder' | t }}</span>
              <input class="amenity-input" name="displayOrder" type="number" min="0" [(ngModel)]="draft.displayOrder" />
            </label>
            <label class="amenity-field">
              <span>{{ 'master.status' | t }}</span>
              <select class="amenity-select" name="photoStatus" [(ngModel)]="draft.status">
                <option value="Active">{{ 'common.active' | t }}</option>
                <option value="Inactive">{{ 'common.inactive' | t }}</option>
              </select>
            </label>
          </section>
        </section>
        <section class="amenity-modal-actions">
          <button class="amenity-primary-button" type="submit" [disabled]="saving() || !selectedRoomId() || !selectedFile()">
            {{ 'roomPhoto.upload' | t }}
          </button>
        </section>
      </form>

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomPhoto.loading' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomPhoto.unableToLoad' | t" [message]="error()!" />
      } @else if (!selectedRoomId()) {
        <app-amenity-empty-state [title]="'roomPhoto.selectRoomTitle' | t" [message]="'roomPhoto.selectRoomMessage' | t" />
      } @else if (photos().length === 0) {
        <app-amenity-empty-state [title]="'roomPhoto.emptyTitle' | t" [message]="'roomPhoto.emptyMessage' | t" />
      } @else {
        <section class="amenity-table-wrap">
          <section class="amenity-table-scroll" tabindex="0" [attr.aria-label]="'roomPhoto.table' | t">
            <table class="amenity-grid">
              <thead>
                <tr>
                  <th>{{ 'roomPhoto.preview' | t }}</th>
                  <th>{{ 'roomPhoto.fileName' | t }}</th>
                  <th>{{ 'roomPhoto.altText' | t }}</th>
                  <th>{{ 'master.displayOrder' | t }}</th>
                  <th>{{ 'roomPhoto.primary' | t }}</th>
                  <th>{{ 'master.status' | t }}</th>
                  <th>{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (photo of photos(); track photo.id) {
                  <tr>
                    <td>
                      @if (photo.fileUrl) {
                        <img class="room-photo-thumb" [src]="photo.fileUrl" [alt]="photo.altText || photo.fileName || 'Room photo'" />
                      } @else {
                        -
                      }
                    </td>
                    <td>{{ photo.fileName || '-' }}</td>
                    <td>{{ photo.altText || '-' }}</td>
                    <td>{{ photo.displayOrder }}</td>
                    <td>{{ photo.isPrimary ? ('common.yes' | t) : ('common.no' | t) }}</td>
                    <td>{{ photo.status }}</td>
                    <td class="amenity-actions">
                      <button class="amenity-row-action" type="button" [disabled]="photo.isPrimary || saving()" (click)="setPrimary(photo)">
                        {{ 'roomPhoto.makePrimary' | t }}
                      </button>
                      <button class="amenity-row-action warn" type="button" [disabled]="saving()" (click)="deletePhoto(photo)">
                        {{ 'common.delete' | t }}
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`
    .room-media-panel { display: grid; gap: 16px; }
    .room-photo-thumb { width: 84px; height: 56px; object-fit: cover; border-radius: 6px; border: 1px solid #d9e2ec; }
  `],
})
export class RoomPhotoUploadComponent {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly mediaApi = inject(RoomMediaService);
  private readonly translations = inject(TranslationService);
  private readonly route = inject(ActivatedRoute);
  private readonly initialHotelId = this.route.snapshot.queryParamMap.get('hotelId') ?? '';
  private readonly initialRoomId = this.route.snapshot.queryParamMap.get('roomId') ?? '';
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly hotels = signal<HotelPropertyListItem[]>([]);
  readonly rooms = signal<RoomMaster[]>([]);
  readonly photos = signal<RoomPhoto[]>([]);
  readonly selectedHotelId = signal('');
  readonly selectedRoomId = signal('');
  readonly selectedFile = signal<File | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);

  draft: PhotoDraft = {
    altText: '',
    displayOrder: null,
    status: 'Active',
  };

  constructor() {
    this.loadHotels();
  }

  loadHotels() {
    this.hotelsApi.listHotels({ page: 1, size: 100, status: 'Active' }).subscribe({
      next: result => {
        this.hotels.set(result.items);
        if (!this.selectedHotelId() && result.items.length > 0) {
          const hotelId = result.items.some(item => item.hotelId === this.initialHotelId)
            ? this.initialHotelId
            : result.items[0].hotelId;
          this.changeHotel(hotelId);
        }
      },
      error: () => this.error.set(this.t('roomPhoto.unableToLoadHotels', 'Unable to load hotels.')),
    });
  }

  changeHotel(hotelId: string) {
    this.selectedHotelId.set(hotelId);
    this.selectedRoomId.set('');
    this.photos.set([]);
    this.rooms.set([]);
    if (!hotelId) return;

    this.loading.set(true);
    this.roomApi.listRooms(hotelId, { page: 1, size: 100 }).subscribe({
      next: result => {
        this.rooms.set(result.items);
        this.loading.set(false);
        if (this.initialRoomId && result.items.some(item => item.roomId === this.initialRoomId)) {
          this.changeRoom(this.initialRoomId);
        }
      },
      error: () => {
        this.error.set(this.t('roomPhoto.unableToLoadRooms', 'Unable to load rooms.'));
        this.loading.set(false);
      },
    });
  }

  changeRoom(roomId: string) {
    this.selectedRoomId.set(roomId);
    this.photos.set([]);
    if (roomId) this.loadPhotos();
  }

  loadPhotos() {
    const roomId = this.selectedRoomId();
    if (!roomId) return;

    this.loading.set(true);
    this.error.set(null);
    this.mediaApi.listPhotos(roomId).subscribe({
      next: photos => {
        this.photos.set(photos);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(this.t('roomPhoto.unableToLoad', 'Unable to load room photos.'));
        this.loading.set(false);
      },
    });
  }

  selectFile(event: Event) {
    const input = event.target as HTMLInputElement;
    this.selectedFile.set(input.files?.[0] ?? null);
  }

  uploadPhoto() {
    const roomId = this.selectedRoomId();
    const file = this.selectedFile();
    if (!roomId || !file) {
      this.showToast(this.t('roomPhoto.selectFile', 'Select a room and photo file.'), 'error');
      return;
    }

    this.saving.set(true);
    this.mediaApi.uploadPhoto(roomId, file, {
      altText: this.draft.altText,
      displayOrder: this.draft.displayOrder,
      status: this.draft.status,
    }).subscribe({
      next: () => {
        this.saving.set(false);
        this.selectedFile.set(null);
        this.draft = { altText: '', displayOrder: null, status: 'Active' };
        this.showToast(this.t('roomPhoto.uploaded', 'Room photo uploaded.'));
        this.loadPhotos();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomPhoto.uploadFailed', 'Room photo could not be uploaded.')), 'error');
      },
    });
  }

  setPrimary(photo: RoomPhoto) {
    const roomId = this.selectedRoomId();
    if (!roomId) return;

    this.saving.set(true);
    this.mediaApi.setPrimaryPhoto(roomId, photo.id).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast(this.t('roomPhoto.primarySaved', 'Primary photo saved.'));
        this.loadPhotos();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomPhoto.primaryFailed', 'Primary photo could not be saved.')), 'error');
      },
    });
  }

  deletePhoto(photo: RoomPhoto) {
    const roomId = this.selectedRoomId();
    if (!roomId) return;

    this.saving.set(true);
    this.mediaApi.deletePhoto(roomId, photo.id).subscribe({
      next: () => {
        this.saving.set(false);
        this.showToast(this.t('roomPhoto.deleted', 'Room photo deleted.'));
        this.loadPhotos();
      },
      error: error => {
        this.saving.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomPhoto.deleteFailed', 'Room photo could not be deleted.')), 'error');
      },
    });
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private showToast(message: string, type: AmenityToastType = 'success') {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), 2600);
  }

  private t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}
