import { Routes } from '@angular/router';
import { RoomSetupShellComponent } from './room-setup-shell.component';

export const ROOM_SETUP_ROUTES: Routes = [
  {
    path: '',
    component: RoomSetupShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'bed-types' },
      {
        path: 'bed-types',
        loadComponent: () =>
          import('./bed-types/bed-type-list.component').then(m => m.BedTypeListComponent),
      },
      {
        path: 'room-view-types',
        loadComponent: () =>
          import('./room-view-types/room-view-type-list.component').then(m => m.RoomViewTypeListComponent),
      },
      {
        path: 'floors',
        loadComponent: () => import('./floors/floor-list.component').then(m => m.FloorListComponent),
      },
      {
        path: 'room-types',
        loadComponent: () => import('./room-types/room-type-list.component').then(m => m.RoomTypeListComponent),
      },
      {
        path: 'rooms',
        loadComponent: () => import('./rooms/room-list.component').then(m => m.RoomListComponent),
      },
      {
        path: 'bulk-create',
        loadComponent: () =>
          import('./bulk-room-creation/bulk-room-creation.component').then(m => m.BulkRoomCreationComponent),
      },
      {
        path: 'status-update',
        loadComponent: () =>
          import('./room-status/room-status-update.component').then(m => m.RoomStatusUpdateComponent),
      },
      {
        path: 'photo-upload',
        loadComponent: () =>
          import('./room-photo-upload/room-photo-upload.component').then(m => m.RoomPhotoUploadComponent),
      },
    ],
  },
];
