import {
  buildAdminOperationMenus,
  buildMastersSetupMenu,
  filterMenuByAccess,
  findActiveMenuGroup,
  findActiveMenuItem,
  flattenMenuItems,
  isMenuItemActive,
} from './masters-setup-menu.config';
import type { MenuNode } from './masters-setup-menu.config';

const EXPECTED_GROUP_LABELS = [
  'Property Setup',
  'Room Setup',
  'Rate & Inventory',
  'Guest & Customer',
  'Source & Channels',
  'Billing & Promotions',
  'Communication',
  'Menu Settings',
];

const EXPECTED_ITEM_LABELS = [
  'Hotels / Properties',
  'Hotel Settings',
  'Buildings / Wings',
  'Floors',
  'Room Types',
  'Bed Types',
  'Room View Types',
  'Rooms',
  'Meal Plans',
  'Cancellation / No-show Policies',
  'Rate Plans',
  'Tax Profiles',
  'Room Rate Calendar',
  'Room Inventory Calendar',
  'Customer Types',
  'Guest Types',
  'Guest Categories',
  'Document Types',
  'Corporate Customers',
  'Booking Sources',
  'Travel Agents / OTA',
  'Payment Methods',
  'Promo Codes / Discounts',
  'Notification Templates',
  'Theme Master',
];

const EXPECTED_ITEM_IDS = [
  'hotels-properties',
  'hotel-settings',
  'buildings-wings',
  'floors',
  'room-types',
  'bed-types',
  'room-view-types',
  'rooms',
  'meal-plans',
  'cancellation-no-show-policies',
  'rate-plans',
  'tax-profiles',
  'room-rate-calendar',
  'room-inventory-calendar',
  'customer-types',
  'guest-types',
  'guest-categories',
  'document-types',
  'corporate-customers',
  'booking-sources',
  'travel-agents-ota',
  'payment-methods',
  'promo-codes-discounts',
  'notification-templates',
  'theme-master',
];

const EXPECTED_OPERATION_MENU_LABELS = ['Front Office', 'Billing & Payments', 'Housekeeping', 'Reports'];

const EXPECTED_OPERATION_ITEM_LABELS = [
  'Availability Search',
  'Booking Quote / Price Calculation',
  'New Reservation',
  'Booking List',
  'Cancel Booking',
  'No-show',
  'Check-in',
  'Room Assignment',
  'Checkout',
  'Payment Collection',
  'Guest Folio',
  'Post Extra Charges',
  'Housekeeping Dashboard',
  'Room Cleaning Status',
  'Maintenance Request',
  'Out of Service Room',
  'Out of Order Room',
  'Reservation Report',
  'Arrival Report',
  'Departure Report',
  'Cancellation Report',
  'No-show Report',
  'Occupancy Report',
  'Revenue Report',
  'Payment Report',
  'Tax Report',
  'Guest Report',
  'Room Status Report',
  'Audit Report',
];

function collectNodes(node: MenuNode): MenuNode[] {
  return [node, ...(node.children ?? []).flatMap(child => collectNodes(child))];
}

describe('masters setup menu catalog', () => {
  it('contains the revised parent and groups in sequence', () => {
    const menu = buildMastersSetupMenu('admin');

    expect(menu.label).toBe('Masters / Setup');
    expect(menu.id).toBe('masters-setup');
    expect(menu.children?.map(group => group.label)).toEqual(EXPECTED_GROUP_LABELS);
    expect(menu.children?.map(group => group.sequence)).toEqual([1, 2, 3, 4, 5, 6, 7, 8]);
  });

  it('contains exactly 25 revised items with global sequences 1 through 25', () => {
    const items = flattenMenuItems(buildMastersSetupMenu('admin'));

    expect(items).toHaveLength(25);
    expect(items.map(item => item.sequence).sort((left, right) => left - right)).toEqual(
      Array.from({ length: 25 }, (_, index) => index + 1)
    );
    expect(items.map(item => item.label)).toEqual(EXPECTED_ITEM_LABELS);
    expect(items.map(item => item.id)).toEqual(EXPECTED_ITEM_IDS);
  });

  it('uses stable unique IDs and access scopes for every menu node', () => {
    const nodes = collectNodes(buildMastersSetupMenu('admin'));
    const ids = new Set(nodes.map(node => node.id));
    const accessScopes = new Set(nodes.map(node => node.accessScope));

    expect(nodes).toHaveLength(34);
    expect(ids.size).toBe(nodes.length);
    expect(accessScopes.size).toBe(nodes.length);
    expect(nodes.every(node => Boolean(node.id && node.label && node.accessScope))).toBe(true);
  });

  it('maps available Admin and Owner routes with their route prefixes', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'hotels-properties')?.route).toBe('/admin/property/hotels');
    expect(ownerItems.find(item => item.id === 'hotels-properties')?.route).toBe('/owner/property/hotels');
    expect(adminItems.find(item => item.id === 'hotel-settings')?.route).toBe(
      '/admin/property/hotels/operational-settings'
    );
    expect(ownerItems.find(item => item.id === 'buildings-wings')?.route).toBe(
      '/owner/property/hotels/view-buildings'
    );
    expect(adminItems.find(item => item.id === 'floors')?.route).toBe('/admin/property/hotels/floors');
    expect(ownerItems.find(item => item.id === 'rooms')?.route).toBe('/owner/property/rooms/rooms');
  });

  it('maps the available Billing & Promotions routes after their forms are implemented', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'payment-methods')?.route).toBe(
      '/admin/property/billing-promotions/payment-methods'
    );
    expect(ownerItems.find(item => item.id === 'promo-codes-discounts')?.route).toBe(
      '/owner/property/billing-promotions/promo-codes-discounts'
    );
  });

  it('maps the available Guest & Customer routes after their forms are implemented', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'customer-types')?.route).toBe(
      '/admin/property/guest-customer/customer-types'
    );
    expect(ownerItems.find(item => item.id === 'guest-types')?.route).toBe(
      '/owner/property/guest-customer/guest-types'
    );
    expect(adminItems.find(item => item.id === 'corporate-customers')?.route).toBe(
      '/admin/property/guest-customer/corporate-customers'
    );
  });

  it('maps the available Rate & Inventory routes after their forms are implemented', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'meal-plans')?.route).toBe('/admin/property/rate-inventory/meal-plans');
    expect(ownerItems.find(item => item.id === 'rate-plans')?.route).toBe('/owner/property/rate-inventory/rate-plans');
    expect(adminItems.find(item => item.id === 'room-rate-calendar')?.route).toBe(
      '/admin/property/rate-inventory/room-rate-calendar'
    );
    expect(ownerItems.find(item => item.id === 'room-inventory-calendar')?.route).toBe(
      '/owner/property/rate-inventory/room-inventory-calendar'
    );
  });

  it('maps the available Source & Channels routes after their forms are implemented', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'booking-sources')?.route).toBe(
      '/admin/property/source-channels/booking-sources'
    );
    expect(ownerItems.find(item => item.id === 'travel-agents-ota')?.route).toBe(
      '/owner/property/source-channels/travel-agents-ota'
    );
  });

  it('maps the available Communication routes after their forms are implemented', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'notification-templates')?.route).toBe(
      '/admin/property/communication/notification-templates'
    );
    expect(ownerItems.find(item => item.id === 'notification-templates')?.route).toBe(
      '/owner/property/communication/notification-templates'
    );
  });

  it('maps the available Menu Settings routes after Theme Master is implemented', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'theme-master')?.route).toBe('/admin/property/theme-master/themes');
    expect(ownerItems.find(item => item.id === 'theme-master')?.route).toBe('/owner/property/theme-master/themes');
  });

  it('finds the active item and group from direct routes', () => {
    const menu = buildMastersSetupMenu('admin');

    expect(findActiveMenuItem(menu, '/admin/property/rooms/room-types')?.id).toBe('room-types');
    expect(findActiveMenuGroup(menu, '/admin/property/rooms/room-types')?.id).toBe('room-setup');
    expect(findActiveMenuItem(menu, '/admin/property/source-channels/booking-sources')?.id).toBe('booking-sources');
    expect(findActiveMenuGroup(menu, '/admin/property/source-channels/booking-sources')?.id).toBe('source-channels');
    expect(findActiveMenuItem(menu, '/admin/property/billing-promotions/payment-methods')?.id).toBe('payment-methods');
    expect(findActiveMenuGroup(menu, '/admin/property/billing-promotions/payment-methods')?.id).toBe('billing-promotions');
    expect(findActiveMenuItem(menu, '/admin/property/communication/notification-templates')?.id).toBe('notification-templates');
    expect(findActiveMenuGroup(menu, '/admin/property/communication/notification-templates')?.id).toBe('communication');
    expect(findActiveMenuItem(menu, '/admin/property/theme-master/themes')?.id).toBe('theme-master');
    expect(findActiveMenuGroup(menu, '/admin/property/theme-master/themes')?.id).toBe('menu-settings');
  });

  it('uses active match routes for the consolidated Hotel Settings item', () => {
    const menu = buildMastersSetupMenu('admin');
    const hotelSettings = flattenMenuItems(menu).find(item => item.id === 'hotel-settings')!;

    expect(isMenuItemActive(hotelSettings, '/admin/property/hotels/operational-settings')).toBe(true);
    expect(isMenuItemActive(hotelSettings, '/admin/property/hotels/booking-policy-settings')).toBe(true);
    expect(findActiveMenuItem(menu, '/admin/property/hotels/booking-policy-settings')?.id).toBe('hotel-settings');
    expect(findActiveMenuGroup(menu, '/admin/property/hotels/booking-policy-settings')?.id).toBe('property-setup');
  });

  it('filters inaccessible items and hides groups with no remaining children', () => {
    const filtered = filterMenuByAccess(buildMastersSetupMenu('admin'), [{ targetId: 'room-types', allowed: true }]);
    const items = flattenMenuItems(filtered!);

    expect(items.map(item => item.id)).toEqual(['room-types']);
    expect(filtered?.children?.map(group => group.id)).toEqual(['room-setup']);
  });

  it('can allow a whole revised group for future role access', () => {
    const filtered = filterMenuByAccess(buildMastersSetupMenu('admin'), [{ targetId: 'rate-inventory', allowed: true }]);
    const items = flattenMenuItems(filtered!);

    expect(filtered?.children?.map(group => group.id)).toEqual(['rate-inventory']);
    expect(items.map(item => item.id)).toEqual([
      'meal-plans',
      'cancellation-no-show-policies',
      'rate-plans',
      'tax-profiles',
      'room-rate-calendar',
      'room-inventory-calendar',
    ]);
  });

  it('removes explicitly denied items', () => {
    const filtered = filterMenuByAccess(buildMastersSetupMenu('admin'), [
      { targetId: 'hotels-properties', allowed: false },
    ]);
    const items = flattenMenuItems(filtered!);

    expect(items.some(item => item.id === 'hotels-properties')).toBe(false);
    expect(items.some(item => item.id === 'buildings-wings')).toBe(true);
  });

  it('builds the Admin operation menus with requested submenu labels', () => {
    const menus = buildAdminOperationMenus();
    const items = menus.flatMap(menu => flattenMenuItems(menu));

    expect(menus.map(menu => menu.label)).toEqual(EXPECTED_OPERATION_MENU_LABELS);
    expect(items).toHaveLength(29);
    expect(items.map(item => item.label)).toEqual(EXPECTED_OPERATION_ITEM_LABELS);
  });

  it('maps Admin operation submenu items to distinct Admin routes', () => {
    const items = buildAdminOperationMenus().flatMap(menu => flattenMenuItems(menu));

    expect(items.find(item => item.id === 'front-office-new-reservation')?.route).toBe(
      '/admin/front-office-new-reservation'
    );
    expect(items.find(item => item.id === 'front-office-availability-search')?.route).toBe(
      '/admin/availability-search'
    );
    expect(items.find(item => item.id === 'front-office-booking-quote-price-calculation')?.route).toBe(
      '/admin/front-office-booking-quote-price-calculation'
    );
    expect(items.find(item => item.id === 'billing-guest-folio')?.route).toBe('/admin/billing-guest-folio');
    expect(items.find(item => item.id === 'housekeeping-out-of-order-room')?.route).toBe(
      '/admin/housekeeping-out-of-order-room'
    );
    expect(items.find(item => item.id === 'reports-tax-report')?.route).toBe('/admin/reports-tax-report');
  });

  it('finds active items from single-level Admin operation menus', () => {
    const reportsMenu = buildAdminOperationMenus().find(menu => menu.id === 'reports')!;

    expect(findActiveMenuItem(reportsMenu, '/admin/reports-tax-report')?.id).toBe('reports-tax-report');
    expect(findActiveMenuGroup(reportsMenu, '/admin/reports-tax-report')).toBeUndefined();
  });
});
