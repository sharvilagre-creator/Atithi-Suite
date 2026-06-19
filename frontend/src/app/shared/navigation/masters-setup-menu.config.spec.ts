import {
  buildAdminOperationMenus,
  buildCommunicationMenu,
  buildMastersSetupMenu,
  buildSettingsMenu,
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
  'Amenities Master',
  'Rate & Inventory',
  'Guest & Customer',
  'Source & Channels',
  'Billing & Promotions',
];

const EXPECTED_ITEM_LABELS = [
  'Hotels / Properties',
  'Hotel Settings',
  'Booking Policy Settings',
  'Buildings / Wings',
  'Floors',
  'Room Types',
  'Bed Types',
  'Room View Types',
  'Rooms',
  'Amenity Categories',
  'Amenities',
  'Hotel Amenities',
  'Room Type Amenities',
  'Room Amenities',
  'Meal Plans',
  'Cancellation / No-show Policies',
  'Rate Plans',
  'Tax Profiles',
  'Room Rate Calendar',
  'Room Inventory Calendar',
  'Holiday / Season Calendar',
  'Customer Types',
  'Guest Types',
  'Guest Categories',
  'Document Types',
  'Corporate Customers',
  'Booking Sources',
  'Travel Agents / OTA',
  'Payment Methods',
  'Promo Codes / Discounts',
];

const EXPECTED_ITEM_IDS = [
  'hotels-properties',
  'hotel-settings',
  'booking-policy-settings',
  'buildings-wings',
  'floors',
  'room-types',
  'bed-types',
  'room-view-types',
  'rooms',
  'amenity-categories',
  'amenities',
  'hotel-amenities',
  'room-type-amenities',
  'room-amenities',
  'meal-plans',
  'cancellation-no-show-policies',
  'rate-plans',
  'tax-profiles',
  'room-rate-calendar',
  'room-inventory-calendar',
  'holiday-season-calendar',
  'customer-types',
  'guest-types',
  'guest-categories',
  'document-types',
  'corporate-customers',
  'booking-sources',
  'travel-agents-ota',
  'payment-methods',
  'promo-codes-discounts',
];

const EXPECTED_SETTINGS_ITEM_LABELS = ['Theme Master', 'System Administration', 'Missing Translations'];
const EXPECTED_SETTINGS_ITEM_IDS = ['theme-master', 'system-administration', 'missing-translations'];

const EXPECTED_COMMUNICATION_ITEM_LABELS = [
  'Dashboard',
  'Templates',
  'Inbox',
  'Reminders',
  'In-app Notifications',
  'Queue',
  'Logs',
  'Manual Send',
  'Provider Settings',
  'Push Devices',
  'Rules',
];
const EXPECTED_COMMUNICATION_ITEM_IDS = [
  'communication-dashboard',
  'notification-templates',
  'notification-inbox',
  'notification-reminders',
  'in-app-notifications',
  'notification-queue',
  'notification-logs',
  'manual-send',
  'provider-settings',
  'push-devices',
  'notification-rules',
];

const EXPECTED_OPERATION_MENU_LABELS = ['Dashboard', 'Front Office', 'Billing & Payments', 'Housekeeping & Maintenance', 'Distribution', 'Finance & Accounting', 'Reports'];

const EXPECTED_OPERATION_ITEM_LABELS = [
  'Analytical Dashboard',
  'Management',
  'Front Desk',
  'Revenue',
  'Housekeeping',
  'Maintenance',
  'Availability & Quote',
  'New Reservation',
  'Walk-in Booking',
  'Booking Planner',
  'Booking List',
  'Cancelled Bookings',
  'No-show Bookings',
  'No-show Pending',
  'Check-in',
  'Room Assignment',
  'Room Move',
  'In-house Guests',
  'Departures & Checkout',
  'Payment Collection',
  'Guest Folio',
  'Post Extra Charges',
  'Charge Type Master',
  'Folio Statement',
  'Invoices',
  'Folio Adjustments',
  'Payment History',
  'Refund Due',
  'Online Payment Sessions',
  'Payment Gateway Events',
  'Payment Gateway Settings',
  'Housekeeping Dashboard',
  'Room Cleaning Tasks',
  'Room Status Board',
  'Maintenance Requests',
  'Out of Service',
  'Room Status History',
  'Linen Dashboard',
  'Linen Items',
  'Linen Locations',
  'Linen Stock',
  'Dirty Collections',
  'Laundry Outwards',
  'Laundry Inwards',
  'Linen Issues',
  'Damage & Loss',
  'Linen Reports',
  'OTA Dashboard',
  'OTA Connections',
  'OTA Mappings',
  'ARI Sync',
  'ARI Monitor',
  'ARI Matrix',
  'OTA Imports',
  'OTA Modifications',
  'Error Center',
  'Expedia Health',
  'Go-MMT Health',
  'Go-MMT Settlement',
  'Go-MMT GST',
  'Account Groups',
  'Chart of Accounts',
  'Ledger Mappings',
  'Fiscal Years / Periods',
  'Posting Rules',
  'Posting Queue',
  'Journals',
  'Receivables',
  'Cash & Bank',
  'Cashier Closing',
  'Bank Accounts',
  'Bank Reconciliation',
  'Finance Reports',
  'GST Output Register',
  'Booking Report',
  'Arrival Report',
  'Departure Report',
  'Cancellation Report',
  'No-show Report',
  'Daily Occupancy Report',
  'Invoice Report',
  'Payment Collection Report',
  'Tax Report',
  'Balance Due Report',
  'Housekeeping Task Report',
  'Maintenance Request Report',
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
    expect(menu.children?.map(group => group.sequence)).toEqual([1, 2, 3, 4, 5, 6, 7]);
  });

  it('contains exactly 30 revised items with global sequences 1 through 30', () => {
    const items = flattenMenuItems(buildMastersSetupMenu('admin'));

    expect(items).toHaveLength(30);
    expect(items.map(item => item.sequence).sort((left, right) => left - right)).toEqual(
      Array.from({ length: 30 }, (_, index) => index + 1)
    );
    expect(items.map(item => item.label)).toEqual(EXPECTED_ITEM_LABELS);
    expect(items.map(item => item.id)).toEqual(EXPECTED_ITEM_IDS);
  });

  it('uses stable unique IDs and access scopes for every menu node', () => {
    const nodes = collectNodes(buildMastersSetupMenu('admin'));
    const ids = new Set(nodes.map(node => node.id));
    const accessScopes = new Set(nodes.map(node => node.accessScope));

    expect(nodes).toHaveLength(38);
    expect(ids.size).toBe(nodes.length);
    expect(accessScopes.size).toBe(nodes.length);
    expect(nodes.every(node => Boolean(node.id && node.label && node.accessScope))).toBe(true);
  });

  it('keeps Settings items directly under the Settings menu', () => {
    const menu = buildSettingsMenu('admin');
    const items = flattenMenuItems(menu);

    expect(menu.label).toBe('Settings');
    expect(menu.id).toBe('settings');
    expect(menu.iconClass).toBe('settings');
    expect(menu.accessScope).toBe('menu.settings');
    expect(menu.children?.map(item => item.label)).toEqual(EXPECTED_SETTINGS_ITEM_LABELS);
    expect(menu.children?.every(item => item.level === 'item')).toBe(true);
    expect(items.map(item => item.label)).toEqual(EXPECTED_SETTINGS_ITEM_LABELS);
    expect(items.map(item => item.id)).toEqual(EXPECTED_SETTINGS_ITEM_IDS);
    expect(items.map(item => item.accessScope)).toEqual([
      'menu.settings.theme-master',
      'menu.settings.system-administration',
      'menu.settings.missing-translations',
    ]);
  });

  it('maps available Admin and Owner routes with their route prefixes', () => {
    const adminItems = flattenMenuItems(buildMastersSetupMenu('admin'));
    const ownerItems = flattenMenuItems(buildMastersSetupMenu('owner'));

    expect(adminItems.find(item => item.id === 'hotels-properties')?.route).toBe('/admin/property/hotels');
    expect(ownerItems.find(item => item.id === 'hotels-properties')?.route).toBe('/owner/property/hotels');
    expect(adminItems.find(item => item.id === 'hotel-settings')?.route).toBe(
      '/admin/property/hotels/operational-settings'
    );
    expect(adminItems.find(item => item.id === 'booking-policy-settings')?.route).toBe(
      '/admin/property/hotels/booking-policy-settings'
    );
    expect(ownerItems.find(item => item.id === 'buildings-wings')?.route).toBe(
      '/owner/property/hotels/view-buildings'
    );
    expect(adminItems.find(item => item.id === 'floors')?.route).toBe('/admin/property/hotels/floors');
    expect(ownerItems.find(item => item.id === 'rooms')?.route).toBe('/owner/property/rooms/rooms');
    expect(adminItems.find(item => item.id === 'amenity-categories')?.route).toBe(
      '/admin/amenities-master/categories'
    );
    expect(ownerItems.find(item => item.id === 'room-amenities')?.route).toBe(
      '/owner/amenities-master/room-amenities'
    );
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
    const adminItems = flattenMenuItems(buildCommunicationMenu('admin'));
    const ownerItems = flattenMenuItems(buildCommunicationMenu('owner'));

    expect(buildCommunicationMenu('admin').label).toBe('Communication');
    expect(adminItems.map(item => item.label)).toEqual(EXPECTED_COMMUNICATION_ITEM_LABELS);
    expect(adminItems.map(item => item.id)).toEqual(EXPECTED_COMMUNICATION_ITEM_IDS);
    expect(adminItems.find(item => item.id === 'communication-dashboard')?.route).toBe(
      '/admin/property/communication/dashboard'
    );
    expect(adminItems.find(item => item.id === 'notification-templates')?.route).toBe(
      '/admin/property/communication/templates'
    );
    expect(adminItems.find(item => item.id === 'notification-reminders')?.route).toBe(
      '/admin/property/communication/reminders'
    );
    expect(adminItems.find(item => item.id === 'in-app-notifications')?.route).toBe(
      '/admin/property/communication/in-app-notifications'
    );
    expect(ownerItems.find(item => item.id === 'notification-templates')?.route).toBe(
      '/owner/property/communication/templates'
    );
    expect(ownerItems.find(item => item.id === 'notification-queue')?.route).toBe(
      '/owner/property/communication/queue'
    );
    expect(ownerItems.find(item => item.id === 'notification-logs')?.route).toBe(
      '/owner/property/communication/logs'
    );
  });

  it('maps the available Settings routes after Theme Master is implemented', () => {
    const adminItems = flattenMenuItems(buildSettingsMenu('admin'));
    const ownerItems = flattenMenuItems(buildSettingsMenu('owner'));

    expect(adminItems.find(item => item.id === 'theme-master')?.route).toBe('/admin/property/theme-master/themes');
    expect(ownerItems.find(item => item.id === 'theme-master')?.route).toBe('/owner/property/theme-master/themes');
    expect(adminItems.find(item => item.id === 'system-administration')?.route).toBe('/admin/system-administration');
    expect(adminItems.find(item => item.id === 'missing-translations')?.route).toBe('/admin/localization/missing-translations');
  });

  it('finds the active item and group from direct routes', () => {
    const menu = buildMastersSetupMenu('admin');

    expect(findActiveMenuItem(menu, '/admin/property/rooms/room-types')?.id).toBe('room-types');
    expect(findActiveMenuGroup(menu, '/admin/property/rooms/room-types')?.id).toBe('room-setup');
    expect(findActiveMenuItem(menu, '/admin/amenities-master/amenities')?.id).toBe('amenities');
    expect(findActiveMenuGroup(menu, '/admin/amenities-master/amenities')?.id).toBe('amenities-master');
    expect(findActiveMenuItem(menu, '/admin/property/source-channels/booking-sources')?.id).toBe('booking-sources');
    expect(findActiveMenuGroup(menu, '/admin/property/source-channels/booking-sources')?.id).toBe('source-channels');
    expect(findActiveMenuItem(menu, '/admin/property/billing-promotions/payment-methods')?.id).toBe('payment-methods');
    expect(findActiveMenuGroup(menu, '/admin/property/billing-promotions/payment-methods')?.id).toBe('billing-promotions');
    expect(findActiveMenuItem(menu, '/admin/property/theme-master/themes')).toBeUndefined();
    expect(findActiveMenuGroup(menu, '/admin/property/theme-master/themes')).toBeUndefined();
  });

  it('finds the active Settings item from direct routes', () => {
    const menu = buildSettingsMenu('admin');

    expect(findActiveMenuItem(menu, '/admin/property/theme-master/themes')?.id).toBe('theme-master');
    expect(findActiveMenuItem(menu, '/admin/localization/missing-translations')?.id).toBe('missing-translations');
    expect(findActiveMenuGroup(menu, '/admin/property/theme-master/themes')).toBeUndefined();
  });

  it('finds active Communication items from direct routes', () => {
    const menu = buildCommunicationMenu('admin');

    expect(findActiveMenuItem(menu, '/admin/property/communication/templates')?.id).toBe('notification-templates');
    expect(findActiveMenuItem(menu, '/admin/property/communication/queue')?.id).toBe('notification-queue');
    expect(findActiveMenuItem(menu, '/admin/property/communication/logs')?.id).toBe('notification-logs');
    expect(findActiveMenuGroup(menu, '/admin/property/communication/templates')).toBeUndefined();
  });

  it('uses separate active routes for hotel settings and booking policy settings', () => {
    const menu = buildMastersSetupMenu('admin');
    const hotelSettings = flattenMenuItems(menu).find(item => item.id === 'hotel-settings')!;
    const bookingPolicySettings = flattenMenuItems(menu).find(item => item.id === 'booking-policy-settings')!;

    expect(isMenuItemActive(hotelSettings, '/admin/property/hotels/operational-settings')).toBe(true);
    expect(isMenuItemActive(hotelSettings, '/admin/property/hotels/booking-policy-settings')).toBe(false);
    expect(isMenuItemActive(bookingPolicySettings, '/admin/property/hotels/booking-policy-settings')).toBe(true);
    expect(findActiveMenuItem(menu, '/admin/property/hotels/booking-policy-settings')?.id).toBe('booking-policy-settings');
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
      'holiday-season-calendar',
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
    expect(items).toHaveLength(EXPECTED_OPERATION_ITEM_LABELS.length);
    expect(items.map(item => item.label)).toEqual(EXPECTED_OPERATION_ITEM_LABELS);
  });

  it('maps Admin operation submenu items to distinct Admin routes', () => {
    const items = buildAdminOperationMenus().flatMap(menu => flattenMenuItems(menu));

    expect(items.find(item => item.id === 'front-office-new-reservation')?.route).toBe(
      '/admin/front-office-new-reservation'
    );
    expect(items.find(item => item.id === 'dashboard-analytical')?.route).toBe('/admin/dashboard');
    expect(items.find(item => item.id === 'front-office-availability-search')?.route).toBe(
      '/admin/availability-search'
    );
    expect(items.some(item => item.id === 'front-office-booking-quote-price-calculation')).toBe(false);
    expect(items.find(item => item.id === 'front-office-room-move')?.route).toBe('/admin/front-office/room-move');
    expect(items.find(item => item.id === 'front-office-departures')?.route).toBe(
      '/admin/front-office/departures'
    );
    expect(items.some(item => item.id === 'front-office-checkout')).toBe(false);
    expect(items.find(item => item.id === 'billing-guest-folio')?.route).toBe('/admin/billing/folios');
    expect(items.find(item => item.id === 'billing-invoices')?.route).toBe('/admin/billing/invoices');
    expect(items.find(item => item.id === 'billing-payment-history')?.route).toBe('/admin/billing/history');
    expect(items.find(item => item.id === 'housekeeping-room-cleaning-tasks')?.route).toBe(
      '/admin/housekeeping-maintenance/tasks'
    );
    expect(items.find(item => item.id === 'housekeeping-maintenance-requests')?.route).toBe(
      '/admin/housekeeping-maintenance/maintenance-requests'
    );
    expect(items.find(item => item.id === 'reports-tax-report')?.route).toBe('/admin/reports/tax-report');
  });

  it('finds active items from single-level Admin operation menus', () => {
    const reportsMenu = buildAdminOperationMenus().find(menu => menu.id === 'reports')!;

    expect(findActiveMenuItem(reportsMenu, '/admin/reports/tax-report')?.id).toBe('reports-tax-report');
    expect(findActiveMenuGroup(reportsMenu, '/admin/reports/tax-report')).toBeUndefined();
  });
});
