import { Component } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserMenu } from '../../../core/models/auth.model';
import { ThemeMasterService } from '../../../core/services/theme-master.service';
import { UserSettingsService } from '../../../core/services/user-settings.service';
import {
  buildAdminOperationMenus,
  buildCommunicationMenu,
  buildMastersSetupMenu,
} from '../../navigation/masters-setup-menu.config';
import { ShellTabStripService } from '../../components/shell-tab-strip.service';
import type { MenuNode } from '../../navigation/masters-setup-menu.config';
import { AdminLayoutComponent } from './admin-layout.component';

const REVISED_GROUP_LABELS = [
  'Property Setup',
  'Room Setup',
  'Amenities Master',
  'Rate & Inventory',
  'Guest & Customer',
  'Source & Channels',
  'Billing & Promotions',
];

const REVISED_ITEM_LABELS = [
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

const OPERATION_MENU_LABELS = ['Dashboard', 'Front Office', 'Billing & Payments', 'Finance & Accounting', 'Housekeeping & Maintenance', 'Reports'];

const OPERATION_ITEM_LABELS = [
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

@Component({
  standalone: true,
  template: '',
})
class TestRouteComponent {}

const menuCode = (prefix: 'ADMIN' | 'OWNER', id: string) => `${prefix}_${id.toUpperCase().replace(/-/g, '_')}`;

function toUserMenu(prefix: 'ADMIN' | 'OWNER', node: MenuNode, sequence = node.sequence): UserMenu {
  return createUserMenu({
    menuCode: menuCode(prefix, node.id),
    menuName: node.label,
    routePath: node.route ?? null,
    icon: node.iconClass ?? null,
    displayOrder: sequence,
    children: node.children?.map(child => toUserMenu(prefix, child)) ?? [],
  });
}

function createUserMenu(input: {
  menuCode: string;
  menuName: string;
  routePath?: string | null;
  icon?: string | null;
  displayOrder: number;
  children?: UserMenu[];
}): UserMenu {
  return {
    menuId: input.menuCode,
    menuCode: input.menuCode,
    menuName: input.menuName,
    routePath: input.routePath ?? null,
    icon: input.icon ?? null,
    displayOrder: input.displayOrder,
    canView: true,
    canAdd: true,
    canEdit: true,
    canDelete: true,
    canApprove: true,
    canExport: true,
    children: input.children ?? [],
  };
}

function adminMenusFixture(): UserMenu[] {
  const operationOrder: Record<string, number> = {
    dashboards: 5,
    'front-office': 6,
    'billing-payments': 7,
    housekeeping: 8,
    reports: 9,
  };

  return [
    createUserMenu({ menuCode: 'ADMIN_HOME', menuName: 'Home', routePath: '/admin/dashboard', icon: 'home', displayOrder: 1 }),
    createUserMenu({
      menuCode: 'USER_SECURITY',
      menuName: 'User & Security',
      icon: 'security',
      displayOrder: 2,
      children: [
        createUserMenu({ menuCode: 'SECURITY_USERS', menuName: 'Users', routePath: '/admin/identity-access', icon: 'submenu-security-users', displayOrder: 10 }),
        createUserMenu({ menuCode: 'SECURITY_ROLES', menuName: 'Roles', routePath: '/admin/identity-access', icon: 'submenu-security-roles', displayOrder: 20 }),
      ],
    }),
    createUserMenu({
      menuCode: 'ADMIN_SYSTEM_ADMINISTRATION',
      menuName: 'System Administration',
      icon: 'settings',
      displayOrder: 3,
      children: [
        createUserMenu({ menuCode: 'ADMIN_BACKGROUND_JOBS', menuName: 'Background Jobs', routePath: '/admin/system-administration/background-jobs', icon: 'submenu-background-jobs', displayOrder: 10 }),
        createUserMenu({ menuCode: 'ADMIN_AUDIT_LOGS', menuName: 'Audit Logs', routePath: '/admin/system-administration/audit-logs', icon: 'submenu-audit-logs', displayOrder: 20 }),
      ],
    }),
    toUserMenu('ADMIN', buildMastersSetupMenu('admin'), 4),
    ...buildAdminOperationMenus().map(menu => toUserMenu('ADMIN', menu, operationOrder[menu.id] ?? menu.sequence)),
    toUserMenu('ADMIN', buildCommunicationMenu('admin'), 10),
    createUserMenu({
      menuCode: 'ADMIN_SETTINGS',
      menuName: 'Settings',
      icon: 'settings',
      displayOrder: 11,
      children: [
        createUserMenu({ menuCode: 'ADMIN_THEME_MASTER', menuName: 'Theme Master', routePath: '/admin/property/theme-master/themes', icon: 'submenu-theme-master', displayOrder: 1 }),
      ],
    }),
    createUserMenu({ menuCode: 'ADMIN_HELP', menuName: 'Help', routePath: '/admin/dashboard', icon: 'help', displayOrder: 12 }),
  ];
}

function frontDeskMenusFixture(): UserMenu[] {
  return [
    createUserMenu({ menuCode: 'ADMIN_HOME', menuName: 'Home', routePath: '/admin/dashboard', icon: 'home', displayOrder: 1 }),
    createUserMenu({
      menuCode: 'ADMIN_DASHBOARDS',
      menuName: 'Dashboard',
      icon: 'dashboard',
      displayOrder: 5,
      children: [
        createUserMenu({ menuCode: 'ADMIN_DASHBOARD_FRONT_DESK', menuName: 'Front Desk', routePath: '/admin/dashboards/front-desk', icon: 'submenu-dashboard-front-desk', displayOrder: 3 }),
      ],
    }),
    createUserMenu({
      menuCode: 'ADMIN_FRONT_OFFICE',
      menuName: 'Front Office',
      icon: 'accounts',
      displayOrder: 6,
      children: [
        createUserMenu({ menuCode: 'ADMIN_FRONT_OFFICE_AVAILABILITY_SEARCH', menuName: 'Availability & Quote', routePath: '/admin/availability-search', icon: 'submenu-front-office-availability-search', displayOrder: 1 }),
        createUserMenu({ menuCode: 'ADMIN_FRONT_OFFICE_BOOKING_LIST', menuName: 'Booking List', routePath: '/admin/front-office/bookings', icon: 'submenu-front-office-booking-list', displayOrder: 6 }),
      ],
    }),
    createUserMenu({ menuCode: 'ADMIN_HELP', menuName: 'Help', routePath: '/admin/dashboard', icon: 'help', displayOrder: 12 }),
  ];
}

describe('AdminLayoutComponent', () => {
  let themeMasterService: { getCurrentTheme: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    themeMasterService = { getCurrentTheme: vi.fn(() => of({})) };
    await TestBed.configureTestingModule({
      imports: [AdminLayoutComponent],
      providers: [
        provideRouter([
          { path: 'admin/dashboard', component: TestRouteComponent },
          { path: 'admin/property/hotels', component: TestRouteComponent },
          { path: 'admin/property/hotels/operational-settings', component: TestRouteComponent },
          { path: 'admin/property/hotels/booking-policy-settings', component: TestRouteComponent },
          { path: 'admin/property/rooms/room-types', component: TestRouteComponent },
          { path: 'admin/amenities-master/categories', component: TestRouteComponent },
          { path: 'admin/amenities-master/amenities', component: TestRouteComponent },
          { path: 'admin/property/rate-inventory/meal-plans', component: TestRouteComponent },
          { path: 'admin/property/source-channels/booking-sources', component: TestRouteComponent },
          { path: 'admin/property/source-channels/travel-agents-ota', component: TestRouteComponent },
          { path: 'admin/property/billing-promotions/payment-methods', component: TestRouteComponent },
          { path: 'admin/property/billing-promotions/promo-codes-discounts', component: TestRouteComponent },
          { path: 'admin/property/communication/dashboard', component: TestRouteComponent },
          { path: 'admin/property/communication/templates', component: TestRouteComponent },
          { path: 'admin/property/communication/reminders', component: TestRouteComponent },
          { path: 'admin/property/communication/in-app-notifications', component: TestRouteComponent },
          { path: 'admin/property/communication/queue', component: TestRouteComponent },
          { path: 'admin/property/communication/logs', component: TestRouteComponent },
          { path: 'admin/property/communication/manual-send', component: TestRouteComponent },
          { path: 'admin/property/communication/provider-settings', component: TestRouteComponent },
          { path: 'admin/property/communication/rules', component: TestRouteComponent },
          { path: 'admin/property/theme-master/themes', component: TestRouteComponent },
          { path: 'admin/user-settings', component: TestRouteComponent },
          { path: 'admin/help', component: TestRouteComponent },
          { path: 'admin/front-office/room-move', component: TestRouteComponent },
          { path: 'admin/front-office/bookings', component: TestRouteComponent },
          { path: 'admin/front-office-booking-quote-price-calculation', component: TestRouteComponent },
          { path: 'admin/front-office-new-reservation', component: TestRouteComponent },
          { path: 'admin/billing/history', component: TestRouteComponent },
          { path: 'admin/housekeeping-maintenance/tasks', component: TestRouteComponent },
          { path: 'admin/housekeeping-maintenance/maintenance-requests', component: TestRouteComponent },
          { path: 'admin/reports/tax-report', component: TestRouteComponent },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            currentUser: () => ({
              userId: 'admin-user',
              email: 'admin@example.com',
              name: 'Admin User',
              role: 'Admin',
              roles: ['Admin'],
              roleCodes: ['SUPER_ADMIN'],
              userType: 'SuperAdmin',
              permissions: [
                'report.booking.view',
                'report.occupancy.view',
                'report.revenue.view',
                'report.payment.view',
                'report.tax.view',
                'report.housekeeping.view',
                'user.view',
              ],
              hotels: [
                { hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', isPrimaryHotel: true, canAccessHotel: true },
              ],
              selectedHotelId: 'hotel-1',
              menus: adminMenusFixture(),
              accessToken: 'token',
            }),
            hasAnyPermission: () => true,
            isAuthenticated: () => false,
            isCustomer: () => false,
            accessToken: () => 'token',
            logout: vi.fn(() => of(null)),
          },
        },
        {
          provide: UserSettingsService,
          useValue: {
            getPreferences: vi.fn(() => of({
              languageCode: 'en-IN',
              dateFormat: 'dd-MM-yyyy',
              timeFormat: '12-hour',
              theme: 'System',
              defaultLandingPage: null,
              rowsPerPage: 20,
              defaultHotelIds: [],
              hotelOptions: [],
              landingPageOptions: [],
              rowVersion: 'rv-preferences',
            })),
          },
        },
        { provide: ThemeMasterService, useValue: themeMasterService },
      ],
    }).compileComponents();
  });

  it('does not render the top logo header', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.mainHeader')).toBeNull();
  }, 10000);

  it('uses the PMS shell classes on the Admin layout surface', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const shell = fixture.nativeElement.querySelector('.hotel-erp-page') as HTMLElement;
    const topbar = fixture.nativeElement.querySelector('.blueHeading-bg') as HTMLElement;
    const main = fixture.nativeElement.querySelector('.mainTable-container') as HTMLElement;

    expect(shell.classList).toContain('pms-page');
    expect(shell.classList).toContain('pms-shell');
    expect(topbar.classList).toContain('pms-shell-topbar');
    expect(main.classList).toContain('pms-shell-main');
  });

  it('shows the signed-in hotel in the top header band', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const hotelName = fixture.nativeElement.querySelector('.pms-topbar-hotel-name') as HTMLElement;

    expect(hotelName).not.toBeNull();
    expect(hotelName.textContent?.trim()).toBe('Sai Dwarka Ashirwad');
  });

  it('falls back to the default hotel for super admins when no selected hotel is set', () => {
    TestBed.overrideProvider(AuthService, {
      useValue: {
        currentUser: () => ({
          userId: 'admin-user',
          email: 'admin@example.com',
          name: 'Admin User',
          role: 'Admin',
          roles: ['Admin'],
          roleCodes: ['SUPER_ADMIN'],
          userType: 'SuperAdmin',
          permissions: ['booking.view'],
          hotels: [
            { hotelId: 'hotel-9', hotelName: 'Atithi Central', isPrimaryHotel: true, canAccessHotel: false },
            { hotelId: 'hotel-3', hotelName: 'Lake View Residency', isPrimaryHotel: false, canAccessHotel: false },
          ],
          menus: adminMenusFixture(),
          accessToken: 'token',
        }),
        hasAnyPermission: () => true,
        isAuthenticated: () => false,
        isCustomer: () => false,
        accessToken: () => 'token',
        logout: vi.fn(() => of(null)),
      },
    });

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const hotelName = fixture.nativeElement.querySelector('.pms-topbar-hotel-name') as HTMLElement;

    expect(hotelName).not.toBeNull();
    expect(hotelName.textContent?.trim()).toBe('Atithi Central');
  });

  it('prefers the selected hotel name when the selected hotel is outside the session hotel list', () => {
    TestBed.overrideProvider(AuthService, {
      useValue: {
        currentUser: () => ({
          userId: 'admin-user',
          email: 'admin@example.com',
          name: 'Admin User',
          role: 'Admin',
          roles: ['Admin'],
          roleCodes: ['SUPER_ADMIN'],
          userType: 'SuperAdmin',
          permissions: ['booking.view'],
          selectedHotelId: 'hotel-99',
          selectedHotelName: 'Skyline Crown Suites',
          hotels: [
            { hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', isPrimaryHotel: true, canAccessHotel: true },
          ],
          menus: adminMenusFixture(),
          accessToken: 'token',
        }),
        hasAnyPermission: () => true,
        isAuthenticated: () => false,
        isCustomer: () => false,
        accessToken: () => 'token',
        logout: vi.fn(() => of(null)),
      },
    });

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const hotelName = fixture.nativeElement.querySelector('.pms-topbar-hotel-name') as HTMLElement;

    expect(hotelName).not.toBeNull();
    expect(hotelName.textContent?.trim()).toBe('Skyline Crown Suites');
  });

  it('opens the booking list from the Front Office shell tab', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/front-office/bookings');
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const frontOfficeTab = fixture.nativeElement.querySelector('.pms-shell-tab') as HTMLButtonElement;
    expect(frontOfficeTab).not.toBeNull();
    expect(frontOfficeTab.textContent?.trim()).toBe('Front Office');
    expect(frontOfficeTab.getAttribute('aria-label')).toBe('Open module: Front Office');

    frontOfficeTab.click();
    await fixture.whenStable();

    expect(router.url).toBe('/admin/front-office/bookings');
  });

  it('uses Communication as the primary shell tab on communication routes', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/property/communication/dashboard');
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const primaryShellTab = fixture.nativeElement.querySelector('.pms-shell-tab-strip .pms-shell-tab') as HTMLButtonElement;

    expect(primaryShellTab.textContent?.trim()).toBe('Communication');
    expect(primaryShellTab.getAttribute('aria-label')).toBe('Open module: Communication');
  });

  it('uses User Settings as the primary shell tab on user settings routes', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/user-settings');
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const primaryShellTab = fixture.nativeElement.querySelector('.pms-shell-tab-strip .pms-shell-tab') as HTMLButtonElement;

    expect(primaryShellTab.textContent?.trim()).toBe('User Settings');
    expect(primaryShellTab.getAttribute('aria-label')).toBe('Open module: User Settings');
  });

  it('uses divider-only shell chrome on dashboard routes', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/dashboard');
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const shell = fixture.nativeElement.querySelector('.hotel-erp-page') as HTMLElement;
    const tabStrip = fixture.nativeElement.querySelector('.pms-shell-tab-strip') as HTMLElement;

    expect(shell.classList).toContain('dashboard-shell-divider-only');
    expect(tabStrip).toBeNull();
  });

  it('shows New Reservation as the active shell context tab and deselects Front Office', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    shellTabStrip.setTabs([
      {
        id: 'new-reservation-shell-tab',
        label: 'New Reservation',
        active: true,
        select: () => undefined,
      },
    ]);

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const frontOfficeTab = fixture.nativeElement.querySelector('.pms-shell-tab') as HTMLButtonElement;
    const contextTab = fixture.nativeElement.querySelector('.pms-shell-context-tab') as HTMLButtonElement;

    expect(frontOfficeTab.classList.contains('active')).toBe(false);
    expect(contextTab).not.toBeNull();
    expect(contextTab.textContent?.trim()).toBe('New Reservation');
    expect(contextTab.classList.contains('active')).toBe(true);
  });

  it('renders Masters / Setup and the revised submenu groups', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Masters / Setup');
    for (const label of REVISED_GROUP_LABELS) {
      expect(text).toContain(label);
    }
  });

  it('renders all 30 revised master form items', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    const itemNodes = fixture.nativeElement.querySelectorAll('[data-access-scope*="menu.masters-setup."]');

    expect(itemNodes.length).toBe(30);
    for (const label of REVISED_ITEM_LABELS) {
      expect(text).toContain(label);
    }
  });

  it('renders the requested Admin operation menus and submenus', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    const itemNodes = fixture.nativeElement.querySelectorAll(
      '[data-access-scope^="menu.dashboards."], [data-access-scope^="menu.front-office."], [data-access-scope^="menu.billing-payments."], [data-access-scope^="menu.housekeeping."], [data-access-scope^="menu.reports."]'
    );

    expect(itemNodes.length).toBeGreaterThanOrEqual(OPERATION_ITEM_LABELS.length);
    expect(fixture.nativeElement.querySelector('[data-access-scope="menu.front-office.front-office-room-move"]')).not.toBeNull();
    for (const label of [...OPERATION_MENU_LABELS, ...OPERATION_ITEM_LABELS]) {
      expect(text).toContain(label);
    }
  });

  it('hides management, revenue, reports, and security menus for generic staff', () => {
    TestBed.overrideProvider(AuthService, {
      useValue: {
        currentUser: () => ({
          userId: 'staff-user',
          email: 'staff@AtithiSuite_V1.com',
          name: 'Staff User',
          role: 'Admin',
          roles: ['Staff'],
          roleCodes: ['STAFF'],
          userType: 'Staff',
          permissions: ['booking.view', 'checkin.view', 'checkout.view', 'payment.view', 'room.view'],
          hotels: [],
          menus: frontDeskMenusFixture(),
          accessToken: 'token',
          }),
          hasAnyPermission: (permissions: string | readonly string[]) => {
            const values = Array.isArray(permissions) ? permissions : [permissions];
            const granted = ['booking.view', 'checkin.view', 'checkout.view', 'payment.view', 'room.view'];
            return values.some(permission => granted.includes(permission));
          },
          isAuthenticated: () => false,
          isCustomer: () => false,
          accessToken: () => 'token',
          logout: vi.fn(() => of(null)),
        },
      });

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;

    expect(text).not.toContain('Management');
    expect(text).not.toContain('Revenue');
    expect(text).not.toContain('Reports');
    expect(text).not.toContain('User & Security');
    expect(text).toContain('Front Desk');
  });

  it('links requested Admin operation submenu items to distinct routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const newReservation = fixture.nativeElement.querySelector(
      '[data-menu-id="front-office-new-reservation"]'
    ) as HTMLAnchorElement;
    const bookingQuote = fixture.nativeElement.querySelector(
      '[data-menu-id="front-office-booking-quote-price-calculation"]'
    ) as HTMLAnchorElement | null;
    const roomMove = fixture.nativeElement.querySelector('[data-menu-id="front-office-room-move"]') as HTMLAnchorElement;
    const departures = fixture.nativeElement.querySelector('[data-menu-id="front-office-departures"]') as HTMLAnchorElement;
    const checkout = fixture.nativeElement.querySelector('[data-menu-id="front-office-checkout"]') as HTMLAnchorElement | null;
    const invoices = fixture.nativeElement.querySelector('[data-menu-id="billing-invoices"]') as HTMLAnchorElement;
    const paymentHistory = fixture.nativeElement.querySelector('[data-menu-id="billing-payment-history"]') as HTMLAnchorElement;
    const cleaningTasks = fixture.nativeElement.querySelector(
      '[data-menu-id="housekeeping-room-cleaning-tasks"]'
    ) as HTMLAnchorElement;
    const maintenanceRequests = fixture.nativeElement.querySelector(
      '[data-menu-id="housekeeping-maintenance-requests"]'
    ) as HTMLAnchorElement;
    const taxReport = fixture.nativeElement.querySelector('[data-menu-id="reports-tax-report"]') as HTMLAnchorElement;

    expect(newReservation.getAttribute('href')).toBe('/admin/front-office-new-reservation');
    expect(bookingQuote).toBeNull();
    expect(roomMove.getAttribute('href')).toBe('/admin/front-office/room-move');
    expect(departures.getAttribute('href')).toBe('/admin/front-office/departures');
    expect(checkout).toBeNull();
    expect(invoices.getAttribute('href')).toBe('/admin/billing/invoices');
    expect(paymentHistory.getAttribute('href')).toBe('/admin/billing/history');
    expect(cleaningTasks.getAttribute('href')).toBe('/admin/housekeeping-maintenance/tasks');
    expect(maintenanceRequests.getAttribute('href')).toBe('/admin/housekeeping-maintenance/maintenance-requests');
    expect(taxReport.getAttribute('href')).toBe('/admin/reports/tax-report');
  });

  it('links available Admin master items to existing routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const hotel = fixture.nativeElement.querySelector('[data-menu-id="hotels-properties"]') as HTMLAnchorElement;
    const settings = fixture.nativeElement.querySelector('[data-menu-id="hotel-settings"]') as HTMLAnchorElement;
    const building = fixture.nativeElement.querySelector('[data-menu-id="buildings-wings"]') as HTMLAnchorElement;
    const floor = fixture.nativeElement.querySelector('[data-menu-id="floors"]') as HTMLAnchorElement;
    const roomType = fixture.nativeElement.querySelector('[data-menu-id="room-types"]') as HTMLAnchorElement;
    const amenityCategories = fixture.nativeElement.querySelector('[data-menu-id="amenity-categories"]') as HTMLAnchorElement;

    expect(hotel.getAttribute('href')).toBe('/admin/property/hotels');
    expect(settings.getAttribute('href')).toBe('/admin/property/hotels/operational-settings');
    expect(building.getAttribute('href')).toBe('/admin/property/hotels/view-buildings');
    expect(floor.getAttribute('href')).toBe('/admin/property/hotels/floors');
    expect(roomType.getAttribute('href')).toBe('/admin/property/rooms/room-types');
    expect(amenityCategories.getAttribute('href')).toBe('/admin/amenities-master/categories');
  });

  it('renders the top-level Settings menu after Reports', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const settings = fixture.nativeElement.querySelector('[data-menu-id="settings"]') as HTMLAnchorElement;
    const home = fixture.nativeElement.querySelector('[data-menu-id="home"]') as HTMLAnchorElement;
    const analyticalDashboard = fixture.nativeElement.querySelector('[data-menu-id="dashboard-analytical"]') as HTMLAnchorElement;
    const menuText = Array.from(fixture.nativeElement.querySelectorAll('.left-menu-list.is-root > li > .left-menu-link.level-1'))
      .map(item => (item as HTMLElement).textContent?.trim());

    expect(settings.textContent?.trim()).toBe('Settings');
    expect(home.getAttribute('href')).toBe('/admin/dashboard');
    expect(analyticalDashboard.getAttribute('href')).toBe('/admin/dashboard');
    expect(menuText).toEqual([
      'Home',
      'User & Security',
      'System Administration',
      'Masters / Setup',
      'Dashboard',
      'Distribution',
      'Front Office',
      'Billing & Payments',
      'Finance & Accounting',
      'Housekeeping & Maintenance',
      'Reports',
      'Communication',
      'Settings',
      'Help',
    ]);
  });

  it('links implemented Rate & Inventory items to available Admin routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const mealPlans = fixture.nativeElement.querySelector('[data-menu-id="meal-plans"]') as HTMLAnchorElement;
    const rateCalendar = fixture.nativeElement.querySelector('[data-menu-id="room-rate-calendar"]') as HTMLAnchorElement;

    expect(mealPlans.getAttribute('href')).toBe('/admin/property/rate-inventory/meal-plans');
    expect(rateCalendar.getAttribute('href')).toBe('/admin/property/rate-inventory/room-rate-calendar');
  });

  it('links implemented Billing & Promotions items to available Admin routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const paymentMethods = fixture.nativeElement.querySelector('[data-menu-id="payment-methods"]') as HTMLAnchorElement;
    const promoCodes = fixture.nativeElement.querySelector('[data-menu-id="promo-codes-discounts"]') as HTMLAnchorElement;

    expect(paymentMethods.getAttribute('href')).toBe('/admin/property/billing-promotions/payment-methods');
    expect(promoCodes.getAttribute('href')).toBe('/admin/property/billing-promotions/promo-codes-discounts');
  });

  it('links implemented Guest & Customer items to available Admin routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const customerTypes = fixture.nativeElement.querySelector('[data-menu-id="customer-types"]') as HTMLAnchorElement;
    const corporateCustomers = fixture.nativeElement.querySelector('[data-menu-id="corporate-customers"]') as HTMLAnchorElement;

    expect(customerTypes.getAttribute('href')).toBe('/admin/property/guest-customer/customer-types');
    expect(corporateCustomers.getAttribute('href')).toBe('/admin/property/guest-customer/corporate-customers');
  });

  it('links implemented Source & Channels items to available Admin routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const bookingSources = fixture.nativeElement.querySelector('[data-menu-id="booking-sources"]') as HTMLAnchorElement;
    const travelAgents = fixture.nativeElement.querySelector('[data-menu-id="travel-agents-ota"]') as HTMLAnchorElement;

    expect(bookingSources.getAttribute('href')).toBe('/admin/property/source-channels/booking-sources');
    expect(travelAgents.getAttribute('href')).toBe('/admin/property/source-channels/travel-agents-ota');
  });

  it('links implemented Communication items to available Admin routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const dashboard = fixture.nativeElement.querySelector('[data-menu-id="communication-dashboard"]') as HTMLAnchorElement;
    const notificationTemplates = fixture.nativeElement.querySelector('[data-menu-id="notification-templates"]') as HTMLAnchorElement;
    const reminders = fixture.nativeElement.querySelector('[data-menu-id="notification-reminders"]') as HTMLAnchorElement;
    const inApp = fixture.nativeElement.querySelector('[data-menu-id="in-app-notifications"]') as HTMLAnchorElement;
    const notificationQueue = fixture.nativeElement.querySelector('[data-menu-id="notification-queue"]') as HTMLAnchorElement;
    const notificationLogs = fixture.nativeElement.querySelector('[data-menu-id="notification-logs"]') as HTMLAnchorElement;
    const manualSend = fixture.nativeElement.querySelector('[data-menu-id="manual-send"]') as HTMLAnchorElement;
    const providerSettings = fixture.nativeElement.querySelector('[data-menu-id="provider-settings"]') as HTMLAnchorElement;
    const rules = fixture.nativeElement.querySelector('[data-menu-id="notification-rules"]') as HTMLAnchorElement;
    const communication = fixture.nativeElement.querySelector('[data-menu-id="communication"]') as HTMLAnchorElement;

    expect(communication.textContent?.trim()).toBe('Communication');
    expect(dashboard.getAttribute('href')).toBe('/admin/property/communication/dashboard');
    expect(notificationTemplates.getAttribute('href')).toBe('/admin/property/communication/templates');
    expect(reminders.getAttribute('href')).toBe('/admin/property/communication/reminders');
    expect(inApp.getAttribute('href')).toBe('/admin/property/communication/in-app-notifications');
    expect(notificationQueue.getAttribute('href')).toBe('/admin/property/communication/queue');
    expect(notificationLogs.getAttribute('href')).toBe('/admin/property/communication/logs');
    expect(manualSend.getAttribute('href')).toBe('/admin/property/communication/manual-send');
    expect(providerSettings.getAttribute('href')).toBe('/admin/property/communication/provider-settings');
    expect(rules.getAttribute('href')).toBe('/admin/property/communication/rules');
  });

  it('links implemented Settings items to available Admin routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const themeMaster = fixture.nativeElement.querySelector('[data-menu-id="theme-master"]') as HTMLAnchorElement;

    expect(themeMaster.getAttribute('href')).toBe('/admin/property/theme-master/themes');
    expect(themeMaster.getAttribute('data-access-scope')).toBe('menu.settings.theme-master');
  });

  it('does not eagerly load theme data when the Admin shell initializes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    expect(themeMasterService.getCurrentTheme).not.toHaveBeenCalled();
  });

  it('opens the gear menu and navigates to Admin User Settings from it', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const gear = fixture.nativeElement.querySelector('.setting-btn') as HTMLButtonElement;
    gear.click();
    fixture.detectChanges();

    const menu = fixture.nativeElement.querySelector('.account-menu-panel') as HTMLElement;
    const userSettings = fixture.nativeElement.querySelector('.account-menu-item.user-settings') as HTMLButtonElement;

    expect(menu).not.toBeNull();
    expect(menu.textContent).toContain('User Settings');
    expect(menu.textContent).toContain('Logout');

    userSettings.click();
    await fixture.whenStable();

    expect(router.url).toBe('/admin/user-settings');
    expect(fixture.componentInstance.accountMenuOpen()).toBe(false);
  });

  it('navigates to the Admin Help Center from the top header help button', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const help = fixture.nativeElement.querySelector('.help-btn') as HTMLButtonElement;

    expect(help).not.toBeNull();
    expect(help.getAttribute('aria-label')).toBe('Help Center');

    help.click();
    await fixture.whenStable();

    expect(router.url).toBe('/admin/help');
    expect(fixture.componentInstance.accountMenuOpen()).toBe(false);
  });

  it('asks for confirmation before logging out from the Admin gear menu', () => {
    const auth = TestBed.inject(AuthService);
    const logoutSpy = vi.spyOn(auth, 'logout');
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const gear = fixture.nativeElement.querySelector('.setting-btn') as HTMLButtonElement;
    gear.click();
    fixture.detectChanges();

    const logout = fixture.nativeElement.querySelector('.account-menu-item.logout') as HTMLButtonElement;
    logout.click();

    expect(confirmSpy).toHaveBeenCalledWith('Are you sure you want to logout?');
    expect(logoutSpy).toHaveBeenCalledTimes(1);
    expect(fixture.componentInstance.accountMenuOpen()).toBe(false);

    confirmSpy.mockRestore();
    logoutSpy.mockRestore();
  });

  it('keeps the Admin session active when logout confirmation is cancelled', () => {
    const auth = TestBed.inject(AuthService);
    const logoutSpy = vi.spyOn(auth, 'logout');
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    fixture.componentInstance.logout();

    expect(confirmSpy).toHaveBeenCalledWith('Are you sure you want to logout?');
    expect(logoutSpy).not.toHaveBeenCalled();

    confirmSpy.mockRestore();
    logoutSpy.mockRestore();
  });

  it('toggles Masters / Setup and nested groups open and closed', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.toggleNode('masters-setup');
    expect(component.isNodeOpen('masters-setup')).toBe(true);
    component.toggleNode('masters-setup');
    expect(component.isNodeOpen('masters-setup')).toBe(false);

    component.toggleNode('room-setup');
    expect(component.isNodeOpen('room-setup')).toBe(true);
    component.toggleNode('room-setup');
    expect(component.isNodeOpen('room-setup')).toBe(false);

    component.toggleNode('amenities-master');
    expect(component.isNodeOpen('amenities-master')).toBe(true);
    component.toggleNode('amenities-master');
    expect(component.isNodeOpen('amenities-master')).toBe(false);

    component.toggleNode('front-office');
    expect(component.isNodeOpen('front-office')).toBe(true);
    component.toggleNode('front-office');
    expect(component.isNodeOpen('front-office')).toBe(false);

    component.toggleNode('settings');
    expect(component.isNodeOpen('settings')).toBe(true);
    component.toggleNode('settings');
    expect(component.isNodeOpen('settings')).toBe(false);
  });

  it('closes the active Admin main menu when another main menu is opened', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/front-office/bookings');

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    expect(component.isNodeOpen('front-office')).toBe(true);

    component.toggleNode('billing-payments');

    expect(component.isNodeOpen('billing-payments')).toBe(true);
    expect(component.isNodeOpen('front-office')).toBe(false);
  });

  it('toggles and closes the responsive navigation drawer', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.toggleNav();
    expect(component.navOpen()).toBe(true);
    component.closeNav();
    expect(component.navOpen()).toBe(false);
  });

  it('closes the responsive navigation drawer when an available item is selected', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const roomType = fixture.nativeElement.querySelector('[data-menu-id="room-types"]') as HTMLAnchorElement;

    component.navOpen.set(true);
    roomType.click();

    expect(component.navOpen()).toBe(false);
  });

  it('highlights direct route visits in the matching revised menu branch', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/property/rooms/room-types');

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const roomType = component.mastersMenu.children
      ?.find(group => group.id === 'room-setup')
      ?.children?.find(item => item.id === 'room-types');

    expect(component.isNodeOpen('masters-setup')).toBe(true);
    expect(component.isNodeOpen('room-setup')).toBe(true);
    expect(component.isItemActive(roomType!)).toBe(true);
  });

  it('highlights direct route visits in the Amenities Master branch', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/amenities-master/amenities');

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const amenities = component.mastersMenu.children
      ?.find(group => group.id === 'amenities-master')
      ?.children?.find(item => item.id === 'amenities');

    expect(component.isNodeOpen('masters-setup')).toBe(true);
    expect(component.isNodeOpen('amenities-master')).toBe(true);
    expect(component.isItemActive(amenities!)).toBe(true);
  });

  it('highlights Booking Policy Settings for direct settings route visits', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/property/hotels/booking-policy-settings');

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const bookingPolicySettings = component.mastersMenu.children
      ?.find(group => group.id === 'property-setup')
      ?.children?.find(item => item.id === 'booking-policy-settings');

    expect(component.isNodeOpen('masters-setup')).toBe(true);
    expect(component.isNodeOpen('property-setup')).toBe(true);
    expect(component.isItemActive(bookingPolicySettings!)).toBe(true);
  });

  it('highlights Theme Master under Settings for direct route visits', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/property/theme-master/themes');

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const themeMaster = component.settingsMenu.children?.find(item => item.id === 'theme-master');

    expect(component.isNodeOpen('settings')).toBe(true);
    expect(component.isItemActive(themeMaster!)).toBe(true);
  });

  it('highlights direct route visits in the matching Admin operation menu', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/reports/tax-report');

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const taxReport = component.operationMenus
      .find(menu => menu.id === 'reports')
      ?.children?.find(item => item.id === 'reports-tax-report');

    expect(component.isNodeOpen('reports')).toBe(true);
    expect(component.isItemActive(taxReport!)).toBe(true);
  });
});
