import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { guestGuard } from './core/guards/guest.guard';
import { ADMIN_FEATURES } from './features/admin/admin-feature.config';

export const routes: Routes = [
  // Public pages — wrapped in PublicLayoutComponent (nav bar + footer)
  {
    path: '',
    loadComponent: () =>
      import('./shared/layouts/public-layout/public-layout.component').then(
        m => m.PublicLayoutComponent
      ),
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./features/home/home.component').then(m => m.HomeComponent),
      },
      {
        path: 'hotels',
        children: [
          {
            path: 'search',
            loadComponent: () =>
              import('./features/hotel-search/hotel-search.component').then(
                m => m.HotelSearchComponent
              ),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/hotel-details/hotel-details.component').then(
                m => m.HotelDetailsComponent
              ),
          },
        ],
      },
      {
        path: 'bookings',
        canActivate: [authGuard],
        children: [
          {
            path: 'new',
            loadComponent: () =>
              import('./features/booking/booking.component').then(
                m => m.BookingComponent
              ),
          },
          {
            path: 'my',
            loadComponent: () =>
              import('./features/booking/my-bookings.component').then(
                m => m.MyBookingsComponent
              ),
          },
        ],
      },
    ],
  },
  // Auth pages — wrapped in AuthLayoutComponent (centred card)
  {
    path: 'auth',
    loadComponent: () =>
      import('./shared/layouts/auth-layout/auth-layout.component').then(
        m => m.AuthLayoutComponent
      ),
    children: [
      {
        path: 'login',
        canActivate: [guestGuard],
        loadComponent: () =>
          import('./features/auth/login.component').then(m => m.LoginComponent),
      },
      {
        path: 'register',
        canActivate: [guestGuard],
        loadComponent: () =>
          import('./features/auth/register.component').then(
            m => m.RegisterComponent
          ),
      },
    ],
  },
  // Owner pages — wrapped in OwnerLayoutComponent (sidebar)
  {
    path: 'owner',
    canActivate: [authGuard, roleGuard('Owner')],
    loadComponent: () =>
      import('./shared/layouts/owner-layout/owner-layout.component').then(
        m => m.OwnerLayoutComponent
    ),
    children: [
      {
        path: 'hotels/hoteldetail',
        pathMatch: 'full',
        redirectTo: 'property/hotels',
      },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/owner/dashboard.component').then(
            m => m.OwnerDashboardComponent
          ),
      },
      {
        path: 'hotel-dashboard',
        loadComponent: () =>
          import('./shared/components/hotel-dashboard/hotel-dashboard.component').then(
            m => m.HotelDashboardComponent
          ),
      },
      {
        path: 'hotels',
        loadComponent: () =>
          import('./features/owner/hotels.component').then(
            m => m.OwnerHotelsComponent
          ),
      },
      {
        path: 'rooms',
        loadComponent: () =>
          import('./features/owner/rooms.component').then(
            m => m.OwnerRoomsComponent
          ),
      },
      {
        path: 'amenities-master',
        loadChildren: () =>
          import('./features/amenities-master/amenities-master.routes').then(
            m => m.AMENITIES_MASTER_ROUTES
          ),
      },
      {
        path: 'property/hotels',
        loadChildren: () =>
          import('./features/property-management/property-management.routes').then(
            m => m.PROPERTY_MANAGEMENT_ROUTES
          ),
      },
      {
        path: 'property/rooms',
        loadChildren: () =>
          import('./features/room-setup/room-setup.routes').then(
            m => m.ROOM_SETUP_ROUTES
          ),
      },
      {
        path: 'property/rate-inventory',
        loadChildren: () =>
          import('./features/rate-inventory/rate-inventory.routes').then(
            m => m.RATE_INVENTORY_ROUTES
          ),
      },
      {
        path: 'property/guest-customer',
        loadChildren: () =>
          import('./features/guest-customer/guest-customer.routes').then(
            m => m.GUEST_CUSTOMER_ROUTES
          ),
      },
      {
        path: 'property/source-channels',
        loadChildren: () =>
          import('./features/source-channels/source-channels.routes').then(
            m => m.SOURCE_CHANNEL_ROUTES
          ),
      },
      {
        path: 'property/billing-promotions',
        loadChildren: () =>
          import('./features/billing-promotions/billing-promotions.routes').then(
            m => m.BILLING_PROMOTIONS_ROUTES
          ),
      },
      {
        path: 'property/communication',
        loadChildren: () =>
          import('./features/communication/communication.routes').then(
            m => m.COMMUNICATION_ROUTES
          ),
      },
      {
        path: 'property/theme-master',
        loadChildren: () =>
          import('./features/theme-master/theme-master.routes').then(
            m => m.THEME_MASTER_ROUTES
          ),
      },
      {
        path: 'bookings',
        loadComponent: () =>
          import('./features/owner/bookings.component').then(
            m => m.OwnerBookingsComponent
          ),
      },
    ],
  },
  // Admin pages — wrapped in AdminLayoutComponent (sidebar)
  {
    path: 'admin',
    canActivate: [authGuard, roleGuard('Admin')],
    loadComponent: () =>
      import('./shared/layouts/admin-layout/admin-layout.component').then(
        m => m.AdminLayoutComponent
    ),
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'overview',
      },
      {
        path: 'hotels/hoteldetail',
        pathMatch: 'full',
        redirectTo: 'property/hotels',
      },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./shared/components/hotel-dashboard/hotel-dashboard.component').then(
            m => m.HotelDashboardComponent
          ),
      },
      {
        path: 'overview',
        loadComponent: () =>
          import('./features/admin/platform-overview.component').then(
            m => m.PlatformOverviewComponent
          ),
      },
      {
        path: 'amenities-master',
        loadChildren: () =>
          import('./features/amenities-master/amenities-master.routes').then(
            m => m.AMENITIES_MASTER_ROUTES
          ),
      },
      {
        path: 'property/hotels',
        loadChildren: () =>
          import('./features/property-management/property-management.routes').then(
            m => m.PROPERTY_MANAGEMENT_ROUTES
          ),
      },
      {
        path: 'property/rooms',
        loadChildren: () =>
          import('./features/room-setup/room-setup.routes').then(
            m => m.ROOM_SETUP_ROUTES
          ),
      },
      {
        path: 'property/rate-inventory',
        loadChildren: () =>
          import('./features/rate-inventory/rate-inventory.routes').then(
            m => m.RATE_INVENTORY_ROUTES
          ),
      },
      {
        path: 'property/guest-customer',
        loadChildren: () =>
          import('./features/guest-customer/guest-customer.routes').then(
            m => m.GUEST_CUSTOMER_ROUTES
          ),
      },
      {
        path: 'property/source-channels',
        loadChildren: () =>
          import('./features/source-channels/source-channels.routes').then(
            m => m.SOURCE_CHANNEL_ROUTES
          ),
      },
      {
        path: 'property/billing-promotions',
        loadChildren: () =>
          import('./features/billing-promotions/billing-promotions.routes').then(
            m => m.BILLING_PROMOTIONS_ROUTES
          ),
      },
      {
        path: 'property/communication',
        loadChildren: () =>
          import('./features/communication/communication.routes').then(
            m => m.COMMUNICATION_ROUTES
          ),
      },
      {
        path: 'property/theme-master',
        loadChildren: () =>
          import('./features/theme-master/theme-master.routes').then(
            m => m.THEME_MASTER_ROUTES
          ),
      },
      {
        path: 'billing',
        loadChildren: () =>
          import('./features/billing-payments/billing-payments.routes').then(
            m => m.BILLING_PAYMENTS_ROUTES
          ),
      },
      {
        path: 'billing-payment-collection',
        pathMatch: 'full',
        redirectTo: 'billing/payments',
      },
      {
        path: 'billing-payment-history',
        pathMatch: 'full',
        redirectTo: 'billing/history',
      },
      {
        path: 'billing-refund-due',
        pathMatch: 'full',
        redirectTo: 'billing/refunds',
      },
      {
        path: 'availability-search',
        loadComponent: () =>
          import('./features/availability-search/availability-search-page.component').then(
            m => m.AvailabilitySearchPageComponent
          ),
      },
      {
        path: 'front-office-booking-quote-price-calculation',
        loadComponent: () =>
          import('./features/booking-quote/booking-quote-page.component').then(
            m => m.BookingQuotePageComponent
          ),
      },
      {
        path: 'front-office-new-reservation',
        loadComponent: () =>
          import('./features/new-reservation/new-reservation-page.component').then(
            m => m.NewReservationPageComponent
          ),
      },
      {
        path: 'front-office/walk-in',
        loadComponent: () =>
          import('./features/walk-in-booking/walk-in-booking-page.component').then(
            m => m.WalkInBookingPageComponent
          ),
      },
      {
        path: 'front-office-walk-in',
        pathMatch: 'full',
        redirectTo: 'front-office/walk-in',
      },
      {
        path: 'front-office/bookings',
        loadComponent: () =>
          import('./features/booking-operations/booking-list-page.component').then(
            m => m.BookingListPageComponent
          ),
      },
      {
        path: 'front-office/cancelled-bookings',
        loadComponent: () =>
          import('./features/booking-operations/booking-list-page.component').then(
            m => m.BookingListPageComponent
          ),
      },
      {
        path: 'front-office/no-show-bookings',
        loadComponent: () =>
          import('./features/booking-operations/booking-list-page.component').then(
            m => m.BookingListPageComponent
          ),
      },
      {
        path: 'front-office/no-show-pending',
        loadComponent: () =>
          import('./features/booking-lifecycle/no-show-pending-page.component').then(
            m => m.NoShowPendingPageComponent
          ),
      },
      {
        path: 'front-office-booking-list',
        pathMatch: 'full',
        redirectTo: 'front-office/bookings',
      },
      {
        path: 'front-office-cancel-booking',
        pathMatch: 'full',
        redirectTo: 'front-office/cancelled-bookings',
      },
      {
        path: 'front-office-no-show',
        pathMatch: 'full',
        redirectTo: 'front-office/no-show-pending',
      },
      {
        path: 'front-office/bookings/:bookingId/view',
        loadComponent: () =>
          import('./features/booking-operations/booking-detail-page.component').then(
            m => m.BookingDetailPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/edit',
        loadComponent: () =>
          import('./features/booking-operations/booking-edit-page.component').then(
            m => m.BookingEditPageComponent
          ),
      },
      {
        path: 'front-office-room-assignment',
        data: { mode: 'assignment' },
        loadComponent: () =>
          import('./features/check-in/front-office-arrivals-page.component').then(
            m => m.FrontOfficeArrivalsPageComponent
          ),
      },
      {
        path: 'front-office-check-in',
        data: { mode: 'check-in' },
        loadComponent: () =>
          import('./features/check-in/front-office-arrivals-page.component').then(
            m => m.FrontOfficeArrivalsPageComponent
          ),
      },
      ...ADMIN_FEATURES.map(feature => ({
        path: feature.path,
        data: { featurePath: feature.path },
        loadComponent: () =>
          import('./features/admin/admin-feature.component').then(
            m => m.AdminFeatureComponent
          ),
      })),
    ],
  },
  {
    path: '**',
    loadComponent: () =>
      import('./shared/components/not-found/not-found.component').then(
        m => m.NotFoundComponent
      ),
  },
];
