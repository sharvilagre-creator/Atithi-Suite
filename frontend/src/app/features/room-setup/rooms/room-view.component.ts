import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import type { RoomMaster } from '../../../core/models/room-setup.model';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { AmenityEmptyStateComponent } from '../../amenities-master/shared/amenity-empty-state.component';
import { PmsScreenLoaderComponent } from '../../../shared/pms-ui';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

@Component({
  selector: 'app-room-view',
  standalone: true,
  imports: [CommonModule, TranslatePipe, AmenityEmptyStateComponent, PmsScreenLoaderComponent],
  styleUrl: './room-list.component.css',
  template: `
    <section class="amenity-panel room-list-panel">
      <header class="amenity-panel-toolbar room-toolbar">
        <h2 class="amenity-modal-title">{{ 'roomMaster.roomDetails' | t }}</h2>
        <section class="toolbar-actions">
          <button class="amenity-cancel-button" type="button" (click)="back()">{{ 'common.back' | t }}</button>
          @if (room(); as currentRoom) {
            <button class="amenity-primary-button" type="button" (click)="edit(currentRoom.roomId)">{{ 'common.edit' | t }}</button>
          }
        </section>
      </header>

      @if (loading()) {
        <app-pms-screen-loader mode="inline" [message]="'roomMaster.loadingRooms' | t" [subtext]="''"></app-pms-screen-loader>
      } @else if (error()) {
        <app-amenity-empty-state [title]="'roomMaster.unableToLoadRooms' | t" [message]="error()!" />
      } @else if (room(); as currentRoom) {
        <section class="amenity-table-wrap">
          <table class="amenity-grid room-property-grid">
            <tbody>
              <tr><th>{{ 'master.hotelName' | t }}</th><td>{{ currentRoom.hotelName }}</td></tr>
              <tr><th>{{ 'roomMaster.roomNumber' | t }}</th><td>{{ currentRoom.roomNumber }}</td></tr>
              <tr><th>{{ 'roomMaster.roomName' | t }}</th><td>{{ currentRoom.roomName || '-' }}</td></tr>
              <tr><th>{{ 'roomMaster.roomDisplayName' | t }}</th><td>{{ currentRoom.roomDisplayName || '-' }}</td></tr>
              <tr><th>{{ 'roomMaster.building' | t }}</th><td>{{ currentRoom.buildingName }}</td></tr>
              <tr><th>{{ 'roomMaster.floor' | t }}</th><td>{{ currentRoom.floorName }}</td></tr>
              <tr><th>{{ 'master.roomType' | t }}</th><td>{{ currentRoom.roomTypeName }}</td></tr>
              <tr><th>{{ 'roomMaster.bedType' | t }}</th><td>{{ currentRoom.bedTypeName || '-' }}</td></tr>
              <tr><th>{{ 'roomMaster.viewType' | t }}</th><td>{{ currentRoom.roomViewTypeName || '-' }}</td></tr>
              <tr><th>{{ 'roomMaster.occupancyStatus' | t }}</th><td>{{ currentRoom.occupancyStatus }}</td></tr>
              <tr><th>{{ 'roomMaster.housekeepingStatus' | t }}</th><td>{{ currentRoom.housekeepingStatus }}</td></tr>
              <tr><th>{{ 'roomMaster.maintenanceStatus' | t }}</th><td>{{ currentRoom.maintenanceStatus }}</td></tr>
              <tr><th>{{ 'roomMaster.operationalStatus' | t }}</th><td>{{ currentRoom.operationalStatus }}</td></tr>
              <tr><th>{{ 'roomMaster.availableForBooking' | t }}</th><td>{{ currentRoom.isAvailableForBooking ? ('common.yes' | t) : ('common.no' | t) }}</td></tr>
              <tr><th>{{ 'roomMaster.featured' | t }}</th><td>{{ currentRoom.isFeatured ? ('common.yes' | t) : ('common.no' | t) }}</td></tr>
              <tr><th>{{ 'roomMaster.phoneExtension' | t }}</th><td>{{ currentRoom.phoneExtension || '-' }}</td></tr>
              <tr><th>{{ 'roomMaster.keyCardNumber' | t }}</th><td>{{ currentRoom.keyCardNumber || '-' }}</td></tr>
              <tr><th>{{ 'roomMaster.areaSqFt' | t }}</th><td>{{ currentRoom.areaSqFt ?? '-' }}</td></tr>
              <tr><th>{{ 'roomMaster.areaSqMtr' | t }}</th><td>{{ currentRoom.areaSqMtr ?? '-' }}</td></tr>
              <tr><th>{{ 'master.remarks' | t }}</th><td>{{ currentRoom.remarks || '-' }}</td></tr>
            </tbody>
          </table>
        </section>
      }
    </section>
  `,
})
export class RoomViewComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly room = signal<RoomMaster | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  constructor() {
    const roomId = this.route.snapshot.paramMap.get('roomId');
    if (!roomId) {
      this.error.set(this.t('roomMaster.unableToLoadRooms', 'Unable to load rooms.'));
      this.loading.set(false);
      return;
    }

    this.roomApi.getRoom(roomId).subscribe({
      next: room => {
        this.room.set(room);
        this.loading.set(false);
      },
      error: () => {
        this.error.set(this.t('roomMaster.unableToLoadRooms', 'Unable to load rooms.'));
        this.loading.set(false);
      },
    });
  }

  back() {
    void this.router.navigate(['../../'], { relativeTo: this.route });
  }

  edit(roomId: string) {
    void this.router.navigate(['../../', roomId, 'edit'], { relativeTo: this.route });
  }

  private t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}
