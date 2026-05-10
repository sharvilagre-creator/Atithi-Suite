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

export function flattenMenuItems(menu: MenuNode): readonly MenuNode[] {
  return (menu.children ?? []).flatMap(group => group.children ?? []);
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
