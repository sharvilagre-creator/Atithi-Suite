export type MenuAvailability = 'available' | 'future';
export type MenuLevel = 'menu' | 'group' | 'item';
export type MenuPermissionMode = 'any' | 'all';
export type MenuRoutePrefix = 'admin' | 'owner';

export interface MenuNode {
  readonly id: string;
  readonly label: string;
  readonly translationKey?: string;
  readonly sequence: number;
  readonly level: MenuLevel;
  readonly purpose?: string;
  readonly purposeTranslationKey?: string;
  readonly iconClass?: string;
  readonly route?: string;
  readonly activeMatchRoutes?: readonly string[];
  readonly permissions?: readonly string[];
  readonly permissionMode?: MenuPermissionMode;
  readonly availability: MenuAvailability;
  readonly accessScope: string;
  readonly children?: readonly MenuNode[];
}

export interface MenuAccessRule {
  readonly targetId: string;
  readonly allowed: boolean;
}

interface MasterItemDefinition {
  readonly id: string;
  readonly label: string;
  readonly sequence: number;
  readonly purpose: string;
  readonly iconClass?: string;
  readonly routePath?: string;
  readonly activeMatchPaths?: readonly string[];
  readonly permissions?: readonly string[];
  readonly permissionMode?: MenuPermissionMode;
  readonly availability: MenuAvailability;
}

interface MenuGroupDefinition {
  readonly id: string;
  readonly label: string;
  readonly sequence: number;
  readonly iconClass: string;
  readonly items: readonly MasterItemDefinition[];
}

interface AdminMenuDefinition {
  readonly id: string;
  readonly label: string;
  readonly sequence: number;
  readonly iconClass: string;
  readonly items: readonly MasterItemDefinition[];
}

const MASTER_SETUP_GROUPS: readonly MenuGroupDefinition[] = [
  {
    id: 'property-setup',
    label: 'Property Setup',
    sequence: 1,
    iconClass: 'master-property',
    items: [
      {
        id: 'hotels-properties',
        label: 'Hotels / Properties',
        sequence: 1,
        purpose: 'Main hotel/property setup',
        routePath: 'property/hotels',
        availability: 'available',
      },
      {
        id: 'hotel-settings',
        label: 'Hotel Settings',
        sequence: 2,
        purpose: 'Operational, billing, and numbering settings',
        routePath: 'property/hotels/operational-settings',
        availability: 'available',
      },
      {
        id: 'booking-policy-settings',
        label: 'Booking Policy Settings',
        sequence: 3,
        purpose: 'Hotel policy, terms and conditions, ID proof, age, smoking, pets, and guest rules',
        routePath: 'property/hotels/booking-policy-settings',
        availability: 'available',
      },
      {
        id: 'buildings-wings',
        label: 'Buildings / Wings',
        sequence: 4,
        purpose: 'Main building, tower, wing, block',
        routePath: 'property/hotels/view-buildings',
        availability: 'available',
      },
      {
        id: 'floors',
        label: 'Floors',
        sequence: 5,
        purpose: 'Ground floor, first floor, second floor',
        routePath: 'property/hotels/floors',
        availability: 'available',
      },
    ],
  },
  {
    id: 'room-setup',
    label: 'Room Setup',
    sequence: 2,
    iconClass: 'master-room',
    items: [
      {
        id: 'room-types',
        label: 'Room Types',
        sequence: 6,
        purpose: 'Standard, Deluxe, Suite, Family Room',
        routePath: 'property/rooms/room-types',
        availability: 'available',
      },
      {
        id: 'bed-types',
        label: 'Bed Types',
        sequence: 7,
        purpose: 'Single, Double, Queen, King, Twin',
        routePath: 'property/rooms/bed-types',
        availability: 'available',
      },
      {
        id: 'room-view-types',
        label: 'Room View Types',
        sequence: 8,
        purpose: 'City View, Sea View, Garden View',
        routePath: 'property/rooms/room-view-types',
        availability: 'available',
      },
      {
        id: 'rooms',
        label: 'Rooms',
        sequence: 9,
        purpose: 'Actual rooms: 101, 102, 201',
        routePath: 'property/rooms/rooms',
        availability: 'available',
      },
    ],
  },
  {
    id: 'amenities-master',
    label: 'Amenities Master',
    sequence: 3,
    iconClass: 'master-amenity',
    items: [
      {
        id: 'amenity-categories',
        label: 'Amenity Categories',
        sequence: 10,
        purpose: 'Amenity categories such as Room Facility, Hotel Facility, Food, and Services',
        routePath: 'amenities-master/categories',
        availability: 'available',
      },
      {
        id: 'amenities',
        label: 'Amenities',
        sequence: 11,
        purpose: 'Amenities available for hotels, room types, and rooms',
        routePath: 'amenities-master/amenities',
        availability: 'available',
      },
      {
        id: 'hotel-amenities',
        label: 'Hotel Amenities',
        sequence: 12,
        purpose: 'Assign amenities available at the hotel/property level',
        routePath: 'amenities-master/hotel-amenities',
        availability: 'available',
      },
      {
        id: 'room-type-amenities',
        label: 'Room Type Amenities',
        sequence: 13,
        purpose: 'Assign default amenities by room type',
        routePath: 'amenities-master/room-type-amenities',
        availability: 'available',
      },
      {
        id: 'room-amenities',
        label: 'Room Amenities',
        sequence: 14,
        purpose: 'Assign amenities to individual rooms',
        routePath: 'amenities-master/room-amenities',
        availability: 'available',
      },
    ],
  },
  {
    id: 'rate-inventory',
    label: 'Rate & Inventory',
    sequence: 4,
    iconClass: 'master-rate',
    items: [
      {
        id: 'meal-plans',
        label: 'Meal Plans',
        sequence: 15,
        purpose: 'Room Only, Breakfast, Half Board, Full Board',
        routePath: 'property/rate-inventory/meal-plans',
        availability: 'available',
      },
      {
        id: 'cancellation-no-show-policies',
        label: 'Cancellation / No-show Policies',
        sequence: 16,
        purpose: 'Cancellation and no-show rules',
        routePath: 'property/rate-inventory/cancellation-policies',
        availability: 'available',
      },
      {
        id: 'rate-plans',
        label: 'Rate Plans',
        sequence: 17,
        purpose: 'Room Only, Breakfast Rate, Non-refundable',
        routePath: 'property/rate-inventory/rate-plans',
        availability: 'available',
      },
      {
        id: 'tax-profiles',
        label: 'Tax Profiles',
        sequence: 18,
        purpose: 'GST, VAT, city tax, tourism tax',
        routePath: 'property/rate-inventory/tax-profiles',
        availability: 'available',
      },
      {
        id: 'room-rate-calendar',
        label: 'Room Rate Calendar',
        sequence: 19,
        purpose: 'Date-wise room price',
        routePath: 'property/rate-inventory/room-rate-calendar',
        availability: 'available',
      },
      {
        id: 'room-inventory-calendar',
        label: 'Room Inventory Calendar',
        sequence: 20,
        purpose: 'Date-wise room availability',
        routePath: 'property/rate-inventory/room-inventory-calendar',
        availability: 'available',
      },
      {
        id: 'holiday-season-calendar',
        label: 'Holiday / Season Calendar',
        sequence: 21,
        purpose: 'Holiday, event, and hotel demand calendars',
        routePath: 'property/rate-inventory/holiday-season-calendar',
        permissions: ['holiday-calendar.view', 'season.view'] as const,
        availability: 'available',
      },
    ],
  },
  {
    id: 'guest-customer',
    label: 'Guest & Customer',
    sequence: 5,
    iconClass: 'master-guest',
    items: [
      {
        id: 'customer-types',
        label: 'Customer Types',
        sequence: 22,
        purpose: 'Individual, Corporate, OTA, Walk-in',
        routePath: 'property/guest-customer/customer-types',
        availability: 'available',
      },
      {
        id: 'guest-types',
        label: 'Guest Types',
        sequence: 23,
        purpose: 'Primary Adult, Adult, Child, Infant',
        routePath: 'property/guest-customer/guest-types',
        availability: 'available',
      },
      {
        id: 'guest-categories',
        label: 'Guest Categories',
        sequence: 24,
        purpose: 'Regular, VIP, Corporate, Repeat Guest',
        routePath: 'property/guest-customer/guest-categories',
        availability: 'available',
      },
      {
        id: 'document-types',
        label: 'Document Types',
        sequence: 25,
        purpose: 'Aadhaar, Passport, Driving License',
        routePath: 'property/guest-customer/document-types',
        availability: 'available',
      },
      {
        id: 'corporate-customers',
        label: 'Corporate Customers',
        sequence: 26,
        purpose: 'Company customers and credit billing',
        routePath: 'property/guest-customer/corporate-customers',
        availability: 'available',
      },
    ],
  },
  {
    id: 'source-channels',
    label: 'Source & Channels',
    sequence: 6,
    iconClass: 'master-channel',
    items: [
      {
        id: 'booking-sources',
        label: 'Booking Sources',
        sequence: 27,
        purpose: 'Website, Front Desk, OTA, Phone, Agent',
        routePath: 'property/source-channels/booking-sources',
        availability: 'available',
      },
      {
        id: 'travel-agents-ota',
        label: 'Travel Agents / OTA',
        sequence: 28,
        purpose: 'Booking.com, Agoda, local agents',
        routePath: 'property/source-channels/travel-agents-ota',
        availability: 'available',
      },
    ],
  },
  {
    id: 'billing-promotions',
    label: 'Billing & Promotions',
    sequence: 7,
    iconClass: 'master-promotion',
    items: [
      {
        id: 'payment-methods',
        label: 'Payment Methods',
        sequence: 29,
        purpose: 'Cash, Card, UPI, Bank Transfer',
        routePath: 'property/billing-promotions/payment-methods',
        availability: 'available',
      },
      {
        id: 'promo-codes-discounts',
        label: 'Promo Codes / Discounts',
        sequence: 30,
        purpose: 'Offers, coupon codes, discounts',
        routePath: 'property/billing-promotions/promo-codes-discounts',
        availability: 'available',
      },
    ],
  },
];

const SETTINGS_ITEMS: readonly MasterItemDefinition[] = [
  {
    id: 'theme-master',
    label: 'Theme Master',
    sequence: 1,
    purpose: 'Theme colors, fonts, assets, and current application theme',
    routePath: 'property/theme-master/themes',
    availability: 'available',
  },
  {
    id: 'system-administration',
    label: 'System Administration',
    sequence: 2,
    purpose: 'Production health, background jobs, audit logs, and support operations',
    routePath: 'system-administration',
    permissions: ['admin.manage'] as const,
    availability: 'available',
  },
  {
    id: 'missing-translations',
    label: 'Missing Translations',
    sequence: 3,
    purpose: 'Missing localization keys and cache invalidation',
    routePath: 'localization/missing-translations',
    permissions: ['admin.manage'] as const,
    availability: 'available',
  },
];

const prefixedRoute = (prefix: MenuRoutePrefix, path: string) => `/${prefix}/${path}`;
const menuTranslationKey = (id: string) => `nav.${id}`;
const menuPurposeTranslationKey = (id: string) => `nav.${id}.purpose`;
const submenuIconClass = (id: string) => `submenu-${id}`;

const P = {
  adminManage: ['admin.manage'] as const,
  bookingView: ['booking.view'] as const,
  bookingCreate: ['booking.create'] as const,
  bookingCancel: ['booking.cancel'] as const,
  bookingNoShow: ['booking.no-show'] as const,
  paymentCollect: ['payment.collect'] as const,
  paymentRefund: ['payment.refund'] as const,
  paymentGatewaySettingsView: ['payment-gateway.settings.view'] as const,
  paymentGatewaySessionView: ['payment-gateway.session.view'] as const,
  paymentGatewayEventView: ['payment-gateway.event.view'] as const,
  checkInPerform: ['checkin.perform'] as const,
  checkoutPerform: ['checkout.perform'] as const,
  folioPostCharge: ['folio.post-charge'] as const,
  housekeepingTaskUpdate: ['housekeeping.task.update'] as const,
  housekeepingSupervisor: ['housekeeping.task.assign', 'housekeeping.task.inspect', 'housekeeping.task.fail-inspection'] as const,
  maintenanceRequestUpdate: ['maintenance.request.update'] as const,
  linenDashboardView: ['linen.dashboard.view'] as const,
  linenItemView: ['linen.item.view', 'linen.item.manage'] as const,
  linenLocationView: ['linen.location.view', 'linen.location.manage'] as const,
  linenStockView: ['linen.stock.view', 'linen.stock.adjust'] as const,
  linenDirtyCollectionView: ['linen.dirty-collection.view', 'linen.dirty-collection.create'] as const,
  linenLaundryOutwardView: ['linen.laundry-outward.view', 'linen.laundry-outward.create'] as const,
  linenLaundryInwardView: ['linen.laundry-inward.view', 'linen.laundry-inward.create'] as const,
  linenIssueView: ['linen.issue.view', 'linen.issue.create'] as const,
  linenDamageLossView: ['linen.damage-loss.view', 'linen.damage-loss.create', 'linen.damage-loss.approve'] as const,
  linenReportView: ['linen.report.view'] as const,
  notificationManage: ['notification.manage'] as const,
  reportBooking: ['report.view', 'report.booking.view'] as const,
  reportOccupancy: ['report.view', 'report.occupancy.view'] as const,
  reportRevenue: ['report.view', 'report.revenue.view'] as const,
  reportPayment: ['report.view', 'report.payment.view'] as const,
  reportTax: ['report.view', 'report.tax.view'] as const,
  reportHousekeeping: ['report.view', 'report.housekeeping.view'] as const,
  financeCoaView: ['finance.coa.view'] as const,
  financeLedgerMappingView: ['finance.ledger-mapping.view'] as const,
  financePeriodView: ['finance.period.view'] as const,
  financePostingView: ['finance.posting.view'] as const,
  financeJournalView: ['finance.journal.view'] as const,
  financeReceivableView: ['finance.receivable.view'] as const,
  financeCashierOpen: ['finance.cashier.open'] as const,
  financeBankReconView: ['finance.bank-recon.view'] as const,
  financeTaxView: ['finance.tax.view'] as const,
  financeReportTrialBalance: ['finance.report.trial-balance'] as const,
  financeReportGeneralLedger: ['finance.report.general-ledger'] as const,
  financeReportProfitLoss: ['finance.report.profit-loss'] as const,
  financeReportBalanceSheet: ['finance.report.balance-sheet'] as const,
  otaConnectionView: ['ota.connection.view'] as const,
  otaMappingView: ['ota.mapping.view'] as const,
  otaSyncView: ['ota.sync.view'] as const,
  otaAriMonitorView: ['ota.ari.monitor.view'] as const,
  otaAriMatrixView: ['ota.ari.matrix.view'] as const,
  otaImportView: ['ota.import.view'] as const,
  otaModificationView: ['ota.modification.view'] as const,
  otaErrorView: ['ota.error.view'] as const,
  expediaHealthView: ['ota.expedia.health.view'] as const,
  goMmtHealthView: ['ota.go-mmt.health.view'] as const,
  goMmtSettlementManage: ['ota.go-mmt.settlement.manage'] as const,
  goMmtInvoiceManage: ['ota.go-mmt.invoice.manage'] as const,
};

const COMMUNICATION_MENU_ITEMS: readonly MasterItemDefinition[] = [
  {
    id: 'communication-dashboard',
    label: 'Dashboard',
    sequence: 1,
    purpose: 'Summary of sent, failed, pending, unread, and configured notifications',
    routePath: 'property/communication/dashboard',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'notification-templates',
    label: 'Templates',
    sequence: 2,
    purpose: 'Email, SMS, WhatsApp, and in-app message templates',
    routePath: 'property/communication/templates',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'notification-reminders',
    label: 'Reminders',
    sequence: 3,
    purpose: 'Check-in, checkout, payment, housekeeping, maintenance, and manager reminder schedules',
    routePath: 'property/communication/reminders',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'in-app-notifications',
    label: 'In-app Notifications',
    sequence: 4,
    purpose: 'Inbox, staff alerts, and broadcast messages',
    routePath: 'property/communication/in-app-notifications',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'notification-queue',
    label: 'Queue',
    sequence: 5,
    purpose: 'Queued guest and staff notifications awaiting dispatch',
    routePath: 'property/communication/queue',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'notification-logs',
    label: 'Logs',
    sequence: 6,
    purpose: 'Notification delivery history, failures, and resend actions',
    routePath: 'property/communication/logs',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'manual-send',
    label: 'Manual Send',
    sequence: 7,
    purpose: 'Send custom Email, SMS, WhatsApp, or in-app notifications',
    routePath: 'property/communication/manual-send',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'provider-settings',
    label: 'Provider Settings',
    sequence: 8,
    purpose: 'Configure Email, SMS, WhatsApp, and push provider metadata',
    routePath: 'property/communication/provider-settings',
    permissions: P.notificationManage,
    availability: 'available',
  },
  {
    id: 'notification-rules',
    label: 'Rules',
    sequence: 9,
    purpose: 'Control event, channel, recipient, housekeeping, and maintenance alert rules',
    routePath: 'property/communication/rules',
    permissions: P.notificationManage,
    availability: 'available',
  },
];

const ADMIN_OPERATION_MENUS: readonly AdminMenuDefinition[] = [
  {
    id: 'dashboards',
    label: 'Dashboard',
    sequence: 2,
    iconClass: 'dashboard',
    items: [
      {
        id: 'dashboard-analytical',
        label: 'Analytical Dashboard',
        sequence: 1,
        purpose: 'Legacy analytical dashboard with charts and operational summaries',
        routePath: 'dashboard',
        availability: 'available',
      },
      {
        id: 'dashboard-management',
        label: 'Management',
        sequence: 2,
        purpose: 'Management KPIs for bookings, occupancy, revenue, payments, cancellations, and no-shows',
        routePath: 'dashboards/management',
        permissions: P.reportOccupancy,
        availability: 'available',
      },
      {
        id: 'dashboard-front-desk',
        label: 'Front Desk',
        sequence: 3,
        purpose: 'Daily arrivals, departures, in-house guests, pending balances, and room availability',
        routePath: 'dashboards/front-desk',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'dashboard-revenue',
        label: 'Revenue',
        sequence: 4,
        purpose: 'Invoice revenue, tax, collections, refunds, outstanding balance, and payment split',
        routePath: 'dashboards/revenue',
        permissions: P.reportRevenue,
        availability: 'available',
      },
      {
        id: 'dashboard-housekeeping',
        label: 'Housekeeping',
        sequence: 5,
        purpose: 'Dirty rooms, cleaning tasks, inspections, and housekeeping workload',
        routePath: 'dashboards/housekeeping',
        permissions: P.housekeepingTaskUpdate,
        availability: 'available',
      },
      {
        id: 'dashboard-maintenance',
        label: 'Maintenance',
        sequence: 6,
        purpose: 'Maintenance requests, urgent issues, room blocks, and resolution timing',
        routePath: 'dashboards/maintenance',
        permissions: P.maintenanceRequestUpdate,
        availability: 'available',
      },
    ],
  },
  {
    id: 'front-office',
    label: 'Front Office',
    sequence: 3,
    iconClass: 'accounts',
    items: [
      {
        id: 'front-office-availability-search',
        label: 'Availability Search',
        sequence: 1,
        purpose: 'Search room availability by stay dates, guests, and room needs',
        routePath: 'availability-search',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'front-office-booking-quote-price-calculation',
        label: 'Booking Quote / Price Calculation',
        sequence: 2,
        purpose: 'Calculate booking quote and price before creating a reservation',
        routePath: 'front-office-booking-quote-price-calculation',
        permissions: P.bookingCreate,
        availability: 'available',
      },
      {
        id: 'front-office-new-reservation',
        label: 'New Reservation',
        sequence: 3,
        purpose: 'Create a new guest reservation',
        routePath: 'front-office-new-reservation',
        permissions: P.bookingCreate,
        availability: 'available',
      },
      {
        id: 'front-office-walk-in',
        label: 'Walk-in Booking',
        sequence: 4,
        purpose: 'Create and check in walk-in guests quickly at the front desk',
        routePath: 'front-office/walk-in',
        permissions: P.bookingCreate,
        availability: 'available',
      },
      {
        id: 'front-office-booking-planner',
        label: 'Booking Planner',
        sequence: 5,
        purpose: 'Calendar, room rack, and list planner for reservations',
        routePath: 'front-office/bookings/planner',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'front-office-booking-list',
        label: 'Booking List',
        sequence: 6,
        purpose: 'View and manage existing bookings',
        routePath: 'front-office/bookings',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'front-office-cancelled-bookings',
        label: 'Cancelled Bookings',
        sequence: 7,
        purpose: 'Review cancelled reservations and refund-due balances',
        routePath: 'front-office/cancelled-bookings',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'front-office-no-show-bookings',
        label: 'No-show Bookings',
        sequence: 8,
        purpose: 'Review reservations marked as no-show',
        routePath: 'front-office/no-show-bookings',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'front-office-no-show-pending',
        label: 'No-show Pending',
        sequence: 9,
        purpose: 'Mark confirmed missed arrivals as no-show',
        routePath: 'front-office/no-show-pending',
        permissions: P.bookingNoShow,
        availability: 'available',
      },
      {
        id: 'front-office-check-in',
        label: 'Check-in',
        sequence: 10,
        purpose: 'Check arriving guests into the property',
        routePath: 'front-office-check-in',
        permissions: P.checkInPerform,
        availability: 'available',
      },
      {
        id: 'front-office-room-assignment',
        label: 'Room Assignment',
        sequence: 11,
        purpose: 'Assign rooms to reservations and arrivals',
        routePath: 'front-office-room-assignment',
        permissions: P.checkInPerform,
        availability: 'available',
      },
      {
        id: 'front-office-room-move',
        label: 'Room Move',
        sequence: 12,
        purpose: 'Move checked-in guests from one room to another',
        routePath: 'front-office/room-move',
        permissions: P.checkInPerform,
        availability: 'available',
      },
      {
        id: 'front-office-in-house-guests',
        label: 'In-house Guests',
        sequence: 13,
        purpose: 'Review checked-in guests and occupied room stays',
        routePath: 'front-office/in-house-guests',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'front-office-departures',
        label: 'Departures & Checkout',
        sequence: 14,
        purpose: 'Review expected checkouts, collect balances, and open checkout',
        routePath: 'front-office/departures',
        permissions: P.checkoutPerform,
        availability: 'available',
      },
    ],
  },
  {
    id: 'billing-payments',
    label: 'Billing & Payments',
    sequence: 4,
    iconClass: 'billing',
    items: [
      {
        id: 'billing-payment-collection',
        label: 'Payment Collection',
        sequence: 1,
        purpose: 'Collect and review guest payments',
        routePath: 'billing/payments',
        permissions: P.paymentCollect,
        availability: 'available',
      },
      {
        id: 'billing-guest-folio',
        label: 'Guest Folio',
        sequence: 2,
        purpose: 'View running guest bills and balances',
        routePath: 'billing/folios',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'billing-post-extra-charges',
        label: 'Post Extra Charges',
        sequence: 3,
        purpose: 'Post laundry, restaurant, service, and adjustment charges',
        routePath: 'billing/post-charges',
        permissions: P.folioPostCharge,
        availability: 'available',
      },
      {
        id: 'billing-charge-type-master',
        label: 'Charge Type Master',
        sequence: 4,
        purpose: 'Manage extra charge definitions and defaults',
        routePath: 'billing/charge-types',
        permissions: P.adminManage,
        availability: 'available',
      },
      {
        id: 'billing-folio-statement',
        label: 'Folio Statement',
        sequence: 5,
        purpose: 'Print provisional folio statements before checkout',
        routePath: 'billing/folios',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'billing-invoices',
        label: 'Invoices',
        sequence: 6,
        purpose: 'View, print, and download final checkout invoices',
        routePath: 'billing/invoices',
        permissions: P.checkoutPerform,
        availability: 'available',
      },
      {
        id: 'billing-folio-adjustments',
        label: 'Folio Adjustments',
        sequence: 7,
        purpose: 'Review folio voids and adjustments',
        routePath: 'billing/folios',
        permissions: P.bookingView,
        availability: 'available',
      },
      {
        id: 'billing-payment-history',
        label: 'Payment History',
        sequence: 8,
        purpose: 'Review payment receipts, methods, references, and statuses',
        routePath: 'billing/history',
        permissions: P.paymentCollect,
        availability: 'available',
      },
      {
        id: 'billing-refund-due',
        label: 'Refund Due',
        sequence: 9,
        purpose: 'Review and process refund due bookings',
        routePath: 'billing/refunds',
        permissions: P.paymentRefund,
        availability: 'available',
      },
      {
        id: 'billing-online-payment-sessions',
        label: 'Online Payment Sessions',
        sequence: 10,
        purpose: 'Review gateway orders, payment attempts, retries, and reconciliation status',
        routePath: 'billing/online-payment-sessions',
        permissions: P.paymentGatewaySessionView,
        availability: 'available',
      },
      {
        id: 'billing-payment-gateway-events',
        label: 'Payment Gateway Events',
        sequence: 11,
        purpose: 'Audit received gateway webhook events, signatures, processing state, and payloads',
        routePath: 'billing/gateway-events',
        permissions: P.paymentGatewayEventView,
        availability: 'available',
      },
      {
        id: 'billing-payment-gateway-settings',
        label: 'Payment Gateway Settings',
        sequence: 12,
        purpose: 'Configure hotel provider settings and secret references',
        routePath: 'billing/gateway-settings',
        permissions: P.paymentGatewaySettingsView,
        availability: 'available',
      },
    ],
  },
  {
    id: 'housekeeping',
    label: 'Housekeeping & Maintenance',
    sequence: 5,
    iconClass: 'housekeeping',
    items: [
      {
        id: 'housekeeping-dashboard',
        label: 'Housekeeping Dashboard',
        sequence: 1,
        purpose: 'Monitor housekeeping workload, room readiness, and maintenance impact',
        routePath: 'housekeeping-maintenance/dashboard',
        permissions: P.housekeepingSupervisor,
        availability: 'available',
      },
      {
        id: 'housekeeping-room-cleaning-tasks',
        label: 'Room Cleaning Tasks',
        sequence: 2,
        purpose: 'Assign, start, complete, inspect, and fail room cleaning tasks',
        routePath: 'housekeeping-maintenance/tasks',
        permissions: P.housekeepingTaskUpdate,
        availability: 'available',
      },
      {
        id: 'housekeeping-room-status-board',
        label: 'Room Status Board',
        sequence: 3,
        purpose: 'Review room-wise occupancy, housekeeping, maintenance, and operational statuses',
        routePath: 'housekeeping-maintenance/room-status-board',
        permissions: P.housekeepingSupervisor,
        availability: 'available',
      },
      {
        id: 'housekeeping-maintenance-requests',
        label: 'Maintenance Requests',
        sequence: 4,
        purpose: 'Create and track room maintenance requests',
        routePath: 'housekeeping-maintenance/maintenance-requests',
        permissions: P.maintenanceRequestUpdate,
        availability: 'available',
      },
      {
        id: 'housekeeping-out-of-service',
        label: 'Out of Service',
        sequence: 5,
        purpose: 'Block and release rooms from sale or assignment',
        routePath: 'housekeeping-maintenance/out-of-service',
        permissions: P.maintenanceRequestUpdate,
        availability: 'available',
      },
      {
        id: 'housekeeping-room-status-history',
        label: 'Room Status History',
        sequence: 6,
        purpose: 'Review room status changes across operations',
        routePath: 'housekeeping-maintenance/status-history',
        permissions: P.housekeepingSupervisor,
        availability: 'available',
      },
      {
        id: 'linen-dashboard',
        label: 'Linen Dashboard',
        sequence: 7,
        purpose: 'Monitor linen stock posture, low stock, pending laundry, and replacement value',
        routePath: 'housekeeping-maintenance/linen-dashboard',
        permissions: P.linenDashboardView,
        availability: 'available',
      },
      {
        id: 'linen-items',
        label: 'Linen Items',
        sequence: 8,
        purpose: 'Maintain linen categories, item masters, replacement costs, and lifecycle flags',
        routePath: 'housekeeping-maintenance/linen-items',
        permissions: P.linenItemView,
        availability: 'available',
      },
      {
        id: 'linen-locations',
        label: 'Linen Locations',
        sequence: 9,
        purpose: 'Maintain linen stores, pantries, carts, rooms, vendors, and par levels',
        routePath: 'housekeeping-maintenance/linen-locations',
        permissions: P.linenLocationView,
        availability: 'available',
      },
      {
        id: 'linen-stock-balances',
        label: 'Linen Stock',
        sequence: 10,
        purpose: 'Review stock balances, ledger movement, and stock adjustments',
        routePath: 'housekeeping-maintenance/linen-stock-balances',
        permissions: P.linenStockView,
        availability: 'available',
      },
      {
        id: 'dirty-linen-collections',
        label: 'Dirty Collections',
        sequence: 11,
        purpose: 'Collect, post, and cancel dirty linen from rooms and stock locations',
        routePath: 'housekeeping-maintenance/dirty-linen-collections',
        permissions: P.linenDirtyCollectionView,
        availability: 'available',
      },
      {
        id: 'laundry-outwards',
        label: 'Laundry Outwards',
        sequence: 12,
        purpose: 'Send dirty linen to laundry and track pending returns',
        routePath: 'housekeeping-maintenance/laundry-outwards',
        permissions: P.linenLaundryOutwardView,
        availability: 'available',
      },
      {
        id: 'laundry-inwards',
        label: 'Laundry Inwards',
        sequence: 13,
        purpose: 'Receive clean, damaged, lost, and rejected quantities from laundry',
        routePath: 'housekeeping-maintenance/laundry-inwards',
        permissions: P.linenLaundryInwardView,
        availability: 'available',
      },
      {
        id: 'linen-issues',
        label: 'Linen Issues',
        sequence: 14,
        purpose: 'Issue clean stock to rooms, floors, carts, and departments',
        routePath: 'housekeeping-maintenance/linen-issues',
        permissions: P.linenIssueView,
        availability: 'available',
      },
      {
        id: 'linen-damage-loss',
        label: 'Damage & Loss',
        sequence: 15,
        purpose: 'Record damage, loss, approvals, recovery, write-off, and guest charge handoff',
        routePath: 'housekeeping-maintenance/linen-damage-loss',
        permissions: P.linenDamageLossView,
        availability: 'available',
      },
      {
        id: 'linen-reports',
        label: 'Linen Reports',
        sequence: 16,
        purpose: 'Review linen stock, pending laundry, damage/loss, and laundry cost reports',
        routePath: 'housekeeping-maintenance/linen-reports',
        permissions: P.linenReportView,
        availability: 'available',
      },
    ],
  },
  {
    id: 'distribution',
    label: 'Distribution',
    sequence: 6,
    iconClass: 'master-channel',
    items: [
      {
        id: 'ota-dashboard',
        label: 'OTA Dashboard',
        sequence: 1,
        purpose: 'Monitor OTA connection, sync, import, duplicate, and error health',
        routePath: 'distribution/ota-dashboard',
        permissions: P.otaErrorView,
        availability: 'available',
      },
      {
        id: 'ota-connections',
        label: 'OTA Connections',
        sequence: 2,
        purpose: 'Configure OTA hotel connections and credential references',
        routePath: 'distribution/ota-connections',
        permissions: P.otaConnectionView,
        availability: 'available',
      },
      {
        id: 'ota-mappings',
        label: 'OTA Mappings',
        sequence: 3,
        purpose: 'Map OTA room and rate plan codes to PMS records',
        routePath: 'distribution/ota-mappings',
        permissions: P.otaMappingView,
        availability: 'available',
      },
      {
        id: 'ota-sync',
        label: 'ARI Sync',
        sequence: 4,
        purpose: 'Queue ARI sync and inspect provider logs',
        routePath: 'distribution/ota-sync',
        permissions: P.otaSyncView,
        availability: 'available',
      },
      {
        id: 'ota-ari-monitor',
        label: 'ARI Monitor',
        sequence: 5,
        purpose: 'Track automatic ARI queue health, retries, cancellations, and validation errors',
        routePath: 'distribution/ota-ari-monitor',
        permissions: P.otaAriMonitorView,
        availability: 'available',
      },
      {
        id: 'ota-ari-matrix',
        label: 'ARI Matrix',
        sequence: 6,
        purpose: 'Compare PMS availability and rates with the last pushed OTA state',
        routePath: 'distribution/ota-ari-matrix',
        permissions: P.otaAriMatrixView,
        availability: 'available',
      },
      {
        id: 'ota-imports',
        label: 'OTA Imports',
        sequence: 7,
        purpose: 'Review OTA reservation imports, duplicates, and NeedsReview items',
        routePath: 'distribution/ota-imports',
        permissions: P.otaImportView,
        availability: 'available',
      },
      {
        id: 'ota-modifications',
        label: 'OTA Modifications',
        sequence: 8,
        purpose: 'Compare, validate, approve, and apply OTA reservation modifications',
        routePath: 'distribution/ota-modifications',
        permissions: P.otaModificationView,
        availability: 'available',
      },
      {
        id: 'ota-error-center',
        label: 'Error Center',
        sequence: 9,
        purpose: 'Resolve OTA operational errors and run reconciliation',
        routePath: 'distribution/ota-error-center',
        permissions: P.otaErrorView,
        availability: 'available',
      },
      {
        id: 'expedia-health',
        label: 'Expedia Health',
        sequence: 10,
        purpose: 'Monitor Expedia connection, ARI, import, confirmation, and review health',
        routePath: 'distribution/expedia-health',
        permissions: P.expediaHealthView,
        availability: 'available',
      },
      {
        id: 'go-mmt-health',
        label: 'Go-MMT Health',
        sequence: 11,
        purpose: 'Monitor Go-MMT connection, ARI, booking, payment, GST, and review health',
        routePath: 'distribution/go-mmt-health',
        permissions: P.goMmtHealthView,
        availability: 'available',
      },
      {
        id: 'go-mmt-payment-settlement',
        label: 'Go-MMT Settlement',
        sequence: 12,
        purpose: 'Search, reconcile, and dispute Go-MMT payment settlement records',
        routePath: 'distribution/go-mmt-payment-settlement',
        permissions: P.goMmtSettlementManage,
        availability: 'available',
      },
      {
        id: 'go-mmt-gst-invoice-upload',
        label: 'Go-MMT GST',
        sequence: 13,
        purpose: 'Track Go-MMT GST invoice upload and manual status actions',
        routePath: 'distribution/go-mmt-gst-invoice-upload',
        permissions: P.goMmtInvoiceManage,
        availability: 'available',
      },
    ],
  },
  {
    id: 'finance-accounting',
    label: 'Finance & Accounting',
    sequence: 7,
    iconClass: 'billing',
    items: [
      {
        id: 'finance-account-groups',
        label: 'Account Groups',
        sequence: 1,
        purpose: 'Maintain account group hierarchy and account classes',
        routePath: 'finance-accounting/account-groups',
        permissions: P.financeCoaView,
        availability: 'available',
      },
      {
        id: 'finance-chart-of-accounts',
        label: 'Chart of Accounts',
        sequence: 2,
        purpose: 'Maintain ledger accounts and posting controls',
        routePath: 'finance-accounting/chart-of-accounts',
        permissions: P.financeCoaView,
        availability: 'available',
      },
      {
        id: 'finance-ledger-mappings',
        label: 'Ledger Mappings',
        sequence: 3,
        purpose: 'Map revenue, tax, payment, and receivable sources to ledger accounts',
        routePath: 'finance-accounting/ledger-mappings',
        permissions: P.financeLedgerMappingView,
        availability: 'available',
      },
      {
        id: 'finance-fiscal-periods',
        label: 'Fiscal Years / Periods',
        sequence: 4,
        purpose: 'Open, lock, and reopen accounting calendars',
        routePath: 'finance-accounting/fiscal-periods',
        permissions: P.financePeriodView,
        availability: 'available',
      },
      {
        id: 'finance-posting-rules',
        label: 'Posting Rules',
        sequence: 5,
        purpose: 'Map operational events to balanced accounting entries',
        routePath: 'finance-accounting/posting-rules',
        permissions: P.financePostingView,
        availability: 'available',
      },
      {
        id: 'finance-posting-queue',
        label: 'Posting Queue',
        sequence: 6,
        purpose: 'Monitor failed, pending, and posted accounting events',
        routePath: 'finance-accounting/posting-queue',
        permissions: P.financePostingView,
        availability: 'available',
      },
      {
        id: 'finance-journals',
        label: 'Journals',
        sequence: 7,
        purpose: 'Review system journals and post manual adjustments',
        routePath: 'finance-accounting/journals',
        permissions: P.financeJournalView,
        availability: 'available',
      },
      {
        id: 'finance-receivables',
        label: 'Receivables',
        sequence: 8,
        purpose: 'Review guest, corporate, and agent receivable balances',
        routePath: 'finance-accounting/receivables',
        permissions: P.financeReceivableView,
        availability: 'available',
      },
      {
        id: 'finance-cash-bank',
        label: 'Cash & Bank',
        sequence: 9,
        purpose: 'Review cash, bank, and payment gateway ledger entries',
        routePath: 'finance-accounting/cash-bank',
        permissions: P.financeBankReconView,
        availability: 'available',
      },
      {
        id: 'finance-cashier-closing',
        label: 'Cashier Closing',
        sequence: 10,
        purpose: 'Open, close, and approve cashier shifts',
        routePath: 'finance-accounting/cashier-closing',
        permissions: P.financeCashierOpen,
        availability: 'available',
      },
      {
        id: 'finance-bank-accounts',
        label: 'Bank Accounts',
        sequence: 11,
        purpose: 'Configure bank accounts linked to ledger accounts',
        routePath: 'finance-accounting/bank-accounts',
        permissions: P.financeBankReconView,
        availability: 'available',
      },
      {
        id: 'finance-bank-reconciliation',
        label: 'Bank Reconciliation',
        sequence: 12,
        purpose: 'Import statement lines and match them with cash/bank ledger entries',
        routePath: 'finance-accounting/bank-reconciliation',
        permissions: P.financeBankReconView,
        availability: 'available',
      },
      {
        id: 'finance-reports',
        label: 'Finance Reports',
        sequence: 13,
        purpose: 'Run trial balance, general ledger, statements, cash book, and bank book',
        routePath: 'finance-accounting/reports',
        permissions: P.financeReportTrialBalance,
        availability: 'available',
      },
      {
        id: 'finance-gst-output-register',
        label: 'GST Output Register',
        sequence: 14,
        purpose: 'Review GST output tax ledger and e-invoice status',
        routePath: 'finance-accounting/gst-output-register',
        permissions: P.financeTaxView,
        availability: 'available',
      },
    ],
  },
  {
    id: 'reports',
    label: 'Reports',
    sequence: 8,
    iconClass: 'reports',
    items: [
      {
        id: 'reports-reservation-report',
        label: 'Booking Report',
        sequence: 1,
        purpose: 'Review reservation activity',
        routePath: 'reports/booking-report',
        permissions: P.reportBooking,
        availability: 'available',
      },
      {
        id: 'reports-arrival-report',
        label: 'Arrival Report',
        sequence: 2,
        purpose: 'Review expected arrivals',
        routePath: 'reports/arrival-report',
        permissions: P.reportBooking,
        availability: 'available',
      },
      {
        id: 'reports-departure-report',
        label: 'Departure Report',
        sequence: 3,
        purpose: 'Review expected departures',
        routePath: 'reports/departure-report',
        permissions: P.reportBooking,
        availability: 'available',
      },
      {
        id: 'reports-cancellation-report',
        label: 'Cancellation Report',
        sequence: 4,
        purpose: 'Review cancelled bookings',
        routePath: 'reports/cancellation-report',
        permissions: P.reportBooking,
        availability: 'available',
      },
      {
        id: 'reports-no-show-report',
        label: 'No-show Report',
        sequence: 5,
        purpose: 'Review no-show reservations',
        routePath: 'reports/no-show-report',
        permissions: P.reportBooking,
        availability: 'available',
      },
      {
        id: 'reports-occupancy-report',
        label: 'Daily Occupancy Report',
        sequence: 6,
        purpose: 'Review occupancy performance',
        routePath: 'reports/daily-occupancy-report',
        permissions: P.reportOccupancy,
        availability: 'available',
      },
      {
        id: 'reports-revenue-report',
        label: 'Invoice Report',
        sequence: 7,
        purpose: 'Review room and booking revenue',
        routePath: 'reports/invoice-report',
        permissions: P.reportRevenue,
        availability: 'available',
      },
      {
        id: 'reports-payment-report',
        label: 'Payment Collection Report',
        sequence: 8,
        purpose: 'Review payment collections and balances',
        routePath: 'reports/payment-collection-report',
        permissions: P.reportPayment,
        availability: 'available',
      },
      {
        id: 'reports-tax-report',
        label: 'Tax Report',
        sequence: 9,
        purpose: 'Review tax collections and summaries',
        routePath: 'reports/tax-report',
        permissions: P.reportTax,
        availability: 'available',
      },
      {
        id: 'reports-balance-due-report',
        label: 'Balance Due Report',
        sequence: 10,
        purpose: 'Review bookings with pending balances',
        routePath: 'reports/balance-due-report',
        permissions: P.reportPayment,
        availability: 'available',
      },
      {
        id: 'reports-housekeeping-task-report',
        label: 'Housekeeping Task Report',
        sequence: 11,
        purpose: 'Review cleaning task activity',
        routePath: 'reports/housekeeping-task-report',
        permissions: P.reportHousekeeping,
        availability: 'available',
      },
      {
        id: 'reports-maintenance-request-report',
        label: 'Maintenance Request Report',
        sequence: 12,
        purpose: 'Review maintenance request activity',
        routePath: 'reports/maintenance-request-report',
        permissions: P.reportHousekeeping,
        availability: 'available',
      },
    ],
  },
];

export function buildMastersSetupMenu(prefix: MenuRoutePrefix): MenuNode {
  return {
    id: 'masters-setup',
    label: 'Masters / Setup',
    translationKey: menuTranslationKey('masters-setup'),
    sequence: 1,
    level: 'menu',
    iconClass: 'setup',
    availability: 'available',
    accessScope: 'menu.masters-setup',
    children: MASTER_SETUP_GROUPS.map(group => ({
      id: group.id,
      label: group.label,
      translationKey: menuTranslationKey(group.id),
      sequence: group.sequence,
      level: 'group',
      iconClass: group.iconClass,
      availability: 'available',
      accessScope: `menu.masters-setup.${group.id}`,
      children: group.items.map(item => ({
        id: item.id,
        label: item.label,
        translationKey: menuTranslationKey(item.id),
        sequence: item.sequence,
        level: 'item',
        iconClass: item.iconClass ?? submenuIconClass(item.id),
        purpose: item.purpose,
        purposeTranslationKey: menuPurposeTranslationKey(item.id),
        route: item.routePath ? prefixedRoute(prefix, item.routePath) : undefined,
        activeMatchRoutes: item.activeMatchPaths?.map(path => prefixedRoute(prefix, path)),
        permissions: item.permissions,
        permissionMode: item.permissionMode,
        availability: item.availability,
        accessScope: `menu.masters-setup.${group.id}.${item.id}`,
      })),
    })),
  };
}

export function buildSettingsMenu(prefix: MenuRoutePrefix): MenuNode {
  return {
    id: 'settings',
    label: 'Settings',
    translationKey: menuTranslationKey('settings'),
    sequence: 8,
    level: 'menu',
    iconClass: 'settings',
    availability: 'available',
    accessScope: 'menu.settings',
    children: SETTINGS_ITEMS.map(item => ({
      id: item.id,
      label: item.label,
      translationKey: menuTranslationKey(item.id),
      sequence: item.sequence,
      level: 'item',
      iconClass: item.iconClass ?? submenuIconClass(item.id),
      purpose: item.purpose,
      purposeTranslationKey: menuPurposeTranslationKey(item.id),
      route: item.routePath ? prefixedRoute(prefix, item.routePath) : undefined,
      activeMatchRoutes: item.activeMatchPaths?.map(path => prefixedRoute(prefix, path)),
      permissions: item.permissions,
      permissionMode: item.permissionMode,
      availability: item.availability,
      accessScope: `menu.settings.${item.id}`,
    })),
  };
}

export function buildAdminOperationMenus(): readonly MenuNode[] {
  return ADMIN_OPERATION_MENUS.map(menu => ({
    id: menu.id,
    label: menu.label,
    translationKey: menuTranslationKey(menu.id),
    sequence: menu.sequence,
    level: 'menu',
    iconClass: menu.iconClass,
    availability: 'available',
    accessScope: `menu.${menu.id}`,
    children: menu.items.map(item => ({
      id: item.id,
      label: item.label,
      translationKey: menuTranslationKey(item.id),
      sequence: item.sequence,
      level: 'item',
      iconClass: item.iconClass ?? submenuIconClass(item.id),
      purpose: item.purpose,
      purposeTranslationKey: menuPurposeTranslationKey(item.id),
      route: item.routePath ? prefixedRoute('admin', item.routePath) : undefined,
      activeMatchRoutes: item.activeMatchPaths?.map(path => prefixedRoute('admin', path)),
      permissions: item.permissions,
      permissionMode: item.permissionMode,
      availability: item.availability,
      accessScope: `menu.${menu.id}.${item.id}`,
    })),
  }));
}

export function buildCommunicationMenu(prefix: MenuRoutePrefix): MenuNode {
  return {
    id: 'communication',
    label: 'Communication',
    translationKey: menuTranslationKey('communication'),
    sequence: 7,
    level: 'menu',
    iconClass: 'communication',
    availability: 'available',
    accessScope: 'menu.communication',
    children: COMMUNICATION_MENU_ITEMS.map(item => ({
      id: item.id,
      label: item.label,
      translationKey: menuTranslationKey(item.id),
      sequence: item.sequence,
      level: 'item',
      iconClass: item.iconClass ?? submenuIconClass(item.id),
      purpose: item.purpose,
      purposeTranslationKey: menuPurposeTranslationKey(item.id),
      route: item.routePath ? prefixedRoute(prefix, item.routePath) : undefined,
      activeMatchRoutes: item.activeMatchPaths?.map(path => prefixedRoute(prefix, path)),
      permissions: item.permissions,
      permissionMode: item.permissionMode,
      availability: item.availability,
      accessScope: `menu.communication.${item.id}`,
    })),
  };
}

export function flattenMenuItems(menu: MenuNode): readonly MenuNode[] {
  return (menu.children ?? []).flatMap(child => (child.level === 'item' ? [child] : flattenMenuItems(child)));
}

export function isMenuItemActive(item: MenuNode, url: string): boolean {
  const routeMatches = Boolean(item.route && (url === item.route || url.startsWith(`${item.route}/`)));
  const activeMatchRoutes = item.activeMatchRoutes ?? [];

  return routeMatches || activeMatchRoutes.some(route => url === route || url.startsWith(`${route}/`));
}

export function findActiveMenuItem(menu: MenuNode, url: string): MenuNode | undefined {
  return flattenMenuItems(menu)
    .filter(item => isMenuItemActive(item, url))
    .sort((left, right) => (right.route?.length ?? 0) - (left.route?.length ?? 0))[0];
}

export function findActiveMenuGroup(menu: MenuNode, url: string): MenuNode | undefined {
  const activeItem = findActiveMenuItem(menu, url);

  return menu.children?.find(group => group.children?.some(item => item.id === activeItem?.id));
}

export function filterMenuByAccess(menu: MenuNode, rules: readonly MenuAccessRule[] = []): MenuNode | null {
  const denied = new Set(rules.filter(rule => !rule.allowed).map(rule => rule.targetId));
  const allowed = new Set(rules.filter(rule => rule.allowed).map(rule => rule.targetId));
  const hasAllowRules = allowed.size > 0;

  const hasRule = (targets: Set<string>, node: MenuNode) => targets.has(node.id) || targets.has(node.accessScope);

  const filterNode = (node: MenuNode, ancestorAllowed = false): MenuNode | null => {
    if (hasRule(denied, node)) {
      return null;
    }

    const selfAllowed = hasRule(allowed, node);
    const children = node.children
      ?.map(child => filterNode(child, ancestorAllowed || selfAllowed))
      .filter((child): child is MenuNode => child !== null);
    const hasChildren = Boolean(children?.length);
    const isVisible = !hasAllowRules || ancestorAllowed || selfAllowed || hasChildren;

    if (!isVisible || (node.children && !hasChildren)) {
      return null;
    }

    return {
      ...node,
      children,
    };
  };

  return filterNode(menu);
}
