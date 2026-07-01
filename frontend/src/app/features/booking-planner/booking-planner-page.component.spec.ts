import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import type {
  PaymentReceipt,
  PaymentSummary,
} from '../../core/models/booking-payment.model';
import type {
  BookingPlannerBooking,
  BookingPlannerResponse,
  BookingPlannerSummary,
} from '../../core/models/booking-planner.model';
import type { PlannerOverlay } from '../../core/models/demand-calendar.model';
import { AuthService } from '../../core/auth/auth.service';
import { AvailabilitySearchService } from '../../core/services/availability-search.service';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { BookingPlannerService } from '../../core/services/booking-planner.service';
import { DemandCalendarService } from '../../core/services/demand-calendar.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { WalkInBookingService } from '../../core/services/walk-in-booking.service';
import { ShellTopFilterDrawerService } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { BookingPlannerPageComponent } from './booking-planner-page.component';

describe('BookingPlannerPageComponent', () => {
  it('defaults to week room rack with legend and virtualized rows', async () => {
    const { fixture } = await setup();
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const component = fixture.componentInstance;

    expect(component.view).toBe('week');
    expect(component.visibleDates).toEqual([
      '2026-05-10',
      '2026-05-11',
      '2026-05-12',
      '2026-05-13',
      '2026-05-14',
      '2026-05-15',
      '2026-05-16',
    ]);
    expect(component.rackRows.some(row => row.kind === 'group')).toBe(true);
    expect(component.legendItems.map(item => item.label)).toContain('Confirmed');
    expect(component.demandOverlayLegendItems.map(item => item.label)).toEqual([
      'Holiday',
      'Season',
      'Event',
      'Long Weekend',
      'Weekend',
    ]);
    expect(fixture.nativeElement.textContent).toContain('Week Room Rack');
    expect(fixture.nativeElement.textContent).toContain('Confirmed');
    expect(fixture.nativeElement.textContent).toContain('Demand');
    expect(fixture.nativeElement.textContent).toContain('Long Weekend');
    expect(component.roomIdentityLabel(component.response.rooms[0])).toBe('101 DELUXE | TWIN');
    expect(component.compactRoomTypeName('Deluxe Room')).toBe('DELUXE');
    expect(component.roomStatusBadgeLabel('maintenance', 'None')).toBe('No Maint.');
    expect(component.roomStatusTooltip('housekeeping', 'Dirty')).toBe('Housekeeping: Dirty');
    expect(fixture.nativeElement.querySelector('.rack-title-legends')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.legend-panel')).toBeFalsy();
    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Bookings',
      'Planner',
      'Arrivals',
      'In-house',
      'Departures',
      'Room Assignment',
      'Walk-in',
    ]);
    expect(shellTabStrip.tabs().find(tab => tab.active)?.label).toBe('Planner');
    expect(fixture.nativeElement.querySelector('#booking-planner-ribbon')).toBeTruthy();
  });

  it('renders demand overlay toggles, header badges, and date drawer details', async () => {
    const { fixture, demandCalendarService } = await setup({}, {}, demandOverlays());
    const component = fixture.componentInstance;

    expect(component.overlayToggles.map(toggle => toggle.label)).toEqual([
      'Holidays',
      'Seasons',
      'Events',
      'Weekends',
      'Long weekends',
      'Rate rules',
    ]);
    expect(demandCalendarService.plannerOverlays).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      includeHolidays: true,
      includeSeasons: true,
      includeEvents: true,
      includeWeekends: true,
      includeLongWeekends: true,
      includeRateRules: false,
    }));

    const header = fixture.nativeElement.querySelector('.date-header[data-date="2026-05-10"]') as HTMLElement;
    expect(header.classList.contains('has-overlay')).toBe(true);
    expect(header.textContent).toContain('Custom Hotel Event');
    expect(header.textContent).toContain('Peak Season');
    expect(header.textContent).toContain('National Holiday');
    expect(header.getAttribute('title')).toContain('Cricket Match');
    expect(header.getAttribute('title')).toContain('Diwali Peak\nPeak Season | Demand: Peak | Minimum stay: 2 | Rate guidance: +30%; Approval: Approved; Stop sell; CTA; CTD');
    expect(header.getAttribute('title')).not.toContain('Type: PeakSeason');

    component.openDateSummary('2026-05-10');
    fixture.detectChanges();

    const drawerText = fixture.nativeElement.querySelector('.overlay-detail-list')?.textContent ?? '';
    expect(drawerText).toContain('Cricket Match');
    expect(drawerText).toContain('Diwali Peak');
    expect(drawerText).toContain('Rate guidance: +30%; Approval: Approved; Stop sell; CTA; CTD');

    component.setOverlaySetting('includeEvents', false);
    await new Promise(resolve => setTimeout(resolve, 320));
    fixture.detectChanges();

    expect(demandCalendarService.plannerOverlays).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      includeEvents: false,
    }));
    expect(component.visibleOverlaysForDate('2026-05-10').some(overlay => overlay.overlayType === 'Event')).toBe(false);
  });

  it('hides demand overlays when planner overlay permission is not granted', async () => {
    const { fixture, demandCalendarService } = await setup({}, {}, demandOverlays(), false, []);
    const component = fixture.componentInstance;

    expect(demandCalendarService.plannerOverlays).not.toHaveBeenCalled();
    expect(component.visibleOverlaysForDate('2026-05-10')).toEqual([]);
    expect(fixture.nativeElement.querySelector('.overlay-toggle-bar')).toBeFalsy();
    expect(fixture.nativeElement.querySelector('.legend-demand-overlay')).toBeFalsy();
    expect(fixture.nativeElement.querySelector('.date-header[data-date="2026-05-10"]')?.classList.contains('has-overlay')).toBe(false);
  });

  it('keeps planner data visible when demand overlays fail to load', async () => {
    const { fixture } = await setup({}, {}, [], true);
    const component = fixture.componentInstance;

    expect(component.response.rooms).toHaveLength(2);
    expect(component.plannerOverlays).toEqual([]);
    expect(component.plannerOverlayError).toBe('Overlay service down');
    expect(fixture.nativeElement.querySelector('.planner-alert.warning')?.textContent).toContain('Overlay service down');
    expect(fixture.nativeElement.querySelector('.rack-shell')).toBeTruthy();
  });

  it('uses permanent dense rack controls and supports collapsible room groups', async () => {
    const { fixture, shellFilters } = await setup();
    const component = fixture.componentInstance;
    const group = component.rackRows.find(row => row.kind === 'group');

    expect(component.rackRowHeight()).toBe(48);
    expect(fixture.nativeElement.querySelector('.planner-page.compact-chrome.rack-density-compact')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('#booking-planner-ribbon')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.ribbon-group-navigation')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.ribbon-date-window')?.textContent).toContain('2026');
    expect(fixture.nativeElement.querySelector('.planner-mini-summary')).toBeTruthy();
    expect(fixture.nativeElement.querySelectorAll('.mini-kpi')).toHaveLength(6);
    expect(fixture.nativeElement.querySelector('.rack-action-toolbar')).toBeTruthy();
    const toolbarButtons = Array.from(
      fixture.nativeElement.querySelectorAll('.rack-action-toolbar button') as NodeListOf<HTMLButtonElement>
    ).map(button => button.textContent?.trim());
    expect(toolbarButtons).not.toContain('Compact');
    expect(toolbarButtons).not.toContain('Full');
    expect(toolbarButtons).not.toContain('Dense');
    expect(toolbarButtons).not.toContain('Comfort');
    expect(toolbarButtons).not.toContain('New Booking');
    expect(toolbarButtons).not.toContain('Walk-in');
    expect(toolbarButtons).not.toContain('Block Room');
    expect(toolbarButtons).not.toContain('Maintenance');
    const expandButton = () => fixture.nativeElement.querySelector('.rack-icon-action[aria-label="Expand room groups"]') as HTMLButtonElement;
    const collapseButton = () => fixture.nativeElement.querySelector('.rack-icon-action[aria-label="Collapse room groups"]') as HTMLButtonElement;
    expect(expandButton()).toBeTruthy();
    expect(collapseButton()).toBeTruthy();
    expect(expandButton().disabled).toBe(true);
    expect(collapseButton().disabled).toBe(false);
    expect(fixture.nativeElement.querySelector('.filters-panel')).toBeFalsy();
    expect(shellFilters.config().screenId).toBe('booking-planner');
    expect(shellFilters.fields().map(field => field.id)).toEqual([
      'hotelId',
      'selectedDate',
      'roomTypeId',
      'floorId',
      'bookingStatus',
      'paymentStatus',
      'bookingSourceId',
      'search',
    ]);

    if (group?.kind !== 'group') {
      throw new Error('Expected grouped rack rows');
    }

    component.toggleRackGroup(group.groupKey);
    fixture.detectChanges();
    expect(component.rackRows.filter(row => row.kind === 'room')).toHaveLength(0);
    expect(expandButton().disabled).toBe(false);
    expect(collapseButton().disabled).toBe(true);
    component.expandAllRackGroups();
    fixture.detectChanges();
    expect(component.rackRows.filter(row => row.kind === 'room')).toHaveLength(2);
    expect(expandButton().disabled).toBe(true);
    expect(collapseButton().disabled).toBe(false);

  });

  it('keeps the room rack timeline room column anchored while date columns scroll', async () => {
    const { fixture, plannerService } = await setup();
    const component = fixture.componentInstance;

    plannerService.planner.mockClear();
    component.switchView('room-rack');
    await new Promise(resolve => setTimeout(resolve, 220));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.view).toBe('room-rack');
    expect(plannerService.planner).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ view: 'room-rack' }));
    expect(fixture.nativeElement.querySelector('.planner-page.timeline-view')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.rack-month-band')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.timeline-room-spacer')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.room-header')).toBeTruthy();
    expect(component.rackRows.some(row => row.kind === 'room')).toBe(true);

    const rackScroll = fixture.nativeElement.querySelector('.rack-scroll') as HTMLElement;
    expect(rackScroll.style.getPropertyValue('--rack-width')).toMatch(/px$/);
    expect(rackScroll.style.getPropertyValue('--rack-date-column-width')).toBe('82px');

    rackScroll.scrollLeft = 144;
    component.syncRackFixedColumn({ currentTarget: rackScroll } as unknown as Event);

    expect(rackScroll.style.getPropertyValue('--rack-scroll-left')).toBe('144px');

    component.setRackTimelineDensity('compact');
    fixture.detectChanges();

    expect(component.rackRowHeight()).toBe(42);
    expect(component.rackDateColumnWidthCss()).toBe('68px');
  });

  it('applies room type from the shared top filter drawer into the planner query', async () => {
    const { fixture, plannerService, shellFilters } = await setup();
    const component = fixture.componentInstance;

    plannerService.planner.mockClear();

    shellFilters.setFilter('roomTypeId', 'room-type-1');
    shellFilters.applyFilters();
    await new Promise(resolve => setTimeout(resolve, 220));

    expect(component.filters.roomTypeId).toBe('room-type-1');
    expect(plannerService.planner).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      roomTypeId: 'room-type-1',
    }));

    plannerService.planner.mockClear();

    shellFilters.setFilter('roomTypeId', '');
    shellFilters.applyFilters();
    await new Promise(resolve => setTimeout(resolve, 220));

    expect(component.filters.roomTypeId).toBeNull();
    expect(plannerService.planner).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      roomTypeId: null,
    }));
  });

  it('opens walk-in and reservation drawers from the ribbon add menu before full-form navigation', async () => {
    const { fixture, router, availabilitySearchService } = await setup();
    const component = fixture.componentInstance;
    const addTrigger = fixture.nativeElement.querySelector('.planner-new-dropdown summary') as HTMLElement;
    addTrigger.click();
    fixture.detectChanges();

    let addOptions = Array.from(
      fixture.nativeElement.querySelectorAll('.planner-new-menu .planner-dropdown-item') as NodeListOf<HTMLButtonElement>
    );

    expect(addOptions.map(button => button.textContent?.trim())).toEqual([
      'Walk-in Booking',
      'New Reservation',
    ]);

    addOptions[0].click();
    fixture.detectChanges();

    expect(component.quickAction?.type).toBe('walk-in');
    expect(component.quickAction?.checkInDate).toBe('2026-05-10');
    expect(component.quickAction?.checkoutDate).toBe('2026-05-11');
    expect(fixture.nativeElement.querySelector('.quick-action-drawer h2')?.textContent?.trim()).toBe('Walk-in Booking');
    expect(availabilitySearchService.search).toHaveBeenCalledWith(expect.objectContaining({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-10',
      checkoutDate: '2026-05-11',
    }));
    expect(router.navigate).not.toHaveBeenCalled();

    component.closeQuickAction();
    fixture.detectChanges();

    addTrigger.click();
    fixture.detectChanges();

    addOptions = Array.from(
      fixture.nativeElement.querySelectorAll('.planner-new-menu .planner-dropdown-item') as NodeListOf<HTMLButtonElement>
    );

    addOptions[1].click();
    fixture.detectChanges();

    expect(component.quickAction?.type).toBe('reservation');
    expect(fixture.nativeElement.querySelector('.quick-action-drawer h2')?.textContent?.trim()).toBe('New Reservation');
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('focuses and highlights a newly created booking from route parameters', async () => {
    const { fixture, plannerService } = await setup({}, {
      hotelId: 'hotel-1',
      highlightBookingId: 'booking-1',
      checkInDate: '2026-05-10',
    });
    const component = fixture.componentInstance;

    expect(component.view).toBe('week');
    expect(component.highlightedBookingId).toBe('booking-1');
    expect(plannerService.planner).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      fromDate: '2026-05-10',
      toDate: '2026-05-16',
      view: 'week',
    }));
    expect(component.isHighlightedBooking(component.response.bookings[0])).toBe(true);
  });

  it('opens an in-rack quick reservation drawer before navigating to the full form', async () => {
    const { fixture, router, availabilitySearchService } = await setup();
    const component = fixture.componentInstance;
    const room = component.response.rooms.find(item => item.roomNumber === '102')!;

    component.openEmptyCell(room, '2026-05-11');

    expect(component.quickAction?.type).toBe('reservation');
    expect(component.quickAction?.room?.roomNumber).toBe('102');
    expect(component.quickAction?.status).toBe('Available');
    expect(component.quickAction?.totalAmount).toBe(5600);
    expect(availabilitySearchService.search).toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();

    component.openFullQuickActionForm();

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings/new'], {
      queryParams: {
        hotelId: 'hotel-1',
        roomId: 'room-102',
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        checkInDate: '2026-05-11',
        checkoutDate: '2026-05-12',
        preferredRoom: '102',
        adults: 1,
        children: 0,
        guestName: null,
        mobileNumber: null,
        email: null,
        notes: null,
        availabilityOptionId: 'availability-option-1',
      },
      state: {
        reservationTransition: 'slide-forward',
        reservationReturnTarget: {
          route: '/admin/front-office/bookings/planner',
          queryParams: {
            hotelId: 'hotel-1',
            date: '2026-05-11',
          },
        },
      },
    });
  });

  it('opens date-header create booking without preselecting a room type', async () => {
    const { fixture, router, availabilitySearchService } = await setup();
    const component = fixture.componentInstance;

    component.createBookingForDate('2026-05-31');

    expect(component.quickAction?.type).toBe('reservation');
    expect(component.quickAction?.room).toBeNull();
    expect(component.quickActionRoomTitle()).toBe('Deluxe');
    expect(component.quickAction?.status).toBe('Available');
    expect(availabilitySearchService.search).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-31',
      checkoutDate: '2026-06-01',
      adults: 1,
      children: 0,
      rooms: 1,
      roomTypeId: null,
      ratePlanId: null,
    });

    component.openFullQuickActionForm();

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings/new'], {
      queryParams: {
        hotelId: 'hotel-1',
        roomId: null,
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        checkInDate: '2026-05-31',
        checkoutDate: '2026-06-01',
        preferredRoom: null,
        adults: 1,
        children: 0,
        guestName: null,
        mobileNumber: null,
        email: null,
        notes: null,
        availabilityOptionId: 'availability-option-1',
      },
      state: {
        reservationTransition: 'slide-forward',
        reservationReturnTarget: {
          route: '/admin/front-office/bookings/planner',
          queryParams: {
            hotelId: 'hotel-1',
            date: '2026-05-31',
          },
        },
      },
    });
  });

  it('shows balance-aware day actions and room drawer context', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;
    const partialBooking = booking({ balanceAmount: 2500, paymentStatus: 'Partial' });
    const checkedInBooking = booking({ bookingStatus: 'CheckedIn' });
    const fullyPaidCheckedInBooking = booking({ bookingStatus: 'CheckedIn', paymentStatus: 'Paid', paidAmount: 10640, balanceAmount: 0 });

    expect(component.actionLabel(partialBooking, 'arrival')).toBe('Collect / Check-in');
    expect(component.actionLabel(partialBooking, 'departure')).toBe('Collect / Checkout');
    expect(component.actionLabel(checkedInBooking, 'arrival')).toBe('View');
    expect(component.canCollectPayment(fullyPaidCheckedInBooking)).toBe(false);
    expect(component.canCheckInBooking(fullyPaidCheckedInBooking)).toBe(false);
    expect(component.canCheckoutBooking(fullyPaidCheckedInBooking)).toBe(true);
    expect(component.canRoomMoveBooking(fullyPaidCheckedInBooking)).toBe(true);
    expect(component.canMarkNoShowBooking(fullyPaidCheckedInBooking)).toBe(false);

    component.response = plannerResponse({
      bookings: [
        booking(),
        booking({
          bookingId: 'booking-2',
          bookingNumber: 'BK-2026-000002',
          guestName: 'Neha Shah',
          checkInDate: '2026-05-14',
          checkoutDate: '2026-05-16',
        }),
      ],
    });
    component.openRoomDrawer(component.response.rooms[0]);

    expect(component.selectedRoom?.buildingName).toBe('A Wing');
    expect(component.selectedRoom?.currentGuestName).toBe('Raj Patel');
    expect(component.selectedRoom?.upcomingGuestName).toBe('Neha Shah');
  });

  it('keeps checked-in bookings out of pending arrivals', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;

    component.daySummary = {
      hotelId: 'hotel-1',
      date: '2026-05-10',
      summary: summary(),
      arrivals: [
        booking({ bookingId: 'arrival-1', bookingNumber: 'BK-ARR', bookingStatus: 'Confirmed' }),
        booking({ bookingId: 'checked-in-1', bookingNumber: 'BK-IN', bookingStatus: 'CheckedIn' }),
      ],
      departures: [
        booking({ bookingId: 'departure-1', bookingNumber: 'BK-DUE', bookingStatus: 'CheckedIn' }),
        booking({ bookingId: 'checked-out-1', bookingNumber: 'BK-OUT', bookingStatus: 'CheckedOut' }),
      ],
      inHouseGuests: [
        booking({ bookingId: 'in-house-1', bookingNumber: 'BK-IN', bookingStatus: 'CheckedIn' }),
        booking({ bookingId: 'reserved-1', bookingNumber: 'BK-RSV', bookingStatus: 'Confirmed' }),
      ],
      rooms: [],
    };

    expect(component.arrivals().map(item => item.bookingNumber)).toEqual(['BK-ARR']);
    expect(component.departures().map(item => item.bookingNumber)).toEqual(['BK-DUE']);
    expect(component.inHouseBookings().map(item => item.bookingNumber)).toEqual(['BK-IN']);
  });

  it('maps month summaries and drills into day view from a date cell', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;

    component.switchView('month');
    fixture.detectChanges();

    const cell = component.monthCells().find(item => item.date === '2026-05-10');
    expect(cell?.summary?.arrivals).toBe(8);

    component.openDay('2026-05-10');

    expect(component.view).toBe('day');
    expect(component.fromDate).toBe('2026-05-10');
    expect(component.toDate).toBe('2026-05-10');
  });

  it('opens month arrival details in a drawer without leaving month view', async () => {
    const { fixture, plannerService } = await setup();
    const component = fixture.componentInstance;

    component.switchView('month');
    fixture.detectChanges();
    plannerService.daySummary.mockClear();

    const arrivalsMetric = fixture.nativeElement.querySelector('.month-cell.has-activity .metric-arrivals') as HTMLButtonElement;
    arrivalsMetric.click();
    fixture.detectChanges();

    expect(component.view).toBe('month');
    expect(component.monthGuestList?.type).toBe('arrivals');
    expect(component.monthGuestList?.bookings.map(item => item.bookingNumber)).toEqual(['BK-2026-000001']);
    expect(plannerService.daySummary).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      date: '2026-05-10',
      view: 'day',
    }));
    expect(fixture.nativeElement.querySelector('.month-guest-drawer h2')?.textContent?.trim()).toBe('10 May 2026');
    expect(fixture.nativeElement.querySelector('.month-guest-card')?.textContent).toContain('Raj Patel');
  });

  it('deduplicates list bookings and routes all operational row actions', async () => {
    const { fixture, router, paymentService } = await setup({
      bookings: [
        booking({ balanceAmount: 2500, paymentStatus: 'PartiallyPaid' }),
        booking({ roomId: 'room-103', roomNumber: '103', balanceAmount: 2500, paymentStatus: 'PartiallyPaid' }),
        booking({
          bookingId: 'booking-2',
          bookingNumber: 'BK-2026-000002',
          guestName: 'Unassigned Guest',
          roomId: null,
          roomNumber: null,
        }),
      ],
    });
    const component = fixture.componentInstance;

    expect(component.listBookings().map(item => item.bookingId)).toEqual(['booking-1', 'booking-2']);

    const selected = component.listBookings()[0];
    component.viewBooking(selected);
    component.viewBookingAudit(selected);
    component.editBooking(selected);
    component.collectPayment(selected);
    component.checkIn(selected);
    component.checkout(selected);
    component.cancelBooking(selected);
    component.markNoShow(selected);
    component.focusBookingInPlanner(selected);

    const inHouse = booking({ bookingStatus: 'CheckedIn', paymentStatus: 'PartiallyPaid', balanceAmount: 2500 });
    component.roomMove(inHouse);
    component.openFolio(inHouse);
    component.postCharge(inHouse);

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'view']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'view'], { queryParams: { tab: 'audit' } });
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'edit']);
    expect(paymentService.summary).toHaveBeenCalledWith('booking-1');
    expect(component.selectedPaymentSummary?.bookingNumber).toBe('BK-2026-000001');
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'check-in']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'checkout']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'cancel']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/no-show-pending'], { queryParams: { bookingId: 'booking-1' } });
    expect(component.view).toBe('week');
    expect(component.highlightedBookingId).toBe('booking-1');
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/room-move'], { queryParams: { bookingId: 'booking-1' } });
    expect(router.navigate).toHaveBeenCalledWith(['/admin/billing/folios', 'booking-1']);
    expect(router.navigate).toHaveBeenCalledWith(['/admin/billing/post-charges'], { queryParams: { bookingId: 'booking-1' } });
    expect(component.canOpenFolio(inHouse)).toBe(true);
    expect(component.canPostCharge(inHouse)).toBe(true);
    expect(component.bookingListToneClass(inHouse)).toBe('tone-checked-in');
  });

  it('previews drag moves before applying a confirmed workflow', async () => {
    const { fixture, plannerService } = await setup();
    const component = fixture.componentInstance;
    const bookingToMove = component.response.bookings[0];
    const targetRoom = component.response.rooms.find(room => room.roomNumber === '102')!;
    const event = { preventDefault: vi.fn(), stopPropagation: vi.fn() } as unknown as DragEvent;

    component.draggingBooking = {
      booking: bookingToMove,
      originalRoomId: bookingToMove.roomId!,
      originalCheckInDate: bookingToMove.checkInDate,
      originalCheckoutDate: bookingToMove.checkoutDate,
    };

    component.dropBookingOnCell(event, targetRoom, '2026-05-12');

    expect(plannerService.movePreview).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      bookingId: 'booking-1',
      roomAssignmentId: 'assignment-1',
      fromRoomId: 'room-101',
      toRoomId: 'room-102',
      oldCheckInDate: '2026-05-10',
      oldCheckoutDate: '2026-05-12',
      newCheckInDate: '2026-05-12',
      newCheckoutDate: '2026-05-14',
      bookingRowVersion: 'row-version-1',
    });
    expect(plannerService.move).not.toHaveBeenCalled();
    expect(component.workflowDialog?.type).toBe('move');

    component.workflowDialog!.reason = 'Guest requested higher floor';
    component.applyWorkflowDialog();

    expect(plannerService.move).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      bookingId: 'booking-1',
      roomAssignmentId: 'assignment-1',
      toRoomId: 'room-102',
      newCheckInDate: '2026-05-12',
      newCheckoutDate: '2026-05-14',
      reason: 'Guest requested higher floor',
      bookingRowVersion: 'row-version-1',
      previewToken: 'preview-token',
    });
  });

  it('previews resize changes and opens empty-cell context actions', async () => {
    const { fixture, plannerService, router } = await setup();
    const component = fixture.componentInstance;
    const bookingToResize = component.response.bookings[0];
    const room = component.response.rooms.find(item => item.roomNumber === '102')!;
    const emptyCellEvent = { preventDefault: vi.fn(), stopPropagation: vi.fn(), clientX: 24, clientY: 48 } as unknown as MouseEvent;

    component.startBookingResize({ preventDefault: vi.fn(), stopPropagation: vi.fn(), clientX: 0 } as unknown as PointerEvent, bookingToResize, 'right');
    component.updateBookingResize({ clientX: 164 } as PointerEvent);
    component.finishBookingResize();

    expect(plannerService.resizePreview).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      bookingId: 'booking-1',
      roomAssignmentId: 'assignment-1',
      oldCheckInDate: '2026-05-10',
      oldCheckoutDate: '2026-05-12',
      newCheckInDate: '2026-05-10',
      newCheckoutDate: '2026-05-14',
      bookingRowVersion: 'row-version-1',
    });
    expect(plannerService.resize).not.toHaveBeenCalled();
    expect(component.workflowDialog?.type).toBe('resize');

    component.openEmptyCell(emptyCellEvent, room, '2026-05-11');
    expect(component.contextMenu?.type).toBe('empty');
    component.createReservationFromContext(true);

    expect(component.quickAction?.type).toBe('walk-in');
    expect(component.quickAction?.room?.roomId).toBe('room-102');
    expect(component.quickAction?.checkInDate).toBe('2026-05-11');
    expect(component.quickAction?.checkoutDate).toBe('2026-05-12');
    expect(component.quickAction?.status).toBe('Available');
    expect(router.navigate).not.toHaveBeenCalled();

    component.openFullQuickActionForm();

    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/walk-in'], {
      queryParams: {
        hotelId: 'hotel-1',
        roomId: 'room-102',
        roomTypeId: 'room-type-1',
        ratePlanId: 'rate-plan-1',
        checkInDate: '2026-05-11',
        checkoutDate: '2026-05-12',
        preferredRoom: '102',
        adults: 1,
        children: 0,
        guestName: null,
        mobileNumber: null,
        email: null,
        notes: null,
        availabilityOptionId: null,
      },
      state: {
        walkInTransition: 'drop-forward',
        walkInReturnTarget: {
          route: '/admin/front-office/bookings/planner',
          queryParams: {
            hotelId: 'hotel-1',
            date: '2026-05-11',
          },
        },
      },
    });
  });

  it('routes checked-in shorten-stay resize previews to checkout instead of planner apply', async () => {
    const { fixture, router, plannerService } = await setup();
    const component = fixture.componentInstance;

    component.workflowDialog = {
      type: 'resize',
      title: 'Resize Booking Preview',
      booking: booking({ bookingStatus: 'CheckedIn', guestName: 'Sham Kanse' }),
      currentLines: [],
      newLines: [],
      impactLines: [],
      warnings: ['Refund may be due after stay reduction.'],
      errors: ['Checked-in shorten stay must use early checkout.'],
      canApply: false,
      reason: 'Guest requested shorten stay',
      reasonPlaceholder: 'Example: Guest requested shorter stay',
      applyLabel: 'Apply Change',
      payload: {},
    };
    fixture.detectChanges();

    const primaryButton = fixture.nativeElement.querySelector('.workflow-actions .primary-btn') as HTMLButtonElement;
    expect(component.isEarlyCheckoutResizeDialog()).toBe(true);
    expect(primaryButton.textContent?.trim()).toBe('Open Checkout');

    primaryButton.click();

    expect(plannerService.resize).not.toHaveBeenCalled();
    expect(component.workflowDialog).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/admin/front-office/bookings', 'booking-1', 'checkout']);
  });

  it('saves direct calendar block, maintenance, and room status actions in the planner', async () => {
    const { fixture, housekeepingService, roomApiService, plannerService } = await setup();
    const component = fixture.componentInstance;
    const room = component.response.rooms.find(item => item.roomNumber === '102')!;
    const initialLoads = plannerService.planner.mock.calls.length;

    component.selectedDate = '2026-05-11';
    component.goBlockRoom(room);

    expect(component.directAction?.type).toBe('block-room');
    component.directAction!.blockReason = 'AC repair';
    component.applyDirectAction();

    expect(housekeepingService.createRoomBlock).toHaveBeenCalledWith('room-102', {
      hotelId: 'hotel-1',
      blockType: 'OutOfService',
      reason: 'AC repair',
      fromDate: '2026-05-11',
      toDate: '2026-05-12',
      description: null,
    });

    component.goMaintenance(room);
    expect(component.directAction?.type).toBe('maintenance-request');
    component.directAction!.issueType = 'Plumbing';
    component.directAction!.maintenanceDescription = 'Bathroom tap leakage';
    component.applyDirectAction();

    expect(housekeepingService.createMaintenanceRequest).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      roomId: 'room-102',
      issueType: 'Plumbing',
      priority: 'Normal',
      description: 'Bathroom tap leakage',
      createRoomBlock: true,
      blockType: 'OutOfService',
      fromDate: '2026-05-11',
      toDate: '2026-05-12',
      remarks: null,
    });

    component.goRoomStatus(room, 'Dirty');
    expect(component.directAction?.type).toBe('room-status');
    component.directAction!.statusReason = 'Marked dirty after inspection';
    component.applyDirectAction();

    expect(roomApiService.updateRoomStatuses).toHaveBeenCalledWith('hotel-1', {
      hotelId: 'hotel-1',
      roomIds: ['room-102'],
      housekeepingStatus: 'Dirty',
      maintenanceStatus: 'None',
      operationalStatus: 'Active',
      isAvailableForBooking: true,
      reason: 'Marked dirty after inspection',
      overrideAllowed: false,
    });
    expect(plannerService.planner.mock.calls.length).toBeGreaterThan(initialLoads);

    const blockedRoom = {
      ...component.response.rooms[0],
      roomId: 'room-105',
      roomNumber: '105',
      housekeepingStatus: 'Blocked',
      maintenanceStatus: 'OutOfService',
      isAvailableForBooking: false,
      canAssign: false,
    };

    expect(component.canOpenRoomBlockAction(blockedRoom)).toBe(false);
    component.goBlockRoom(blockedRoom);
    expect(component.directAction).toBeNull();
    expect(component.errorMessage).toContain('Room already has an active block');
  });

  it('runs day room rack actions for assign and send cleaning', async () => {
    const { fixture, housekeepingService, roomApiService } = await setup();
    const component = fixture.componentInstance;
    const room = component.response.rooms.find(item => item.roomNumber === '102')!;
    const event = { preventDefault: vi.fn(), stopPropagation: vi.fn() } as unknown as Event;

    component.selectedDate = '2026-05-11';
    component.runDayRoomAction(room, event);

    expect(component.quickAction?.type).toBe('reservation');
    expect(component.quickAction?.room?.roomNumber).toBe('102');
    expect(event.preventDefault).toHaveBeenCalled();
    expect(event.stopPropagation).toHaveBeenCalled();

    const dirtyRoom = {
      ...room,
      housekeepingStatus: 'Dirty',
      isAvailableForBooking: false,
      canAssign: false,
    };

    component.runDayRoomAction(dirtyRoom, event);
    expect(component.cleaningAction?.room.roomNumber).toBe('102');
    expect(component.cleaningAction?.targetHousekeepingStatus).toBe('InCleaning');

    component.cleaningAction!.reason = 'Guest checked out; room needs cleaning';
    component.applyCleaningAction();

    expect(housekeepingService.createTask).toHaveBeenCalledWith({
      hotelId: 'hotel-1',
      roomId: 'room-102',
      taskType: 'ManualCleaning',
      priority: 'Normal',
      scheduledDate: '2026-05-11',
      remarks: 'Guest checked out; room needs cleaning',
      taskStatus: 'Pending',
    });
    expect(housekeepingService.startTask).toHaveBeenCalledWith('task-1', { remarks: 'Guest checked out; room needs cleaning' });
    expect(roomApiService.updateRoomStatuses).not.toHaveBeenCalled();
  });

  it('loads booking modification history in the quick drawer', async () => {
    const { fixture, plannerService } = await setup();
    const component = fixture.componentInstance;

    component.openBookingDrawer(component.response.bookings[0]);
    fixture.detectChanges();

    expect(plannerService.modificationHistory).toHaveBeenCalledWith('booking-1', 'hotel-1');
    expect(component.selectedBookingHistory).toHaveLength(1);
    expect(component.bookingHistorySummary(component.selectedBookingHistory[0])).toContain('10 May 2026 to 12 May 2026 -> 10 May 2026 to 14 May 2026');
    expect(fixture.nativeElement.querySelector('.drawer-history-panel')?.textContent).toContain('Guest extended stay');
  });

  it('shows readable modification history errors instead of object placeholders', async () => {
    const { fixture, plannerService } = await setup();
    const component = fixture.componentInstance;
    plannerService.modificationHistory.mockReturnValue(throwError(() => ({
      error: {
        errors: {
          history: [{ message: 'Unable to load booking modification history.' }],
        },
      },
    })));

    component.openBookingDrawer(component.response.bookings[0]);
    fixture.detectChanges();

    const text = fixture.nativeElement.querySelector('.drawer-history-panel')?.textContent ?? '';
    expect(text).toContain('Unable to load booking modification history.');
    expect(text).not.toContain('[object Object]');
  });

  it('previews and applies split room stays through the controlled workflow', async () => {
    const { fixture, plannerService } = await setup();
    const component = fixture.componentInstance;
    const bookingToSplit = component.response.bookings[0];
    const initialLoads = plannerService.planner.mock.calls.length;

    (plannerService.splitPreview as any).mockReturnValue(of({
      canSplit: true,
      splitDate: '2026-05-11',
      segments: [
        { roomAssignmentId: 'assignment-1', roomNumber: '101', fromDate: '2026-05-10', toDate: '2026-05-11' },
        { roomAssignmentId: 'assignment-2', roomNumber: '102', fromDate: '2026-05-11', toDate: '2026-05-12' },
      ],
      priceImpact: 'NoChange',
      warnings: [],
      errors: [],
      previewToken: 'split-preview-token',
    }));

    component.openSplitWorkflow(bookingToSplit);
    expect(component.splitDialog?.newRoomId).toBe('room-102');
    component.splitDialog!.reason = 'Room maintenance required';
    component.previewSplitWorkflow();

    expect(plannerService.splitPreview).toHaveBeenCalledWith('booking-1', {
      hotelId: 'hotel-1',
      currentRoomAssignmentId: 'assignment-1',
      splitDate: '2026-05-11',
      newRoomId: 'room-102',
      reason: 'Room maintenance required',
      bookingRowVersion: 'row-version-1',
    });
    expect(component.workflowDialog?.type).toBe('split');
    expect(component.workflowDialog?.changes?.map(change => change.label)).toEqual(['Room Path', 'Move Date']);
    expect(component.workflowDialog?.impactItems?.map(item => item.label)).toEqual(['Segments', 'Price Impact', 'Target Room']);
    expect(component.workflowDialog?.impactItems?.[0].value).toBe('2 segments');

    component.applyWorkflowDialog();

    expect(plannerService.split).toHaveBeenCalledWith('booking-1', {
      hotelId: 'hotel-1',
      currentRoomAssignmentId: 'assignment-1',
      splitDate: '2026-05-11',
      newRoomId: 'room-102',
      reason: 'Room maintenance required',
      bookingRowVersion: 'row-version-1',
      previewToken: 'split-preview-token',
    });
    expect(plannerService.planner.mock.calls.length).toBeGreaterThan(initialLoads);
  });

  it('previews merge segments, keeps backend rejection visible, and applies confirmed merges', async () => {
    const splitSegments = [
      booking({ canMerge: true, checkoutDate: '2026-05-11' }),
      booking({
        bookingId: 'booking-1',
        roomAssignmentId: 'assignment-2',
        roomId: 'room-102',
        roomNumber: '102',
        checkInDate: '2026-05-11',
        checkoutDate: '2026-05-12',
        canMerge: true,
      }),
    ];
    const { fixture, plannerService } = await setup({ bookings: splitSegments });
    const component = fixture.componentInstance;

    (plannerService.mergePreview as any).mockReturnValueOnce(of({
      canMerge: false,
      mergedFromDate: '2026-05-10',
      mergedToDate: '2026-05-12',
      targetRoomNumber: '101',
      availabilityImpact: 'Conflict',
      priceImpact: 'NoChange',
      warnings: [],
      errors: ['Selected room segments are not adjacent.'],
      previewToken: 'blocked-merge-preview',
    }));

    component.openMergeWorkflow(component.response.bookings[0]);
    component.previewMergeWorkflow();

    expect(plannerService.mergePreview).toHaveBeenCalledWith('booking-1', {
      hotelId: 'hotel-1',
      assignmentIds: ['assignment-1', 'assignment-2'],
      targetRoomId: 'room-101',
      reason: '',
      bookingRowVersion: 'row-version-1',
    });
    expect(component.workflowDialog?.canApply).toBe(false);
    expect(component.workflowDialog?.errors).toContain('Selected room segments are not adjacent.');

    (plannerService.mergePreview as any).mockReturnValueOnce(of({
      canMerge: true,
      mergedFromDate: '2026-05-10',
      mergedToDate: '2026-05-12',
      targetRoomNumber: '101',
      availabilityImpact: 'Available',
      priceImpact: 'NoChange',
      warnings: [],
      errors: [],
      previewToken: 'merge-preview-token',
    }));

    component.closeWorkflowDialog();
    component.openMergeWorkflow(component.response.bookings[0]);
    component.mergeDialog!.reason = 'Same room available';
    component.previewMergeWorkflow();
    component.applyWorkflowDialog();

    expect(plannerService.merge).toHaveBeenCalledWith('booking-1', {
      hotelId: 'hotel-1',
      assignmentIds: ['assignment-1', 'assignment-2'],
      targetRoomId: 'room-101',
      reason: 'Same room available',
      bookingRowVersion: 'row-version-1',
      previewToken: 'merge-preview-token',
    });
  });

  it('keeps workflow controls accessible and touch-friendly in the rendered rack', async () => {
    const { fixture } = await setup();
    const component = fixture.componentInstance;

    fixture.detectChanges();
    const bar = fixture.nativeElement.querySelector('.booking-bar') as HTMLElement;
    expect(bar.getAttribute('draggable')).toBe('true');
    expect(bar.classList.contains('can-resize')).toBe(true);
    expect(fixture.nativeElement.querySelector('.resize-handle.left')?.getAttribute('aria-hidden')).toBe('true');
    expect(fixture.nativeElement.querySelector('.resize-handle.left')?.getAttribute('title')).toBe('Resize check-in date');
    expect(fixture.nativeElement.querySelector('.resize-handle.right')?.getAttribute('title')).toBe('Resize checkout date');
    expect(fixture.nativeElement.querySelectorAll('.booking-bar.can-resize .resize-handle')).toHaveLength(2);

    component.openBookingContext({ preventDefault: vi.fn(), stopPropagation: vi.fn(), clientX: 32, clientY: 64 } as unknown as MouseEvent, component.response.bookings[0]);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.rack-context-menu')?.getAttribute('aria-label')).toBe('Room rack actions');

    component.workflowDialog = {
      type: 'move',
      title: 'Move Booking Preview',
      booking: component.response.bookings[0],
      currentLines: [],
      newLines: [],
      impactLines: [],
      warnings: [],
      errors: [],
      canApply: true,
      reason: 'Guest request',
      applyLabel: 'Confirm Move',
      previewToken: 'preview-token',
      payload: {},
    };
    fixture.detectChanges();

    const dialog = fixture.nativeElement.querySelector('.workflow-modal') as HTMLElement;
    expect(dialog.getAttribute('role')).toBe('dialog');
    expect(dialog.getAttribute('aria-modal')).toBe('true');

    component.toggleFullView();
    fixture.detectChanges();

    expect(component.fullView).toBe(true);
    expect(fixture.nativeElement.classList.contains('planner-full-view-active')).toBe(true);
    expect(fixture.nativeElement.querySelector('.planner-page.full-view')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('.workflow-modal')).toBeTruthy();
  });
});

async function setup(
  overrides: Partial<BookingPlannerResponse> = {},
  routeParams: Record<string, string> = {},
  plannerOverlays: PlannerOverlay[] = [],
  overlayError = false,
  permissions: string[] = ['planner.overlay.view']
) {
  TestBed.resetTestingModule();
  const router = { navigate: vi.fn() };
  const authService = {
    hasAnyPermission: vi.fn((permission: string | readonly string[]) => {
      const values = Array.isArray(permission) ? permission : [permission];
      return values.some(value => permissions.some(granted => granted.toLowerCase() === value.toLowerCase()));
    }),
  };
  const plannerService = {
    planner: vi.fn((_hotelId: string, query: { fromDate: string; toDate: string; view: BookingPlannerResponse['view'] }) =>
      of(plannerResponse({ fromDate: query.fromDate, toDate: query.toDate, view: query.view, ...overrides }))
    ),
    daySummary: vi.fn(() => of({
      hotelId: 'hotel-1',
      date: '2026-05-10',
      summary: summary(),
      arrivals: [booking()],
      departures: [booking()],
      inHouseGuests: [booking()],
      rooms: [
        {
          ...room('101'),
          currentBookingId: 'booking-1',
          currentBookingNumber: 'BK-2026-000001',
          currentGuestName: 'Raj Patel',
          currentCheckoutDate: '2026-05-12',
          upcomingBookingId: 'booking-2',
          upcomingBookingNumber: 'BK-2026-000002',
          upcomingGuestName: 'Neha Shah',
          upcomingCheckInDate: '2026-05-14',
        },
      ],
    })),
    movePreview: vi.fn(() => of({ canMove: true, requiresConfirmation: true, requiresManagerApproval: false, movementType: 'RoomChange', oldTotalAmount: 10640, newTotalAmount: 10640, differenceAmount: 0, paymentImpact: 'NoChange', inventoryImpact: 'Available', warnings: [], errors: [], previewToken: 'preview-token' })),
    move: vi.fn(() => of({ success: true, message: 'Booking moved successfully.', data: { bookingId: 'booking-1', bookingNumber: 'BK-2026-000001', newRoomNumber: '102', newCheckInDate: '2026-05-12', newCheckoutDate: '2026-05-14', newGrandTotal: 10640, paymentStatus: 'Paid', bookingRowVersion: 'row-version-2' } })),
    resizePreview: vi.fn(() => of({ canResize: true, resizeType: 'ExtendStay', oldNights: 2, newNights: 4, oldTotalAmount: 10640, newTotalAmount: 21280, differenceAmount: 10640, inventoryAvailable: true, paymentImpact: 'BalanceIncreased', warnings: [], errors: [], previewToken: 'preview-token' })),
    resize: vi.fn(() => of({ success: true, message: 'Booking dates updated successfully.', data: { bookingId: 'booking-1', bookingNumber: 'BK-2026-000001', newCheckInDate: '2026-05-10', newCheckoutDate: '2026-05-14', newNights: 4, newGrandTotal: 21280, paymentStatus: 'PartiallyPaid', bookingRowVersion: 'row-version-2' } })),
    quickView: vi.fn(() => of({ bookingId: 'booking-1', bookingNumber: 'BK-2026-000001', guestName: 'Raj Patel', bookingStatus: 'Confirmed', paymentStatus: 'Paid', checkInDate: '2026-05-10', checkoutDate: '2026-05-12', balanceAmount: 0, bookingRowVersion: 'row-version-1', allowedActions: ['QuickView'] })),
    modificationHistory: vi.fn(() => of([
      {
        id: 'history-1',
        hotelId: 'hotel-1',
        bookingId: 'booking-1',
        actionType: 'Resize',
        oldValueJson: '{"checkInDate":"2026-05-10","checkoutDate":"2026-05-12","grandTotalAmount":10640}',
        newValueJson: '{"checkInDate":"2026-05-10","checkoutDate":"2026-05-14","grandTotalAmount":21280,"paymentStatus":"PartiallyPaid"}',
        reason: 'Guest extended stay',
        modifiedBy: 'user-1',
        modifiedByName: 'Admin AtithiSuite',
        modifiedOnUtc: '2026-05-28T09:00:00Z',
      },
    ])),
    splitPreview: vi.fn(() => of({ canSplit: true, splitDate: '2026-05-11', segments: [], priceImpact: 'NoChange', warnings: [], errors: [], previewToken: 'preview-token' })),
    split: vi.fn(() => of({ success: true, message: 'Room stay split successfully.', segments: [] })),
    mergePreview: vi.fn(() => of({ canMerge: true, mergedFromDate: '2026-05-10', mergedToDate: '2026-05-12', targetRoomNumber: '101', availabilityImpact: 'Available', priceImpact: 'NoChange', warnings: [], errors: [], previewToken: 'preview-token' })),
    merge: vi.fn(() => of({ success: true, message: 'Room segments merged successfully.', segment: { roomAssignmentId: 'assignment-1', roomNumber: '101', fromDate: '2026-05-10', toDate: '2026-05-12' } })),
  };
  const demandCalendarService = {
    plannerOverlays: vi.fn((_hotelId: string, query: { fromDate: string; toDate: string }) =>
      overlayError
        ? throwError(() => ({ error: { message: 'Overlay service down' } }))
        : of({
            hotelId: 'hotel-1',
            fromDate: query.fromDate,
            toDate: query.toDate,
            overlays: plannerOverlays,
          })
    ),
  };
  const paymentService = {
    summary: vi.fn((bookingId: string) => of(paymentSummary({ bookingId }))),
    receipt: vi.fn((paymentId: string) => of(paymentReceipt({ paymentId }))),
  };
  const walkInService = {
    checkAvailability: vi.fn(() => of({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-11',
      checkoutDate: '2026-05-12',
      nights: 1,
      roomTypeId: 'room-type-1',
      ratePlanId: 'rate-plan-1',
      availableRooms: [
        {
          roomId: 'alternate-room-key',
          roomNumber: '102',
          roomTypeId: 'room-type-1',
          roomTypeName: 'Deluxe',
          floorName: 'First Floor',
          housekeepingStatus: 'Clean',
          occupancyStatus: 'Vacant',
          maintenanceStatus: 'None',
        },
      ],
      message: 'Assignable rooms loaded successfully.',
    })),
  };
  const availabilitySearchService = {
    search: vi.fn(() => of({
      hotelId: 'hotel-1',
      checkInDate: '2026-05-11',
      checkoutDate: '2026-05-12',
      nights: 1,
      roomsRequested: 1,
      adults: 1,
      children: 0,
      currencyCode: 'INR',
      promo: null,
      items: [
        {
          optionId: 'availability-option-1',
          hotelId: 'hotel-1',
          roomTypeId: 'room-type-1',
          roomTypeName: 'Deluxe',
          ratePlanId: 'rate-plan-1',
          ratePlanName: 'Best Available Rate',
          availableRooms: 1,
          baseRate: 5000,
          tax: 600,
          discount: 0,
          totalAmount: 5600,
          currencyCode: 'INR',
          nightlyBreakdown: [],
          selection: {} as any,
        },
      ],
      message: 'Available.',
    })),
  };
  const housekeepingService = {
    createTask: vi.fn(() => of({ success: true, message: 'Housekeeping task created.', data: { id: 'task-1' } })),
    startTask: vi.fn(() => of({ success: true, message: 'Housekeeping task started.', data: { id: 'task-1' } })),
    createRoomBlock: vi.fn(() => of({ success: true, message: 'Room blocked.', data: {} })),
    createMaintenanceRequest: vi.fn(() => of({ success: true, message: 'Maintenance request created.', data: {} })),
  };
  const roomApiService = {
    listFloors: vi.fn(() => of({ items: [{ id: 1, name: 'First Floor' }] })),
    updateRoomStatuses: vi.fn(() => of({
      requestedCount: 1,
      updatedCount: 1,
      skippedCount: 0,
      updatedRooms: [{ roomId: 'room-102', roomNumber: '102' }],
      skippedRooms: [],
    })),
  };

  await TestBed.configureTestingModule({
    imports: [BookingPlannerPageComponent],
    providers: [
      { provide: Router, useValue: router },
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(routeParams) } } },
      { provide: AuthService, useValue: authService },
      { provide: BookingPlannerService, useValue: plannerService },
      { provide: DemandCalendarService, useValue: demandCalendarService },
      { provide: BookingPaymentService, useValue: paymentService },
      { provide: WalkInBookingService, useValue: walkInService },
      { provide: AvailabilitySearchService, useValue: availabilitySearchService },
      { provide: HousekeepingMaintenanceService, useValue: housekeepingService },
      {
        provide: RateInventoryService,
        useValue: {
          listHotels: vi.fn(() => of([{ id: 'hotel-1', name: 'Atithi Grand Pune' }])),
          listRoomTypeLookups: vi.fn(() => of([{ id: 'room-type-1', name: 'Deluxe' }])),
          listRatePlanLookups: vi.fn(() => of([{ id: 'rate-plan-1', name: 'Best Available Rate' }])),
        },
      },
      {
        provide: SourceChannelService,
        useValue: { listBookingSources: vi.fn(() => of({ items: [] })) },
      },
      {
        provide: RoomApiService,
        useValue: roomApiService,
      },
      {
        provide: TranslationService,
        useValue: {
          translateOrDefault: (_key: string, fallback: string) => fallback,
          activeLanguage: () => 'en-IN',
        },
      },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(BookingPlannerPageComponent);
  fixture.componentInstance.selectedDate = '2026-05-10';
  fixture.detectChanges();
  fixture.detectChanges();
  const shellFilters = TestBed.inject(ShellTopFilterDrawerService);
  router.navigate.mockClear();
  return { fixture, router, authService, plannerService, demandCalendarService, paymentService, walkInService, availabilitySearchService, housekeepingService, roomApiService, shellFilters };
}

function demandOverlays(): PlannerOverlay[] {
  return [
    {
      overlayId: 'overlay-event-1',
      date: '2026-05-10',
      fromDate: null,
      toDate: null,
      overlayType: 'Event',
      title: 'Cricket Match',
      titleLocal: null,
      holidayType: 'CustomHotelEvent',
      seasonType: null,
      demandLevel: 'Peak',
      displayColor: '#EDE9FE',
      iconName: 'calendar-star',
      priority: 420,
      isRateImpact: true,
      minimumStay: null,
      rateRuleSummary: null,
      tooltip: 'Local stadium event.',
      source: 'PUNE_EVENTS_2026',
    },
    {
      overlayId: 'overlay-season-1',
      date: null,
      fromDate: '2026-05-10',
      toDate: '2026-05-12',
      overlayType: 'Season',
      title: 'Diwali Peak',
      titleLocal: null,
      holidayType: null,
      seasonType: 'PeakSeason',
      demandLevel: 'Peak',
      displayColor: '#F8D7DA',
      iconName: 'trending-up',
      priority: 400,
      isRateImpact: true,
      minimumStay: 2,
      rateRuleSummary: 'PercentageIncrease 30.00; approval Approved; min stay 2; stop sell; CTA; CTD',
      tooltip: 'Diwali Peak | Type: PeakSeason | Demand: Peak',
      source: 'DIWALI_PEAK',
    },
    {
      overlayId: 'overlay-holiday-1',
      date: '2026-05-10',
      fromDate: null,
      toDate: null,
      overlayType: 'Holiday',
      title: 'Independence Day',
      titleLocal: null,
      holidayType: 'NationalHoliday',
      seasonType: null,
      demandLevel: 'High',
      displayColor: '#FFF3CD',
      iconName: 'flag',
      priority: 300,
      isRateImpact: true,
      minimumStay: null,
      rateRuleSummary: null,
      tooltip: 'National holiday.',
      source: 'IN_NATIONAL_2026',
    },
    {
      overlayId: null,
      date: '2026-05-10',
      fromDate: null,
      toDate: null,
      overlayType: 'Weekend',
      title: 'Weekend',
      titleLocal: null,
      holidayType: null,
      seasonType: null,
      demandLevel: 'Normal',
      displayColor: '#F1F5F9',
      iconName: 'calendar-days',
      priority: 100,
      isRateImpact: false,
      minimumStay: null,
      rateRuleSummary: null,
      tooltip: 'Weekend demand marker.',
      source: 'ComputedWeekend',
    },
  ];
}

function plannerResponse(overrides: Partial<BookingPlannerResponse> = {}): BookingPlannerResponse {
  return {
    hotelId: 'hotel-1',
    fromDate: '2026-05-10',
    toDate: '2026-05-16',
    view: 'week',
    rooms: [room('101'), room('102')],
    bookings: [booking()],
    roomBlocks: [],
    maintenanceBlocks: [
      {
        id: 'block-1',
        roomId: 'room-103',
        roomNumber: '103',
        blockType: 'Maintenance',
        reason: 'AC repair',
        description: null,
        fromDate: '2026-05-10',
        toDate: '2026-05-12',
        blockStatus: 'Active',
      },
    ],
    dailySummaries: [
      {
        businessDate: '2026-05-10',
        totalBookings: 12,
        arrivals: 8,
        departures: 5,
        inHouse: 42,
        availableRooms: 14,
        occupancyPercentage: 78,
        revenue: 125000,
      },
    ],
    summary: summary(),
    ...overrides,
  };
}

function room(roomNumber: string) {
  return {
    roomId: `room-${roomNumber}`,
    roomNumber,
    roomTypeId: 'room-type-1',
    roomTypeName: 'Deluxe',
    bedTypeCode: 'TWIN',
    buildingId: 10,
    buildingName: 'A Wing',
    floorId: 1,
    floorName: 'First Floor',
    occupancyStatus: 'Vacant',
    housekeepingStatus: 'Clean',
    maintenanceStatus: 'None',
    operationalStatus: 'Active',
    isAvailableForBooking: true,
    canAssign: true,
  };
}

function booking(overrides: Partial<BookingPlannerBooking> = {}): BookingPlannerBooking {
  return {
    bookingId: 'booking-1',
    bookingRoomLineId: 'line-1',
    roomAssignmentId: 'assignment-1',
    bookingNumber: 'BK-2026-000001',
    guestName: 'Raj Patel',
    mobileNumber: '9876543210',
    roomId: 'room-101',
    roomNumber: '101',
    roomTypeId: 'room-type-1',
    roomTypeName: 'Deluxe',
    checkInDate: '2026-05-10',
    checkoutDate: '2026-05-12',
    nights: 2,
    bookingStatus: 'Confirmed',
    paymentStatus: 'Paid',
    grandTotalAmount: 10640,
    paidAmount: 10640,
    balanceAmount: 0,
    bookingSourceId: 1,
    bookingSourceName: 'Direct',
    bookingType: 'Individual',
    specialRequest: 'Late arrival',
    expectedArrivalTime: '14:00:00',
    assignmentStatus: 'Assigned',
    bookingRowVersion: 'row-version-1',
    canDrag: true,
    canResize: true,
    canSplit: true,
    canMerge: false,
    ...overrides,
  };
}

function summary(): BookingPlannerSummary {
  return {
    arrivals: 8,
    departures: 5,
    inHouse: 42,
    availableRooms: 14,
    blockedRooms: 1,
    maintenanceRooms: 1,
    occupancyPercentage: 78,
    revenue: 125000,
  };
}

function paymentSummary(overrides: Partial<PaymentSummary> = {}): PaymentSummary {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'BK-2026-000001',
    hotelId: 'hotel-1',
    hotelName: 'Atithi Grand Pune',
    guestName: 'Raj Patel',
    mobileNumber: '9876543210',
    checkInDate: '2026-05-10',
    checkoutDate: '2026-05-12',
    bookingStatus: 'CheckedIn',
    paymentStatus: 'PartiallyPaid',
    currencyCode: 'INR',
    grandTotalAmount: 10640,
    paidAmount: 8000,
    balanceAmount: 2640,
    refundDueAmount: 0,
    rowVersion: 'row-version-1',
    ...overrides,
  };
}

function paymentReceipt(overrides: Partial<PaymentReceipt> = {}): PaymentReceipt {
  return {
    paymentId: 'payment-1',
    receiptNumber: 'RCT-1',
    receiptType: 'Payment',
    bookingNumber: 'BK-2026-000001',
    guestName: 'Raj Patel',
    hotelName: 'Atithi Grand Pune',
    amount: 2640,
    currencyCode: 'INR',
    paymentType: 'BalancePayment',
    paymentDirection: 'In',
    paymentMode: 'Cash',
    paymentMethodName: 'Cash',
    transactionReference: null,
    gatewayTransactionId: null,
    paidOnUtc: '2026-05-20T10:00:00Z',
    remarks: null,
    isTaxInvoice: false,
    ...overrides,
  };
}
