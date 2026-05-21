import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { permissionGuard } from './core/guards/permission.guard';
import { guestGuard } from './core/guards/guest.guard';
import { ADMIN_FEATURES } from './features/admin/admin-feature.config';

const loadReportsDashboardPage = () =>
  import('./features/reports-dashboard/dashboard-page.component').then(
    m => m.ReportsDashboardPageComponent
  );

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
        path: 'booking-search',
        loadComponent: () =>
          import('./features/booking-search/booking-search-page.component').then(
            m => m.BookingSearchPageComponent
          ),
      },
      {
        path: 'accommodation/:roomId',
        loadComponent: () =>
          import('./features/room-details/room-details.component').then(
            m => m.RoomDetailsComponent
          ),
      },
      {
        path: 'accommodation',
        loadComponent: () =>
          import('./features/accommodation/accommodation-page.component').then(
            m => m.AccommodationPageComponent
          ),
      },
      {
        path: 'gallery',
        loadComponent: () =>
          import('./features/gallery/gallery-page.component').then(
            m => m.GalleryPageComponent
          ),
      },
      {
        path: 'contact',
        loadComponent: () =>
          import('./features/contact/contact-page.component').then(
            m => m.ContactPageComponent
          ),
      },
      {
        path: 'hotels',
        children: [
          {
            path: 'search',
            redirectTo: '/booking-search',
            pathMatch: 'full',
          },
          {
            path: ':id',
            redirectTo: '/accommodation',
            pathMatch: 'full',
          },
        ],
      },
      {
        path: 'bookings',
        children: [
          {
            path: 'new',
            loadComponent: () =>
              import('./features/booking/booking.component').then(
                m => m.BookingComponent
              ),
          },
          {
            path: 'confirmation/:bookingId',
            loadComponent: () =>
              import('./features/booking/booking-confirmation.component').then(
                m => m.BookingConfirmationComponent
              ),
          },
          {
            path: 'my',
            loadComponent: () =>
              import('./features/booking/my-bookings.component').then(
                m => m.MyBookingsComponent
              ),
          },
          {
            path: ':bookingId',
            loadComponent: () =>
              import('./features/booking/booking-detail.component').then(
                m => m.BookingDetailComponent
              ),
          },
        ],
      },
      {
        path: 'account',
        children: [
          {
            path: 'profile',
            loadComponent: () =>
              import('./features/booking/profile.component').then(
                m => m.ProfileComponent
              ),
          },
        ],
      },
    ],
  },
  // Auth pages — wrapped in AuthLayoutComponent (centred card)
  {
    path: 'auth',
    children: [
      {
        path: 'admin-login',
        loadComponent: () =>
          import('./shared/layouts/admin-auth-layout/admin-auth-layout.component').then(
            m => m.AdminAuthLayoutComponent
          ),
        children: [
          {
            path: '',
            canActivate: [guestGuard],
            loadComponent: () =>
              import('./features/auth/admin-login.component').then(
                m => m.AdminLoginComponent
              ),
          },
        ],
      },
      {
        path: '',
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
        path: 'dashboards/management',
        canActivate: [permissionGuard('report.occupancy.view')],
        loadComponent: loadReportsDashboardPage,
      },
      {
        path: 'dashboards/revenue',
        canActivate: [permissionGuard('report.revenue.view')],
        loadComponent: loadReportsDashboardPage,
      },
      {
        path: 'dashboards/:dashboardType',
        loadComponent: loadReportsDashboardPage,
      },
      {
        path: 'reports/:reportCode',
        loadComponent: () =>
          import('./features/reports-dashboard/report-workbench-page.component').then(
            m => m.ReportWorkbenchPageComponent
          ),
      },
      {
        path: 'reports-reservation-report',
        pathMatch: 'full',
        redirectTo: 'reports/booking-report',
      },
      {
        path: 'reports-arrival-report',
        pathMatch: 'full',
        redirectTo: 'reports/arrival-report',
      },
      {
        path: 'reports-departure-report',
        pathMatch: 'full',
        redirectTo: 'reports/departure-report',
      },
      {
        path: 'reports-cancellation-report',
        pathMatch: 'full',
        redirectTo: 'reports/cancellation-report',
      },
      {
        path: 'reports-no-show-report',
        pathMatch: 'full',
        redirectTo: 'reports/no-show-report',
      },
      {
        path: 'reports-occupancy-report',
        pathMatch: 'full',
        redirectTo: 'reports/daily-occupancy-report',
      },
      {
        path: 'reports-revenue-report',
        pathMatch: 'full',
        redirectTo: 'reports/invoice-report',
      },
      {
        path: 'reports-payment-report',
        pathMatch: 'full',
        redirectTo: 'reports/payment-collection-report',
      },
      {
        path: 'reports-tax-report',
        pathMatch: 'full',
        redirectTo: 'reports/tax-report',
      },
      {
        path: 'reporting-audit',
        pathMatch: 'full',
        redirectTo: 'reports/booking-report',
      },
      {
        path: 'overview',
        loadComponent: () =>
          import('./features/admin/platform-overview.component').then(
            m => m.PlatformOverviewComponent
          ),
      },
      {
        path: 'identity-access',
        canActivate: [permissionGuard(['user.view', 'role.manage', 'permission.manage'])],
        loadComponent: () =>
          import('./features/identity-access/identity-access-page.component').then(
            m => m.IdentityAccessPageComponent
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
        path: 'front-office/availability',
        pathMatch: 'full',
        redirectTo: 'availability-search',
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
        path: 'front-office/bookings/new',
        loadComponent: () =>
          import('./features/new-reservation/new-reservation-page.component').then(
            m => m.NewReservationPageComponent
          ),
      },
      {
        path: 'front-office/bookings/planner',
        loadComponent: () =>
          import('./features/booking-planner/booking-planner-page.component').then(
            m => m.BookingPlannerPageComponent
          ),
      },
      {
        path: 'front-office-booking-planner',
        pathMatch: 'full',
        redirectTo: 'front-office/bookings/planner',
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
        path: 'front-office/bookings/:bookingId/payment',
        loadComponent: () =>
          import('./features/billing-payments/payment-collection-page.component').then(
            m => m.PaymentCollectionPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/check-in',
        data: { mode: 'check-in' },
        loadComponent: () =>
          import('./features/check-in/check-in-page.component').then(
            m => m.CheckInPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/checkout',
        data: { mode: 'checkout' },
        loadComponent: () =>
          import('./features/check-in/checkout-page.component').then(
            m => m.CheckoutPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/cancel',
        loadComponent: () =>
          import('./features/booking-operations/booking-detail-page.component').then(
            m => m.BookingDetailPageComponent
          ),
      },
      {
        path: 'front-office/arrivals',
        data: { mode: 'check-in' },
        loadComponent: () =>
          import('./features/check-in/front-office-arrivals-page.component').then(
            m => m.FrontOfficeArrivalsPageComponent
          ),
      },
      {
        path: 'front-office/room-assignment',
        data: { mode: 'assignment' },
        loadComponent: () =>
          import('./features/check-in/room-assignment-page.component').then(
            m => m.RoomAssignmentPageComponent
          ),
      },
      {
        path: 'front-office/room-move',
        loadComponent: () =>
          import('./features/check-in/room-move-page.component').then(
            m => m.RoomMovePageComponent
          ),
      },
      {
        path: 'front-office/departures',
        loadComponent: () =>
          import('./features/check-in/departures-page.component').then(
            m => m.DeparturesPageComponent
          ),
      },
      {
        path: 'front-office/check-in',
        data: { mode: 'check-in' },
        loadComponent: () =>
          import('./features/check-in/check-in-page.component').then(
            m => m.CheckInPageComponent
          ),
      },
      {
        path: 'front-office/in-house-guests',
        loadComponent: () =>
          import('./features/check-in/in-house-guests-page.component').then(
            m => m.InHouseGuestsPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/checkout',
        loadComponent: () =>
          import('./features/check-in/checkout-page.component').then(
            m => m.CheckoutPageComponent
          ),
      },
      {
        path: 'front-office-room-assignment',
        redirectTo: 'front-office/room-assignment',
      },
      {
        path: 'front-office-room-move',
        redirectTo: 'front-office/room-move',
      },
      {
        path: 'front-office-check-in',
        redirectTo: 'front-office/check-in',
      },
      {
        path: 'front-office-checkout',
        redirectTo: 'front-office/departures',
      },
      {
        path: 'housekeeping-maintenance/dashboard',
        loadComponent: () =>
          import('./features/housekeeping-maintenance/housekeeping-dashboard-page.component').then(
            m => m.HousekeepingDashboardPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/tasks',
        loadComponent: () =>
          import('./features/housekeeping-maintenance/room-cleaning-tasks-page.component').then(
            m => m.RoomCleaningTasksPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/room-status-board',
        loadComponent: () =>
          import('./features/housekeeping-maintenance/room-status-board-page.component').then(
            m => m.RoomStatusBoardPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/maintenance-requests',
        loadComponent: () =>
          import('./features/housekeeping-maintenance/maintenance-requests-page.component').then(
            m => m.MaintenanceRequestsPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/out-of-service',
        loadComponent: () =>
          import('./features/housekeeping-maintenance/out-of-service-page.component').then(
            m => m.OutOfServicePageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/status-history',
        loadComponent: () =>
          import('./features/housekeeping-maintenance/room-status-history-page.component').then(
            m => m.RoomStatusHistoryPageComponent
          ),
      },
      {
        path: 'housekeeping-dashboard',
        pathMatch: 'full',
        redirectTo: 'housekeeping-maintenance/dashboard',
      },
      {
        path: 'housekeeping-room-cleaning-status',
        pathMatch: 'full',
        redirectTo: 'housekeeping-maintenance/tasks',
      },
      {
        path: 'housekeeping-maintenance-request',
        pathMatch: 'full',
        redirectTo: 'housekeeping-maintenance/maintenance-requests',
      },
      {
        path: 'housekeeping-out-of-service-room',
        pathMatch: 'full',
        redirectTo: 'housekeeping-maintenance/out-of-service',
      },
      {
        path: 'housekeeping-out-of-order-room',
        pathMatch: 'full',
        redirectTo: 'housekeeping-maintenance/out-of-service',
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
