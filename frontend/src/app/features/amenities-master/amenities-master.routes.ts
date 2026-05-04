import { Routes } from '@angular/router';
import { AmenitiesMasterShellComponent } from './amenities-master-shell.component';

export const AMENITIES_MASTER_ROUTES: Routes = [
  {
    path: '',
    component: AmenitiesMasterShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'categories' },
      {
        path: 'categories',
        loadComponent: () =>
          import('./amenity-categories/amenity-category-list.component').then(
            m => m.AmenityCategoryListComponent
          ),
      },
      {
        path: 'amenities',
        loadComponent: () =>
          import('./amenities/amenity-list.component').then(m => m.AmenityListComponent),
      },
      {
        path: 'hotel-amenities',
        loadComponent: () =>
          import('./hotel-amenities/hotel-amenity-list.component').then(
            m => m.HotelAmenityListComponent
          ),
      },
      {
        path: 'room-type-amenities',
        loadComponent: () =>
          import('./room-type-amenities/room-type-amenity-list.component').then(
            m => m.RoomTypeAmenityListComponent
          ),
      },
      {
        path: 'room-amenities',
        loadComponent: () =>
          import('./room-amenities/room-amenity-list.component').then(
            m => m.RoomAmenityListComponent
          ),
      },
    ],
  },
];
