import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { ThemeMasterService } from '../../../core/services/theme-master.service';
import { AdminLayoutComponent } from './admin-layout.component';

const REVISED_GROUP_LABELS = [
  'Property Setup',
  'Room Setup',
  'Rate & Inventory',
  'Guest & Customer',
  'Source & Channels',
  'Billing & Promotions',
  'Communication',
  'Menu Settings',
];

const REVISED_ITEM_LABELS = [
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

const OPERATION_MENU_LABELS = ['Front Office', 'Billing & Payments', 'Housekeeping', 'Reports'];

const OPERATION_ITEM_LABELS = [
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

@Component({
  standalone: true,
  template: '',
})
class TestRouteComponent {}

describe('AdminLayoutComponent', () => {
  let themeMasterService: { getCurrentTheme: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    themeMasterService = { getCurrentTheme: vi.fn(() => of({})) };
    await TestBed.configureTestingModule({
      imports: [AdminLayoutComponent],
      providers: [
        provideRouter([
          { path: 'admin/property/hotels', component: TestRouteComponent },
          { path: 'admin/property/hotels/operational-settings', component: TestRouteComponent },
          { path: 'admin/property/hotels/booking-policy-settings', component: TestRouteComponent },
          { path: 'admin/property/rooms/room-types', component: TestRouteComponent },
          { path: 'admin/property/rate-inventory/meal-plans', component: TestRouteComponent },
          { path: 'admin/property/source-channels/booking-sources', component: TestRouteComponent },
          { path: 'admin/property/source-channels/travel-agents-ota', component: TestRouteComponent },
          { path: 'admin/property/billing-promotions/payment-methods', component: TestRouteComponent },
          { path: 'admin/property/billing-promotions/promo-codes-discounts', component: TestRouteComponent },
          { path: 'admin/property/communication/notification-templates', component: TestRouteComponent },
          { path: 'admin/front-office-booking-quote-price-calculation', component: TestRouteComponent },
          { path: 'admin/front-office-new-reservation', component: TestRouteComponent },
          { path: 'admin/billing-guest-folio', component: TestRouteComponent },
          { path: 'admin/housekeeping-out-of-order-room', component: TestRouteComponent },
          { path: 'admin/reports-tax-report', component: TestRouteComponent },
        ]),
        {
          provide: AuthService,
          useValue: {
            currentUser: () => ({ email: 'admin@example.com' }),
            logout: () => of(null),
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

  it('renders all 25 revised master form items', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    const itemNodes = fixture.nativeElement.querySelectorAll('[data-access-scope*="menu.masters-setup."]');

    expect(itemNodes.length).toBe(25);
    for (const label of REVISED_ITEM_LABELS) {
      expect(text).toContain(label);
    }
  });

  it('renders the requested Admin operation menus and submenus', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    const itemNodes = fixture.nativeElement.querySelectorAll(
      '[data-access-scope^="menu.front-office."], [data-access-scope^="menu.billing-payments."], [data-access-scope^="menu.housekeeping."], [data-access-scope^="menu.reports."]'
    );

    expect(itemNodes.length).toBe(29);
    for (const label of [...OPERATION_MENU_LABELS, ...OPERATION_ITEM_LABELS]) {
      expect(text).toContain(label);
    }
  });

  it('links requested Admin operation submenu items to distinct routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const newReservation = fixture.nativeElement.querySelector(
      '[data-menu-id="front-office-new-reservation"]'
    ) as HTMLAnchorElement;
    const bookingQuote = fixture.nativeElement.querySelector(
      '[data-menu-id="front-office-booking-quote-price-calculation"]'
    ) as HTMLAnchorElement;
    const guestFolio = fixture.nativeElement.querySelector('[data-menu-id="billing-guest-folio"]') as HTMLAnchorElement;
    const outOfOrder = fixture.nativeElement.querySelector(
      '[data-menu-id="housekeeping-out-of-order-room"]'
    ) as HTMLAnchorElement;
    const taxReport = fixture.nativeElement.querySelector('[data-menu-id="reports-tax-report"]') as HTMLAnchorElement;

    expect(newReservation.getAttribute('href')).toBe('/admin/front-office-new-reservation');
    expect(bookingQuote.getAttribute('href')).toBe('/admin/front-office-booking-quote-price-calculation');
    expect(guestFolio.getAttribute('href')).toBe('/admin/billing-guest-folio');
    expect(outOfOrder.getAttribute('href')).toBe('/admin/housekeeping-out-of-order-room');
    expect(taxReport.getAttribute('href')).toBe('/admin/reports-tax-report');
  });

  it('links available Admin master items to existing routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const hotel = fixture.nativeElement.querySelector('[data-menu-id="hotels-properties"]') as HTMLAnchorElement;
    const settings = fixture.nativeElement.querySelector('[data-menu-id="hotel-settings"]') as HTMLAnchorElement;
    const building = fixture.nativeElement.querySelector('[data-menu-id="buildings-wings"]') as HTMLAnchorElement;
    const floor = fixture.nativeElement.querySelector('[data-menu-id="floors"]') as HTMLAnchorElement;
    const roomType = fixture.nativeElement.querySelector('[data-menu-id="room-types"]') as HTMLAnchorElement;

    expect(hotel.getAttribute('href')).toBe('/admin/property/hotels');
    expect(settings.getAttribute('href')).toBe('/admin/property/hotels/operational-settings');
    expect(building.getAttribute('href')).toBe('/admin/property/hotels/view-buildings');
    expect(floor.getAttribute('href')).toBe('/admin/property/hotels/floors');
    expect(roomType.getAttribute('href')).toBe('/admin/property/rooms/room-types');
  });

  it('renders the top-level Settings menu after Admin', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const settings = fixture.nativeElement.querySelector('[data-menu-id="settings"]') as HTMLAnchorElement;
    const dashboard = fixture.nativeElement.querySelector('[data-menu-id="dashboard"]') as HTMLAnchorElement;
    const menuText = Array.from(fixture.nativeElement.querySelectorAll('.navigation > ul > li > a'))
      .map(item => (item as HTMLElement).textContent?.trim());

    expect(settings.getAttribute('href')).toBe('/admin/property/hotels/operational-settings');
    expect(dashboard.getAttribute('href')).toBe('/admin/dashboard');
    expect(menuText).toEqual([
      'Home',
      'Dashboard',
      'Masters / Setup',
      'Front Office',
      'Billing & Payments',
      'Housekeeping',
      'Reports',
      'Customer',
      'Booking',
      'Admin',
      'Settings',
      'Vendors',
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

    const notificationTemplates = fixture.nativeElement.querySelector('[data-menu-id="notification-templates"]') as HTMLAnchorElement;

    expect(notificationTemplates.getAttribute('href')).toBe('/admin/property/communication/notification-templates');
  });

  it('links implemented Menu Settings items to available Admin routes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    const themeMaster = fixture.nativeElement.querySelector('[data-menu-id="theme-master"]') as HTMLAnchorElement;

    expect(themeMaster.getAttribute('href')).toBe('/admin/property/theme-master/themes');
  });

  it('loads the current theme when the Admin shell initializes', () => {
    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();

    expect(themeMasterService.getCurrentTheme).toHaveBeenCalled();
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

    component.toggleNode('front-office');
    expect(component.isNodeOpen('front-office')).toBe(true);
    component.toggleNode('front-office');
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

  it('highlights Hotel Settings for direct settings route visits', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/property/hotels/booking-policy-settings');

    const fixture = TestBed.createComponent(AdminLayoutComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const hotelSettings = component.mastersMenu.children
      ?.find(group => group.id === 'property-setup')
      ?.children?.find(item => item.id === 'hotel-settings');

    expect(component.isNodeOpen('masters-setup')).toBe(true);
    expect(component.isNodeOpen('property-setup')).toBe(true);
    expect(component.isItemActive(hotelSettings!)).toBe(true);
  });

  it('highlights direct route visits in the matching Admin operation menu', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/reports-tax-report');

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
