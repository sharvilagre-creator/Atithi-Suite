import { Routes } from '@angular/router';
import { RoomSetupShellComponent } from './room-setup-shell.component';

export const ROOM_SETUP_ROUTES: Routes = [
  {
    path: '',
    component: RoomSetupShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'room-types' },
      {
        path: 'room-types',
        loadComponent: () => import('./room-types/room-type-list.component').then(m => m.RoomTypeListComponent),
      },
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
        path: 'rooms',
        children: [
          {
            path: '',
            pathMatch: 'full',
            loadComponent: () => import('./rooms/room-list.component').then(m => m.RoomListComponent),
          },
          {
            path: 'add',
            loadComponent: () => import('./rooms/room-form.component').then(m => m.RoomFormComponent),
          },
          {
            path: ':roomId/edit',
            loadComponent: () => import('./rooms/room-form.component').then(m => m.RoomFormComponent),
          },
          {
            path: ':roomId/view',
            loadComponent: () => import('./rooms/room-view.component').then(m => m.RoomViewComponent),
          },
        ],
      },
      {
        path: 'bulk-create',
        loadComponent: () =>
          import('./bulk-room-creation/bulk-room-creation.component').then(m => m.BulkRoomCreationComponent),
      },
      {
        path: 'import',
        loadComponent: () =>
          import('./bulk-room-creation/room-import.component').then(m => m.RoomImportComponent),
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
      {
        path: 'amenities',
        loadComponent: () =>
          import('./room-amenities/room-amenity-mapping.component').then(m => m.RoomAmenityMappingComponent),
      },
      {
        path: 'reports',
        loadComponent: () =>
          import('./reports/room-reports.component').then(m => m.RoomReportsComponent),
      },
      {
        path: 'status-history',
        loadComponent: () =>
          import('./room-status/room-status-history.component').then(m => m.RoomStatusHistoryComponent),
      },
    ],
  },
];
