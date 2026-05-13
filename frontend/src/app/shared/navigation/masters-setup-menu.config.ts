export type MenuAvailability = 'available' | 'future';
export type MenuLevel = 'menu' | 'group' | 'item';
export type MenuRoutePrefix = 'admin' | 'owner';

export interface MenuNode {
  readonly id: string;
  readonly label: string;
  readonly sequence: number;
  readonly level: MenuLevel;
  readonly purpose?: string;
  readonly iconClass?: string;
  readonly route?: string;
  readonly activeMatchRoutes?: readonly string[];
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
  readonly routePath?: string;
  readonly activeMatchPaths?: readonly string[];
  readonly availability: MenuAvailability;
}

interface MenuGroupDefinition {
  readonly id: string;
  readonly label: string;
  readonly sequence: number;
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
        purpose: 'Operational, booking, billing, and numbering settings',
        routePath: 'property/hotels/operational-settings',
        activeMatchPaths: ['property/hotels/operational-settings', 'property/hotels/booking-policy-settings'],
        availability: 'available',
      },
      {
        id: 'buildings-wings',
        label: 'Buildings / Wings',
        sequence: 3,
        purpose: 'Main building, tower, wing, block',
        routePath: 'property/hotels/view-buildings',
        availability: 'available',
      },
      {
        id: 'floors',
        label: 'Floors',
        sequence: 4,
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
    items: [
      {
        id: 'room-types',
        label: 'Room Types',
        sequence: 5,
        purpose: 'Standard, Deluxe, Suite, Family Room',
        routePath: 'property/rooms/room-types',
        availability: 'available',
      },
      {
        id: 'bed-types',
        label: 'Bed Types',
        sequence: 6,
        purpose: 'Single, Double, Queen, King, Twin',
        routePath: 'property/rooms/bed-types',
        availability: 'available',
      },
      {
        id: 'room-view-types',
        label: 'Room View Types',
        sequence: 7,
        purpose: 'City View, Sea View, Garden View',
        routePath: 'property/rooms/room-view-types',
        availability: 'available',
      },
      {
        id: 'rooms',
        label: 'Rooms',
        sequence: 8,
        purpose: 'Actual rooms: 101, 102, 201',
        routePath: 'property/rooms/rooms',
        availability: 'available',
      },
    ],
  },
  {
    id: 'rate-inventory',
    label: 'Rate & Inventory',
    sequence: 3,
    items: [
      {
        id: 'meal-plans',
        label: 'Meal Plans',
        sequence: 9,
        purpose: 'Room Only, Breakfast, Half Board, Full Board',
        routePath: 'property/rate-inventory/meal-plans',
        availability: 'available',
      },
      {
        id: 'cancellation-no-show-policies',
        label: 'Cancellation / No-show Policies',
        sequence: 10,
        purpose: 'Cancellation and no-show rules',
        routePath: 'property/rate-inventory/cancellation-policies',
        availability: 'available',
      },
      {
        id: 'rate-plans',
        label: 'Rate Plans',
        sequence: 11,
        purpose: 'Room Only, Breakfast Rate, Non-refundable',
        routePath: 'property/rate-inventory/rate-plans',
        availability: 'available',
      },
      {
        id: 'tax-profiles',
        label: 'Tax Profiles',
        sequence: 12,
        purpose: 'GST, VAT, city tax, tourism tax',
        routePath: 'property/rate-inventory/tax-profiles',
        availability: 'available',
      },
      {
        id: 'room-rate-calendar',
        label: 'Room Rate Calendar',
        sequence: 13,
        purpose: 'Date-wise room price',
        routePath: 'property/rate-inventory/room-rate-calendar',
        availability: 'available',
      },
      {
        id: 'room-inventory-calendar',
        label: 'Room Inventory Calendar',
        sequence: 14,
        purpose: 'Date-wise room availability',
        routePath: 'property/rate-inventory/room-inventory-calendar',
        availability: 'available',
      },
    ],
  },
  {
    id: 'guest-customer',
    label: 'Guest & Customer',
    sequence: 4,
    items: [
      {
        id: 'customer-types',
        label: 'Customer Types',
        sequence: 15,
        purpose: 'Individual, Corporate, OTA, Walk-in',
        routePath: 'property/guest-customer/customer-types',
        availability: 'available',
      },
      {
        id: 'guest-types',
        label: 'Guest Types',
        sequence: 16,
        purpose: 'Primary Adult, Adult, Child, Infant',
        routePath: 'property/guest-customer/guest-types',
        availability: 'available',
      },
      {
        id: 'guest-categories',
        label: 'Guest Categories',
        sequence: 17,
        purpose: 'Regular, VIP, Corporate, Repeat Guest',
        routePath: 'property/guest-customer/guest-categories',
        availability: 'available',
      },
      {
        id: 'document-types',
        label: 'Document Types',
        sequence: 18,
        purpose: 'Aadhaar, Passport, Driving License',
        routePath: 'property/guest-customer/document-types',
        availability: 'available',
      },
      {
        id: 'corporate-customers',
        label: 'Corporate Customers',
        sequence: 19,
        purpose: 'Company customers and credit billing',
        routePath: 'property/guest-customer/corporate-customers',
        availability: 'available',
      },
    ],
  },
  {
    id: 'source-channels',
    label: 'Source & Channels',
    sequence: 5,
    items: [
      {
        id: 'booking-sources',
        label: 'Booking Sources',
        sequence: 20,
        purpose: 'Website, Front Desk, OTA, Phone, Agent',
        routePath: 'property/source-channels/booking-sources',
        availability: 'available',
      },
      {
        id: 'travel-agents-ota',
        label: 'Travel Agents / OTA',
        sequence: 21,
        purpose: 'Booking.com, Agoda, local agents',
        routePath: 'property/source-channels/travel-agents-ota',
        availability: 'available',
      },
    ],
  },
  {
    id: 'billing-promotions',
    label: 'Billing & Promotions',
    sequence: 6,
    items: [
      {
        id: 'payment-methods',
        label: 'Payment Methods',
        sequence: 22,
        purpose: 'Cash, Card, UPI, Bank Transfer',
        routePath: 'property/billing-promotions/payment-methods',
        availability: 'available',
      },
      {
        id: 'promo-codes-discounts',
        label: 'Promo Codes / Discounts',
        sequence: 23,
        purpose: 'Offers, coupon codes, discounts',
        routePath: 'property/billing-promotions/promo-codes-discounts',
        availability: 'available',
      },
    ],
  },
  {
    id: 'communication',
    label: 'Communication',
    sequence: 7,
    items: [
      {
        id: 'notification-templates',
        label: 'Notification Templates',
        sequence: 24,
        purpose: 'Email, SMS, WhatsApp templates',
        routePath: 'property/communication/notification-templates',
        availability: 'available',
      },
    ],
  },
  {
    id: 'menu-settings',
    label: 'Menu Settings',
    sequence: 8,
    items: [
      {
        id: 'theme-master',
        label: 'Theme Master',
        sequence: 25,
        purpose: 'Theme colors, fonts, assets, and current application theme',
        routePath: 'property/theme-master/themes',
        availability: 'available',
      },
    ],
  },
];

const prefixedRoute = (prefix: MenuRoutePrefix, path: string) => `/${prefix}/${path}`;

const ADMIN_OPERATION_MENUS: readonly AdminMenuDefinition[] = [
  {
    id: 'front-office',
    label: 'Front Office',
    sequence: 2,
    iconClass: 'accounts',
    items: [
      {
        id: 'front-office-availability-search',
        label: 'Availability Search',
        sequence: 1,
        purpose: 'Search room availability by stay dates, guests, and room needs',
        routePath: 'availability-search',
        availability: 'available',
      },
      {
        id: 'front-office-booking-quote-price-calculation',
        label: 'Booking Quote / Price Calculation',
        sequence: 2,
        purpose: 'Calculate booking quote and price before creating a reservation',
        routePath: 'front-office-booking-quote-price-calculation',
        availability: 'available',
      },
      {
        id: 'front-office-new-reservation',
        label: 'New Reservation',
        sequence: 3,
        purpose: 'Create a new guest reservation',
        routePath: 'front-office-new-reservation',
        availability: 'available',
      },
      {
        id: 'front-office-walk-in',
        label: 'Walk-in Booking',
        sequence: 4,
        purpose: 'Create and check in walk-in guests quickly at the front desk',
        routePath: 'front-office/walk-in',
        availability: 'available',
      },
      {
        id: 'front-office-booking-list',
        label: 'Booking List',
        sequence: 5,
        purpose: 'View and manage existing bookings',
        routePath: 'front-office/bookings',
        availability: 'available',
      },
      {
        id: 'front-office-cancelled-bookings',
        label: 'Cancelled Bookings',
        sequence: 6,
        purpose: 'Review cancelled reservations and refund-due balances',
        routePath: 'front-office/cancelled-bookings',
        availability: 'available',
      },
      {
        id: 'front-office-no-show-bookings',
        label: 'No-show Bookings',
        sequence: 7,
        purpose: 'Review reservations marked as no-show',
        routePath: 'front-office/no-show-bookings',
        availability: 'available',
      },
      {
        id: 'front-office-no-show-pending',
        label: 'No-show Pending',
        sequence: 8,
        purpose: 'Mark confirmed missed arrivals as no-show',
        routePath: 'front-office/no-show-pending',
        availability: 'available',
      },
      {
        id: 'front-office-check-in',
        label: 'Check-in',
        sequence: 9,
        purpose: 'Check arriving guests into the property',
        routePath: 'front-office-check-in',
        availability: 'available',
      },
      {
        id: 'front-office-room-assignment',
        label: 'Room Assignment',
        sequence: 10,
        purpose: 'Assign rooms to reservations and arrivals',
        routePath: 'front-office-room-assignment',
        availability: 'available',
      },
      {
        id: 'front-office-checkout',
        label: 'Checkout',
        sequence: 11,
        purpose: 'Complete guest checkout and departure',
        routePath: 'front-office-checkout',
        availability: 'available',
      },
    ],
  },
  {
    id: 'billing-payments',
    label: 'Billing & Payments',
    sequence: 3,
    iconClass: 'plans',
    items: [
      {
        id: 'billing-payment-collection',
        label: 'Payment Collection',
        sequence: 1,
        purpose: 'Collect and review guest payments',
        routePath: 'billing/payments',
        availability: 'available',
      },
      {
        id: 'billing-payment-history',
        label: 'Payment History',
        sequence: 2,
        purpose: 'Review payment receipts, methods, references, and statuses',
        routePath: 'billing/history',
        availability: 'available',
      },
      {
        id: 'billing-refund-due',
        label: 'Refund Due',
        sequence: 3,
        purpose: 'Review and process refund due bookings',
        routePath: 'billing/refunds',
        availability: 'available',
      },
    ],
  },
  {
    id: 'housekeeping',
    label: 'Housekeeping',
    sequence: 4,
    iconClass: 'settings',
    items: [
      {
        id: 'housekeeping-dashboard',
        label: 'Housekeeping Dashboard',
        sequence: 1,
        purpose: 'Monitor housekeeping workload and room readiness',
        routePath: 'housekeeping-dashboard',
        availability: 'available',
      },
      {
        id: 'housekeeping-room-cleaning-status',
        label: 'Room Cleaning Status',
        sequence: 2,
        purpose: 'Track and update room cleaning status',
        routePath: 'housekeeping-room-cleaning-status',
        availability: 'available',
      },
      {
        id: 'housekeeping-maintenance-request',
        label: 'Maintenance Request',
        sequence: 3,
        purpose: 'Create and review maintenance requests',
        routePath: 'housekeeping-maintenance-request',
        availability: 'available',
      },
      {
        id: 'housekeeping-out-of-service-room',
        label: 'Out of Service Room',
        sequence: 4,
        purpose: 'Manage rooms temporarily out of service',
        routePath: 'housekeeping-out-of-service-room',
        availability: 'available',
      },
      {
        id: 'housekeeping-out-of-order-room',
        label: 'Out of Order Room',
        sequence: 5,
        purpose: 'Manage rooms blocked as out of order',
        routePath: 'housekeeping-out-of-order-room',
        availability: 'available',
      },
    ],
  },
  {
    id: 'reports',
    label: 'Reports',
    sequence: 5,
    iconClass: 'plans',
    items: [
      {
        id: 'reports-reservation-report',
        label: 'Reservation Report',
        sequence: 1,
        purpose: 'Review reservation activity',
        routePath: 'reports-reservation-report',
        availability: 'available',
      },
      {
        id: 'reports-arrival-report',
        label: 'Arrival Report',
        sequence: 2,
        purpose: 'Review expected arrivals',
        routePath: 'reports-arrival-report',
        availability: 'available',
      },
      {
        id: 'reports-departure-report',
        label: 'Departure Report',
        sequence: 3,
        purpose: 'Review expected departures',
        routePath: 'reports-departure-report',
        availability: 'available',
      },
      {
        id: 'reports-cancellation-report',
        label: 'Cancellation Report',
        sequence: 4,
        purpose: 'Review cancelled bookings',
        routePath: 'reports-cancellation-report',
        availability: 'available',
      },
      {
        id: 'reports-no-show-report',
        label: 'No-show Report',
        sequence: 5,
        purpose: 'Review no-show reservations',
        routePath: 'reports-no-show-report',
        availability: 'available',
      },
      {
        id: 'reports-occupancy-report',
        label: 'Occupancy Report',
        sequence: 6,
        purpose: 'Review occupancy performance',
        routePath: 'reports-occupancy-report',
        availability: 'available',
      },
      {
        id: 'reports-revenue-report',
        label: 'Revenue Report',
        sequence: 7,
        purpose: 'Review room and booking revenue',
        routePath: 'reports-revenue-report',
        availability: 'available',
      },
      {
        id: 'reports-payment-report',
        label: 'Payment Report',
        sequence: 8,
        purpose: 'Review payment collections and balances',
        routePath: 'reports-payment-report',
        availability: 'available',
      },
      {
        id: 'reports-tax-report',
        label: 'Tax Report',
        sequence: 9,
        purpose: 'Review tax collections and summaries',
        routePath: 'reports-tax-report',
        availability: 'available',
      },
      {
        id: 'reports-guest-report',
        label: 'Guest Report',
        sequence: 10,
        purpose: 'Review guest records and stay activity',
        routePath: 'reports-guest-report',
        availability: 'available',
      },
      {
        id: 'reports-room-status-report',
        label: 'Room Status Report',
        sequence: 11,
        purpose: 'Review room status by property and date',
        routePath: 'reports-room-status-report',
        availability: 'available',
      },
      {
        id: 'reports-audit-report',
        label: 'Audit Report',
        sequence: 12,
        purpose: 'Review audit activity and sensitive changes',
        routePath: 'reports-audit-report',
        availability: 'available',
      },
    ],
  },
];

export function buildMastersSetupMenu(prefix: MenuRoutePrefix): MenuNode {
  return {
    id: 'masters-setup',
    label: 'Masters / Setup',
    sequence: 1,
    level: 'menu',
    iconClass: 'clients',
    availability: 'available',
    accessScope: 'menu.masters-setup',
    children: MASTER_SETUP_GROUPS.map(group => ({
      id: group.id,
      label: group.label,
      sequence: group.sequence,
      level: 'group',
      availability: 'available',
      accessScope: `menu.masters-setup.${group.id}`,
      children: group.items.map(item => ({
        id: item.id,
        label: item.label,
        sequence: item.sequence,
        level: 'item',
        purpose: item.purpose,
        route: item.routePath ? prefixedRoute(prefix, item.routePath) : undefined,
        activeMatchRoutes: item.activeMatchPaths?.map(path => prefixedRoute(prefix, path)),
        availability: item.availability,
        accessScope: `menu.masters-setup.${group.id}.${item.id}`,
      })),
    })),
  };
}

export function buildAdminOperationMenus(): readonly MenuNode[] {
  return ADMIN_OPERATION_MENUS.map(menu => ({
    id: menu.id,
    label: menu.label,
    sequence: menu.sequence,
    level: 'menu',
    iconClass: menu.iconClass,
    availability: 'available',
    accessScope: `menu.${menu.id}`,
    children: menu.items.map(item => ({
      id: item.id,
      label: item.label,
      sequence: item.sequence,
      level: 'item',
      purpose: item.purpose,
      route: item.routePath ? prefixedRoute('admin', item.routePath) : undefined,
      activeMatchRoutes: item.activeMatchPaths?.map(path => prefixedRoute('admin', path)),
      availability: item.availability,
      accessScope: `menu.${menu.id}.${item.id}`,
    })),
  }));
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
