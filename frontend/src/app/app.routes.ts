import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { permissionGuard } from './core/guards/permission.guard';
import { guestGuard } from './core/guards/guest.guard';
import { ADMIN_FEATURES } from './features/admin/admin-feature.config';
import { HOUSEKEEPING_MAINTENANCE_LINEN_ROUTES } from './features/housekeeping-maintenance/housekeeping-maintenance.routes';

const loadReportsDashboardPage = () =>
  import('./features/reports-dashboard/dashboard-page.component').then(
    m => m.ReportsDashboardPageComponent
  );

const loadHelpCenterPage = () =>
  import('./features/help-center/help-center-page.component').then(
    m => m.HelpCenterPageComponent
  );

const DISTRIBUTION_ROUTE_PERMISSIONS = [
  'ota.connection.view',
  'ota.mapping.view',
  'ota.sync.view',
  'ota.import.view',
  'ota.error.view',
  'ota.ari.settings.manage',
  'ota.ari.monitor.view',
  'ota.ari.matrix.view',
  'ota.ari.full-refresh.manage',
];

const RATE_INVENTORY_ROUTE_PERMISSIONS = ['admin.manage', 'holiday-calendar.view', 'season.view'];

export const FINANCE_ACCOUNTING_ROUTE_PERMISSIONS = [
  'finance.coa.view',
  'finance.ledger-mapping.view',
  'finance.period.view',
  'finance.posting.view',
  'finance.journal.view',
  'finance.receivable.view',
  'finance.bank-recon.view',
  'finance.cashier.open',
  'finance.tax.view',
  'finance.report.trial-balance',
  'finance.report.general-ledger',
  'finance.report.profit-loss',
  'finance.report.balance-sheet',
];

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
        data: {
          seo: {
            title: 'Atithi Suite - Find Your Perfect Stay in India',
            description: 'Book hotels across India with live availability, secure payment, and instant confirmation.',
            url: '/',
            image: '/assets/brand/atithi-logo-hz.png',
          },
        },
        loadComponent: () =>
          import('./features/home/home.component').then(m => m.HomeComponent),
      },
      {
        path: 'booking-search',
        data: {
          seo: {
            title: 'Search Hotel Availability - Atithi Suite',
            description: 'Search hotel rooms by destination, dates, guests, rooms, and promo code.',
            url: '/booking-search',
            robots: 'noindex,follow',
          },
        },
        loadComponent: () =>
          import('./features/booking-search/booking-search-page.component').then(
            m => m.BookingSearchPageComponent
          ),
      },
      {
        path: 'accommodation/:roomId',
        data: {
          seo: {
            title: 'Room Details - Atithi Suite',
            description: 'View room details, amenities, policies, live rates, and guest reviews.',
            type: 'product',
          },
        },
        loadComponent: () =>
          import('./features/room-details/room-details.component').then(
            m => m.RoomDetailsComponent
          ),
      },
      {
        path: 'accommodation',
        data: {
          seo: {
            title: 'Rooms and Suites - Atithi Suite',
            description: 'Explore rooms and suites with live public booking rates, amenities, policies, and guest reviews.',
            url: '/accommodation',
          },
        },
        loadComponent: () =>
          import('./features/accommodation/accommodation-page.component').then(
            m => m.AccommodationPageComponent
          ),
      },
      {
        path: 'gallery',
        data: {
          seo: {
            title: 'Hotel Gallery - Atithi Suite',
            description: 'Browse hotel rooms, dining, wedding, exterior, and guest experience photos.',
            url: '/gallery',
          },
        },
        loadComponent: () =>
          import('./features/gallery/gallery-page.component').then(
            m => m.GalleryPageComponent
          ),
      },
      {
        path: 'contact',
        data: {
          seo: {
            title: 'Contact Reservations - Atithi Suite',
            description: 'Contact Atithi Suite reservations for hotel booking assistance, guest support, and stay enquiries.',
            url: '/contact',
          },
        },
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
            data: {
              seo: {
                title: 'Hotel Details - Atithi Suite',
                description: 'View hotel details, amenities, room availability, policies, location, and guest reviews.',
                type: 'hotel',
              },
            },
            loadComponent: () =>
              import('./features/hotel-details/hotel-details.component').then(
                m => m.HotelDetailsComponent
              ),
          },
        ],
      },
      {
        path: 'bookings',
        children: [
          {
            path: 'new',
            canActivate: [authGuard],
            loadComponent: () =>
              import('./features/booking/booking.component').then(
                m => m.BookingComponent
              ),
          },
          {
            path: 'confirmation/:bookingId',
            canActivate: [authGuard],
            loadComponent: () =>
              import('./features/booking/booking-confirmation.component').then(
                m => m.BookingConfirmationComponent
              ),
          },
          {
            path: 'my',
            canActivate: [authGuard],
            loadComponent: () =>
              import('./features/booking/my-bookings.component').then(
                m => m.MyBookingsComponent
              ),
          },
          {
            path: ':bookingId',
            canActivate: [authGuard],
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
            canActivate: [authGuard],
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
        path: 'admin-forgot-password',
        loadComponent: () =>
          import('./shared/layouts/admin-auth-layout/admin-auth-layout.component').then(
            m => m.AdminAuthLayoutComponent
          ),
        children: [
          {
            path: '',
            canActivate: [guestGuard],
            loadComponent: () =>
              import('./features/auth/admin-forgot-password.component').then(
                m => m.AdminForgotPasswordComponent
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
        pathMatch: 'full',
        redirectTo: 'hotel-dashboard',
      },
      {
        path: 'user-settings',
        loadComponent: () =>
          import('./features/user-settings/user-settings-page.component').then(
            m => m.UserSettingsPageComponent
          ),
      },
      {
        path: 'help',
        loadComponent: loadHelpCenterPage,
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
        canActivate: [permissionGuard(RATE_INVENTORY_ROUTE_PERMISSIONS)],
        loadChildren: () =>
          import('./features/rate-inventory/rate-inventory.routes').then(
            m => m.RATE_INVENTORY_ROUTES
          ),
      },
      {
        path: 'property/guest-customer',
        canActivate: [permissionGuard('admin.manage')],
        loadChildren: () =>
          import('./features/guest-customer/guest-customer.routes').then(
            m => m.GUEST_CUSTOMER_ROUTES
          ),
      },
      {
        path: 'property/source-channels',
        canActivate: [permissionGuard('admin.manage')],
        loadChildren: () =>
          import('./features/source-channels/source-channels.routes').then(
            m => m.SOURCE_CHANNEL_ROUTES
          ),
      },
      {
        path: 'distribution',
        canActivate: [permissionGuard(DISTRIBUTION_ROUTE_PERMISSIONS)],
        loadChildren: () =>
          import('./features/distribution/distribution.routes').then(
            m => m.DISTRIBUTION_ROUTES
          ),
      },
      {
        path: 'finance-accounting',
        canActivate: [permissionGuard(FINANCE_ACCOUNTING_ROUTE_PERMISSIONS)],
        loadChildren: () =>
          import('./features/finance-accounting/finance-accounting.routes').then(
            m => m.FINANCE_ACCOUNTING_ROUTES
          ),
      },
      {
        path: 'property/billing-promotions',
        canActivate: [permissionGuard('admin.manage')],
        loadChildren: () =>
          import('./features/billing-promotions/billing-promotions.routes').then(
            m => m.BILLING_PROMOTIONS_ROUTES
          ),
      },
      {
        path: 'property/communication',
        canActivate: [permissionGuard('notification.manage')],
        loadChildren: () =>
          import('./features/communication/communication.routes').then(
            m => m.COMMUNICATION_ROUTES
          ),
      },
      {
        path: 'property/theme-master',
        canActivate: [permissionGuard('admin.manage')],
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
        redirectTo: 'dashboard',
      },
      {
        path: 'hotels/hoteldetail',
        pathMatch: 'full',
        redirectTo: 'property/hotels',
      },
      {
        path: 'dashboard',
        canActivate: [permissionGuard('report.view')],
        loadComponent: () =>
          import('./shared/components/hotel-dashboard/hotel-dashboard.component').then(
            m => m.HotelDashboardComponent
          ),
      },
      {
        path: 'dashboards/management',
        canActivate: [permissionGuard(['report.view', 'report.occupancy.view'])],
        data: { dashboardType: 'management' },
        loadComponent: loadReportsDashboardPage,
      },
      {
        path: 'dashboards/revenue',
        canActivate: [permissionGuard(['report.view', 'report.revenue.view'])],
        data: { dashboardType: 'revenue' },
        loadComponent: loadReportsDashboardPage,
      },
      {
        path: 'dashboards/:dashboardType',
        canActivate: [permissionGuard(['report.view', 'booking.view', 'housekeeping.task.update', 'maintenance.request.update'])],
        loadComponent: loadReportsDashboardPage,
      },
      {
        path: 'reports/:reportCode',
        canActivate: [permissionGuard([
          'report.view',
          'report.booking.view',
          'report.occupancy.view',
          'report.revenue.view',
          'report.payment.view',
          'report.tax.view',
          'report.housekeeping.view',
        ])],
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
        pathMatch: 'full',
        redirectTo: 'dashboard',
      },
      {
        path: 'user-settings',
        loadComponent: () =>
          import('./features/user-settings/user-settings-page.component').then(
            m => m.UserSettingsPageComponent
          ),
      },
      {
        path: 'help',
        loadComponent: loadHelpCenterPage,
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
        path: 'system-administration',
        canActivate: [permissionGuard('admin.manage')],
        loadChildren: () =>
          import('./features/system-administration/system-administration.routes').then(
            m => m.SYSTEM_ADMINISTRATION_ROUTES
          ),
      },
      {
        path: 'localization/translations',
        canActivate: [permissionGuard('admin.manage')],
        loadComponent: () =>
          import('./features/localization/translation-management-page.component').then(
            m => m.TranslationManagementPageComponent
          ),
      },
      {
        path: 'localization/missing-translations',
        canActivate: [permissionGuard('admin.manage')],
        loadComponent: () =>
          import('./features/localization/missing-translation-dashboard.component').then(
            m => m.MissingTranslationDashboardComponent
          ),
      },
      {
        path: 'amenities-master',
        canActivate: [permissionGuard('admin.manage')],
        loadChildren: () =>
          import('./features/amenities-master/amenities-master.routes').then(
            m => m.AMENITIES_MASTER_ROUTES
          ),
      },
      {
        path: 'property/hotels',
        canActivate: [permissionGuard('admin.manage')],
        loadChildren: () =>
          import('./features/property-management/property-management.routes').then(
            m => m.PROPERTY_MANAGEMENT_ROUTES
          ),
      },
      {
        path: 'property/rooms',
        canActivate: [permissionGuard('admin.manage')],
        loadChildren: () =>
          import('./features/room-setup/room-setup.routes').then(
            m => m.ROOM_SETUP_ROUTES
          ),
      },
      {
        path: 'property/rate-inventory',
        canActivate: [permissionGuard(RATE_INVENTORY_ROUTE_PERMISSIONS)],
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
        path: 'distribution',
        canActivate: [permissionGuard(DISTRIBUTION_ROUTE_PERMISSIONS)],
        loadChildren: () =>
          import('./features/distribution/distribution.routes').then(
            m => m.DISTRIBUTION_ROUTES
          ),
      },
      {
        path: 'finance-accounting',
        canActivate: [permissionGuard(FINANCE_ACCOUNTING_ROUTE_PERMISSIONS)],
        loadChildren: () =>
          import('./features/finance-accounting/finance-accounting.routes').then(
            m => m.FINANCE_ACCOUNTING_ROUTES
          ),
      },
      {
        path: 'billing',
        canActivate: [permissionGuard([
          'payment.collect',
          'payment.refund',
          'booking.view',
          'folio.post-charge',
          'checkout.perform',
          'admin.manage',
          'payment-gateway.session.view',
          'payment-gateway.event.view',
          'payment-gateway.settings.view',
        ])],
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
        canActivate: [permissionGuard('booking.view')],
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
        canActivate: [permissionGuard('booking.create')],
        loadComponent: () =>
          import('./features/booking-quote/booking-quote-page.component').then(
            m => m.BookingQuotePageComponent
          ),
      },
      {
        path: 'front-office-new-reservation',
        canActivate: [permissionGuard('booking.create')],
        loadComponent: () =>
          import('./features/new-reservation/new-reservation-page.component').then(
            m => m.NewReservationPageComponent
          ),
      },
      {
        path: 'front-office/bookings/new',
        canActivate: [permissionGuard('booking.create')],
        loadComponent: () =>
          import('./features/new-reservation/new-reservation-page.component').then(
            m => m.NewReservationPageComponent
          ),
      },
      {
        path: 'front-office/bookings/planner',
        canActivate: [permissionGuard('booking.view')],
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
        canActivate: [permissionGuard('booking.create')],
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
        canActivate: [permissionGuard('booking.view')],
        loadComponent: () =>
          import('./features/booking-operations/booking-list-page.component').then(
            m => m.BookingListPageComponent
          ),
      },
      {
        path: 'front-office/cancelled-bookings',
        canActivate: [permissionGuard('booking.view')],
        loadComponent: () =>
          import('./features/booking-operations/booking-list-page.component').then(
            m => m.BookingListPageComponent
          ),
      },
      {
        path: 'front-office/no-show-bookings',
        canActivate: [permissionGuard('booking.view')],
        loadComponent: () =>
          import('./features/booking-operations/booking-list-page.component').then(
            m => m.BookingListPageComponent
          ),
      },
      {
        path: 'front-office/no-show-pending',
        canActivate: [permissionGuard('booking.no-show')],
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
        canActivate: [permissionGuard('booking.view')],
        loadComponent: () =>
          import('./features/booking-operations/booking-detail-page.component').then(
            m => m.BookingDetailPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/edit',
        canActivate: [permissionGuard('booking.edit')],
        loadComponent: () =>
          import('./features/booking-operations/booking-edit-page.component').then(
            m => m.BookingEditPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/payment',
        canActivate: [permissionGuard('payment.collect')],
        loadComponent: () =>
          import('./features/billing-payments/payment-collection-page.component').then(
            m => m.PaymentCollectionPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/check-in',
        data: { mode: 'check-in' },
        canActivate: [permissionGuard('checkin.perform')],
        loadComponent: () =>
          import('./features/check-in/check-in-page.component').then(
            m => m.CheckInPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/checkout',
        data: { mode: 'checkout' },
        canActivate: [permissionGuard('checkout.perform')],
        loadComponent: () =>
          import('./features/check-in/checkout-page.component').then(
            m => m.CheckoutPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/cancel',
        canActivate: [permissionGuard('booking.cancel')],
        loadComponent: () =>
          import('./features/booking-operations/booking-detail-page.component').then(
            m => m.BookingDetailPageComponent
          ),
      },
      {
        path: 'front-office/arrivals',
        data: { mode: 'check-in' },
        canActivate: [permissionGuard('checkin.perform')],
        loadComponent: () =>
          import('./features/check-in/front-office-arrivals-page.component').then(
            m => m.FrontOfficeArrivalsPageComponent
          ),
      },
      {
        path: 'front-office/room-assignment',
        data: { mode: 'assignment' },
        canActivate: [permissionGuard('checkin.perform')],
        loadComponent: () =>
          import('./features/check-in/room-assignment-page.component').then(
            m => m.RoomAssignmentPageComponent
          ),
      },
      {
        path: 'front-office/room-move',
        canActivate: [permissionGuard('checkin.perform')],
        loadComponent: () =>
          import('./features/check-in/room-move-page.component').then(
            m => m.RoomMovePageComponent
          ),
      },
      {
        path: 'front-office/departures',
        canActivate: [permissionGuard('checkout.perform')],
        loadComponent: () =>
          import('./features/check-in/departures-page.component').then(
            m => m.DeparturesPageComponent
          ),
      },
      {
        path: 'front-office/check-in',
        data: { mode: 'check-in' },
        canActivate: [permissionGuard('checkin.perform')],
        loadComponent: () =>
          import('./features/check-in/check-in-page.component').then(
            m => m.CheckInPageComponent
          ),
      },
      {
        path: 'front-office/in-house-guests',
        canActivate: [permissionGuard('booking.view')],
        loadComponent: () =>
          import('./features/check-in/in-house-guests-page.component').then(
            m => m.InHouseGuestsPageComponent
          ),
      },
      {
        path: 'front-office/bookings/:bookingId/checkout',
        canActivate: [permissionGuard('checkout.perform')],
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
        canActivate: [permissionGuard(['housekeeping.task.assign', 'housekeeping.task.inspect', 'housekeeping.task.fail-inspection'])],
        loadComponent: () =>
          import('./features/housekeeping-maintenance/housekeeping-dashboard-page.component').then(
            m => m.HousekeepingDashboardPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/tasks',
        canActivate: [permissionGuard('housekeeping.task.update')],
        loadComponent: () =>
          import('./features/housekeeping-maintenance/room-cleaning-tasks-page.component').then(
            m => m.RoomCleaningTasksPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/room-status-board',
        canActivate: [permissionGuard(['housekeeping.task.assign', 'housekeeping.task.inspect', 'housekeeping.task.fail-inspection'])],
        loadComponent: () =>
          import('./features/housekeeping-maintenance/room-status-board-page.component').then(
            m => m.RoomStatusBoardPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/maintenance-requests',
        canActivate: [permissionGuard('maintenance.request.update')],
        loadComponent: () =>
          import('./features/housekeeping-maintenance/maintenance-requests-page.component').then(
            m => m.MaintenanceRequestsPageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/out-of-service',
        canActivate: [permissionGuard('maintenance.request.update')],
        loadComponent: () =>
          import('./features/housekeeping-maintenance/out-of-service-page.component').then(
            m => m.OutOfServicePageComponent
          ),
      },
      {
        path: 'housekeeping-maintenance/status-history',
        canActivate: [permissionGuard(['housekeeping.task.assign', 'housekeeping.task.inspect', 'housekeeping.task.fail-inspection'])],
        loadComponent: () =>
          import('./features/housekeeping-maintenance/room-status-history-page.component').then(
            m => m.RoomStatusHistoryPageComponent
          ),
      },
      ...HOUSEKEEPING_MAINTENANCE_LINEN_ROUTES,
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
