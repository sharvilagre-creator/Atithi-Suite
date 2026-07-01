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
  buildCommunicationMenu,
  buildMastersSetupMenu,
} from '../../navigation/masters-setup-menu.config';
import type { MenuNode } from '../../navigation/masters-setup-menu.config';
import { OwnerLayoutComponent } from './owner-layout.component';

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

function ownerMenusFixture(): UserMenu[] {
  return [
    createUserMenu({ menuCode: 'OWNER_HOME', menuName: 'Home', routePath: '/owner/dashboard', icon: 'home', displayOrder: 1 }),
    createUserMenu({ menuCode: 'OWNER_DASHBOARD', menuName: 'Dashboard', routePath: '/owner/hotel-dashboard', icon: 'dashboard', displayOrder: 2 }),
    toUserMenu('OWNER', buildMastersSetupMenu('owner'), 3),
    toUserMenu('OWNER', buildCommunicationMenu('owner'), 4),
    createUserMenu({ menuCode: 'OWNER_REPORTS', menuName: 'Reports', routePath: '/owner/bookings', icon: 'reports', displayOrder: 5 }),
    createUserMenu({
      menuCode: 'OWNER_SETTINGS',
      menuName: 'Settings',
      icon: 'settings',
      displayOrder: 6,
      children: [
        createUserMenu({ menuCode: 'OWNER_THEME_MASTER', menuName: 'Theme Master', routePath: '/owner/property/theme-master/themes', icon: 'submenu-theme-master', displayOrder: 1 }),
      ],
    }),
    createUserMenu({ menuCode: 'OWNER_HELP', menuName: 'Help', routePath: '/owner/dashboard', icon: 'help', displayOrder: 7 }),
  ];
}

describe('OwnerLayoutComponent', () => {
  let themeMasterService: { getCurrentTheme: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    themeMasterService = { getCurrentTheme: vi.fn(() => of({})) };
    await TestBed.configureTestingModule({
      imports: [OwnerLayoutComponent],
      providers: [
        provideRouter([
          { path: 'owner/hotel-dashboard', component: TestRouteComponent },
          { path: 'owner/property/hotels', component: TestRouteComponent },
          { path: 'owner/property/hotels/operational-settings', component: TestRouteComponent },
          { path: 'owner/property/hotels/booking-policy-settings', component: TestRouteComponent },
          { path: 'owner/property/rooms/room-types', component: TestRouteComponent },
          { path: 'owner/amenities-master/categories', component: TestRouteComponent },
          { path: 'owner/amenities-master/amenities', component: TestRouteComponent },
          { path: 'owner/property/rate-inventory/meal-plans', component: TestRouteComponent },
          { path: 'owner/property/source-channels/booking-sources', component: TestRouteComponent },
          { path: 'owner/property/source-channels/travel-agents-ota', component: TestRouteComponent },
          { path: 'owner/property/billing-promotions/payment-methods', component: TestRouteComponent },
          { path: 'owner/property/billing-promotions/promo-codes-discounts', component: TestRouteComponent },
          { path: 'owner/property/communication/dashboard', component: TestRouteComponent },
          { path: 'owner/property/communication/templates', component: TestRouteComponent },
          { path: 'owner/property/communication/reminders', component: TestRouteComponent },
          { path: 'owner/property/communication/in-app-notifications', component: TestRouteComponent },
          { path: 'owner/property/communication/queue', component: TestRouteComponent },
          { path: 'owner/property/communication/logs', component: TestRouteComponent },
          { path: 'owner/property/communication/manual-send', component: TestRouteComponent },
          { path: 'owner/property/communication/provider-settings', component: TestRouteComponent },
          { path: 'owner/property/communication/rules', component: TestRouteComponent },
          { path: 'owner/property/theme-master/themes', component: TestRouteComponent },
          { path: 'owner/user-settings', component: TestRouteComponent },
          { path: 'owner/help', component: TestRouteComponent },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            currentUser: () => ({
              email: 'owner@example.com',
              name: 'Owner User',
              selectedHotelId: 'hotel-1',
              hotels: [
                { hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', isPrimaryHotel: true, canAccessHotel: true },
              ],
              menus: ownerMenusFixture(),
              permissions: [],
            }),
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
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.mainHeader')).toBeNull();
  }, 10000);

  it('uses the PMS shell classes on the Owner layout surface', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const shell = fixture.nativeElement.querySelector('.hotel-erp-page') as HTMLElement;
    const topbar = fixture.nativeElement.querySelector('.blueHeading-bg') as HTMLElement;
    const main = fixture.nativeElement.querySelector('.mainTable-container') as HTMLElement;

    expect(shell.classList).toContain('pms-page');
    expect(shell.classList).toContain('pms-shell');
    expect(topbar.classList).toContain('pms-shell-topbar');
    expect(main.classList).toContain('pms-shell-main');
  });

  it('shows the current hotel in the top header band', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const hotelName = fixture.nativeElement.querySelector('.pms-topbar-hotel-name') as HTMLElement;

    expect(hotelName).not.toBeNull();
    expect(hotelName.textContent?.trim()).toBe('Sai Dwarka Ashirwad');
  });

  it('uses divider-only shell chrome on owner dashboard routes', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/owner/hotel-dashboard');
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const shell = fixture.nativeElement.querySelector('.hotel-erp-page') as HTMLElement;
    const tabStrip = fixture.nativeElement.querySelector('.pms-shell-tab-strip') as HTMLElement;

    expect(shell.classList).toContain('dashboard-shell-divider-only');
    expect(tabStrip).toBeNull();
  });

  it('uses Communication as the primary shell tab on communication routes', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/owner/property/communication/dashboard');
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const primaryShellTab = fixture.nativeElement.querySelector('.pms-shell-tab-strip .pms-shell-tab') as HTMLButtonElement;

    expect(primaryShellTab.textContent?.trim()).toBe('Communication');
    expect(primaryShellTab.getAttribute('aria-label')).toBe('Open module: Communication');
  });

  it('uses User Settings as the primary shell tab on user settings routes', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/owner/user-settings');
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const primaryShellTab = fixture.nativeElement.querySelector('.pms-shell-tab-strip .pms-shell-tab') as HTMLButtonElement;

    expect(primaryShellTab.textContent?.trim()).toBe('User Settings');
    expect(primaryShellTab.getAttribute('aria-label')).toBe('Open module: User Settings');
  });

  it('renders Masters / Setup and the revised submenu groups', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Masters / Setup');
    for (const label of REVISED_GROUP_LABELS) {
      expect(text).toContain(label);
    }
  });

  it('renders all 30 revised master form items', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    const itemNodes = fixture.nativeElement.querySelectorAll('[data-access-scope*="menu.masters-setup."]');

    expect(itemNodes.length).toBe(30);
    for (const label of REVISED_ITEM_LABELS) {
      expect(text).toContain(label);
    }
  });

  it('links available Owner master items to existing routes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const hotel = fixture.nativeElement.querySelector('[data-menu-id="hotels-properties"]') as HTMLAnchorElement;
    const settings = fixture.nativeElement.querySelector('[data-menu-id="hotel-settings"]') as HTMLAnchorElement;
    const building = fixture.nativeElement.querySelector('[data-menu-id="buildings-wings"]') as HTMLAnchorElement;
    const floor = fixture.nativeElement.querySelector('[data-menu-id="floors"]') as HTMLAnchorElement;
    const roomType = fixture.nativeElement.querySelector('[data-menu-id="room-types"]') as HTMLAnchorElement;
    const amenityCategories = fixture.nativeElement.querySelector('[data-menu-id="amenity-categories"]') as HTMLAnchorElement;

    expect(hotel.getAttribute('href')).toBe('/owner/property/hotels');
    expect(settings.getAttribute('href')).toBe('/owner/property/hotels/operational-settings');
    expect(building.getAttribute('href')).toBe('/owner/property/hotels/view-buildings');
    expect(floor.getAttribute('href')).toBe('/owner/property/hotels/floors');
    expect(roomType.getAttribute('href')).toBe('/owner/property/rooms/room-types');
    expect(amenityCategories.getAttribute('href')).toBe('/owner/amenities-master/categories');
  });

  it('renders the top-level Settings menu after Reports', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const settings = fixture.nativeElement.querySelector('[data-menu-id="settings"]') as HTMLAnchorElement;
    const dashboard = fixture.nativeElement.querySelector('[data-menu-id="dashboard"]') as HTMLAnchorElement;
    const menuText = Array.from(fixture.nativeElement.querySelectorAll('.left-menu-list.is-root > li > .left-menu-link.level-1'))
      .map(item => (item as HTMLElement).textContent?.trim());

    expect(settings.textContent?.trim()).toBe('Settings');
    expect(dashboard.getAttribute('href')).toBe('/owner/hotel-dashboard');
    expect(menuText).toEqual([
      'Home',
      'Dashboard',
      'Masters / Setup',
      'Communication',
      'Reports',
      'Settings',
      'Help',
    ]);
  });

  it('links implemented Rate & Inventory items to available Owner routes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const mealPlans = fixture.nativeElement.querySelector('[data-menu-id="meal-plans"]') as HTMLAnchorElement;
    const rateCalendar = fixture.nativeElement.querySelector('[data-menu-id="room-rate-calendar"]') as HTMLAnchorElement;

    expect(mealPlans.getAttribute('href')).toBe('/owner/property/rate-inventory/meal-plans');
    expect(rateCalendar.getAttribute('href')).toBe('/owner/property/rate-inventory/room-rate-calendar');
  });

  it('links implemented Billing & Promotions items to available Owner routes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const paymentMethods = fixture.nativeElement.querySelector('[data-menu-id="payment-methods"]') as HTMLAnchorElement;
    const promoCodes = fixture.nativeElement.querySelector('[data-menu-id="promo-codes-discounts"]') as HTMLAnchorElement;

    expect(paymentMethods.getAttribute('href')).toBe('/owner/property/billing-promotions/payment-methods');
    expect(promoCodes.getAttribute('href')).toBe('/owner/property/billing-promotions/promo-codes-discounts');
  });

  it('links implemented Guest & Customer items to available Owner routes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const customerTypes = fixture.nativeElement.querySelector('[data-menu-id="customer-types"]') as HTMLAnchorElement;
    const corporateCustomers = fixture.nativeElement.querySelector('[data-menu-id="corporate-customers"]') as HTMLAnchorElement;

    expect(customerTypes.getAttribute('href')).toBe('/owner/property/guest-customer/customer-types');
    expect(corporateCustomers.getAttribute('href')).toBe('/owner/property/guest-customer/corporate-customers');
  });

  it('links implemented Source & Channels items to available Owner routes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const bookingSources = fixture.nativeElement.querySelector('[data-menu-id="booking-sources"]') as HTMLAnchorElement;
    const travelAgents = fixture.nativeElement.querySelector('[data-menu-id="travel-agents-ota"]') as HTMLAnchorElement;

    expect(bookingSources.getAttribute('href')).toBe('/owner/property/source-channels/booking-sources');
    expect(travelAgents.getAttribute('href')).toBe('/owner/property/source-channels/travel-agents-ota');
  });

  it('links implemented Communication items to available Owner routes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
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
    expect(dashboard.getAttribute('href')).toBe('/owner/property/communication/dashboard');
    expect(notificationTemplates.getAttribute('href')).toBe('/owner/property/communication/templates');
    expect(reminders.getAttribute('href')).toBe('/owner/property/communication/reminders');
    expect(inApp.getAttribute('href')).toBe('/owner/property/communication/in-app-notifications');
    expect(notificationQueue.getAttribute('href')).toBe('/owner/property/communication/queue');
    expect(notificationLogs.getAttribute('href')).toBe('/owner/property/communication/logs');
    expect(manualSend.getAttribute('href')).toBe('/owner/property/communication/manual-send');
    expect(providerSettings.getAttribute('href')).toBe('/owner/property/communication/provider-settings');
    expect(rules.getAttribute('href')).toBe('/owner/property/communication/rules');
  });

  it('links implemented Settings items to available Owner routes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const themeMaster = fixture.nativeElement.querySelector('[data-menu-id="theme-master"]') as HTMLAnchorElement;

    expect(themeMaster.getAttribute('href')).toBe('/owner/property/theme-master/themes');
    expect(themeMaster.getAttribute('data-access-scope')).toBe('menu.settings.theme-master');
  });

  it('does not eagerly load theme data when the Owner shell initializes', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    expect(themeMasterService.getCurrentTheme).not.toHaveBeenCalled();
  });

  it('opens the gear menu and navigates to Owner User Settings from it', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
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

    expect(router.url).toBe('/owner/user-settings');
    expect(fixture.componentInstance.accountMenuOpen()).toBe(false);
  });

  it('navigates to the Owner Help Center from the top header help button', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    const help = fixture.nativeElement.querySelector('.help-btn') as HTMLButtonElement;

    expect(help).not.toBeNull();
    expect(help.getAttribute('aria-label')).toBe('Help Center');

    help.click();
    await fixture.whenStable();

    expect(router.url).toBe('/owner/help');
    expect(fixture.componentInstance.accountMenuOpen()).toBe(false);
  });

  it('asks for confirmation before logging out from the Owner gear menu', () => {
    const auth = TestBed.inject(AuthService);
    const logoutSpy = vi.spyOn(auth, 'logout');
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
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

  it('keeps the Owner session active when logout confirmation is cancelled', () => {
    const auth = TestBed.inject(AuthService);
    const logoutSpy = vi.spyOn(auth, 'logout');
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();

    fixture.componentInstance.logout();

    expect(confirmSpy).toHaveBeenCalledWith('Are you sure you want to logout?');
    expect(logoutSpy).not.toHaveBeenCalled();

    confirmSpy.mockRestore();
    logoutSpy.mockRestore();
  });

  it('toggles Masters / Setup and nested groups open and closed', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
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

    component.toggleNode('settings');
    expect(component.isNodeOpen('settings')).toBe(true);
    component.toggleNode('settings');
    expect(component.isNodeOpen('settings')).toBe(false);
  });

  it('toggles and closes the responsive navigation drawer', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.toggleNav();
    expect(component.navOpen()).toBe(true);
    component.closeNav();
    expect(component.navOpen()).toBe(false);
  });

  it('closes the responsive navigation drawer when an available item is selected', () => {
    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const roomType = fixture.nativeElement.querySelector('[data-menu-id="room-types"]') as HTMLAnchorElement;

    component.navOpen.set(true);
    roomType.click();

    expect(component.navOpen()).toBe(false);
  });

  it('highlights direct route visits in the matching revised menu branch', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/owner/property/rooms/room-types');

    const fixture = TestBed.createComponent(OwnerLayoutComponent);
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
    await router.navigateByUrl('/owner/amenities-master/amenities');

    const fixture = TestBed.createComponent(OwnerLayoutComponent);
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
    await router.navigateByUrl('/owner/property/hotels/booking-policy-settings');

    const fixture = TestBed.createComponent(OwnerLayoutComponent);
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
    await router.navigateByUrl('/owner/property/theme-master/themes');

    const fixture = TestBed.createComponent(OwnerLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const themeMaster = component.settingsMenu.children?.find(item => item.id === 'theme-master');

    expect(component.isNodeOpen('settings')).toBe(true);
    expect(component.isItemActive(themeMaster!)).toBe(true);
  });
});
