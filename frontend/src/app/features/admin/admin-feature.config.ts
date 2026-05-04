export interface AdminFeature {
  spec: string;
  path: string;
  title: string;
  shortTitle: string;
  priority: 'Must have' | 'Should have';
  purpose: string;
  records: string[];
  adminActions: string[];
}

export const ADMIN_FEATURES: AdminFeature[] = [
  {
    spec: '002-identity-access',
    path: 'identity-access',
    title: 'Identity & Access',
    shortTitle: 'Identity',
    priority: 'Must have',
    purpose: 'Users, roles, permissions, login access, and account governance.',
    records: ['Users', 'Roles', 'Permissions', 'Sessions'],
    adminActions: ['Review users', 'Assign roles', 'Suspend access', 'Audit permission changes'],
  },
  {
    spec: '008-hotel-property-management',
    path: 'property/hotels',
    title: 'Hotels / Properties',
    shortTitle: 'Hotels',
    priority: 'Must have',
    purpose: 'Hotel/property setup, operational defaults, contacts, billing, amenities, media, and staff access.',
    records: ['Hotels', 'Addresses', 'Contacts', 'Operations', 'Billing', 'Number sequences'],
    adminActions: ['Add hotel', 'Activate property', 'Set default hotel', 'Manage media and staff access'],
  },
  {
    spec: '003-property-room-management',
    path: 'property-room-management',
    title: 'Property & Room Management',
    shortTitle: 'Properties',
    priority: 'Must have',
    purpose: 'Hotels, branches, floors, rooms, room types, and amenities.',
    records: ['Hotels', 'Branches', 'Floors', 'Rooms', 'Room types', 'Amenities'],
    adminActions: ['Approve properties', 'Manage room catalog', 'Review amenities', 'Track room status'],
  },
  {
    spec: '004-rate-pricing-inventory',
    path: 'rate-pricing-inventory',
    title: 'Rate, Pricing & Inventory',
    shortTitle: 'Rates',
    priority: 'Must have',
    purpose: 'Rate plans, taxes, seasonal pricing, and date-wise room inventory.',
    records: ['Rate plans', 'Taxes', 'Seasonal prices', 'Room inventory'],
    adminActions: ['Review rate plans', 'Manage tax setup', 'Inspect date-wise inventory', 'Audit price changes'],
  },
  {
    spec: '005-availability-search',
    path: 'availability-search',
    title: 'Availability Search',
    shortTitle: 'Availability',
    priority: 'Must have',
    purpose: 'Search visibility across dates, guests, room types, price, and availability.',
    records: ['Search criteria', 'Availability results', 'Room type filters', 'Price filters'],
    adminActions: ['Verify search results', 'Inspect unavailable dates', 'Review filter behavior', 'Monitor search errors'],
  },
  {
    spec: '006-booking-lifecycle',
    path: 'booking-lifecycle',
    title: 'Booking Lifecycle',
    shortTitle: 'Bookings',
    priority: 'Must have',
    purpose: 'Booking creation, modification, cancellation, no-show, and status governance.',
    records: ['Bookings', 'Booking rooms', 'Status history', 'Cancellation events'],
    adminActions: ['Review bookings', 'Cancel bookings', 'Monitor pending holds', 'Audit status changes'],
  },
  {
    spec: '007-payment-invoice-refund',
    path: 'payment-invoice-refund',
    title: 'Payment, Invoice & Refund',
    shortTitle: 'Payments',
    priority: 'Should have',
    purpose: 'Payment gateway events, invoices, refunds, deposits, and failed-payment release.',
    records: ['Payments', 'Invoices', 'Refunds', 'Deposits', 'Gateway transactions'],
    adminActions: ['Review payments', 'Track failed payments', 'Issue refunds', 'Audit invoice changes'],
  },
  {
    spec: '008-checkin-checkout-housekeeping',
    path: 'checkin-checkout-housekeeping',
    title: 'Check-in, Checkout & Housekeeping',
    shortTitle: 'Operations',
    priority: 'Should have',
    purpose: 'Guest arrival, departure, room status, cleaning, and maintenance workflows.',
    records: ['Check-ins', 'Checkouts', 'Room status', 'Cleaning tasks', 'Maintenance tasks'],
    adminActions: ['Review arrivals', 'Track departures', 'Monitor room status', 'Escalate maintenance'],
  },
  {
    spec: '009-notifications',
    path: 'notifications',
    title: 'Notifications',
    shortTitle: 'Notifications',
    priority: 'Should have',
    purpose: 'Email, SMS, WhatsApp, and push-ready notification operations.',
    records: ['Templates', 'Delivery attempts', 'Provider events', 'Notification preferences'],
    adminActions: ['Review templates', 'Monitor delivery', 'Retry failures', 'Audit message changes'],
  },
  {
    spec: '010-reporting-audit',
    path: 'reporting-audit',
    title: 'Reporting & Audit',
    shortTitle: 'Reports',
    priority: 'Should have',
    purpose: 'Occupancy, revenue, cancellations, and audit logs.',
    records: ['Occupancy reports', 'Revenue reports', 'Cancellation reports', 'Audit logs'],
    adminActions: ['View reports', 'Export audit logs', 'Review sensitive changes', 'Monitor compliance events'],
  },
];

export function findAdminFeature(path: string | null): AdminFeature {
  return ADMIN_FEATURES.find(feature => feature.path === path) ?? ADMIN_FEATURES[0];
}
