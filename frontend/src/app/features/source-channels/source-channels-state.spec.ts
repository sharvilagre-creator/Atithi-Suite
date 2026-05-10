import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { BookingSourcePageComponent } from './booking-source-page.component';
import { TravelAgentPageComponent } from './travel-agent-page.component';

describe('Source & Channels state preservation', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('hydrates and syncs booking source list state from query params', async () => {
    const service = bookingService();
    const router = { navigate: vi.fn() };
    await TestBed.configureTestingModule({
      imports: [BookingSourcePageComponent],
      providers: [
        { provide: SourceChannelService, useValue: service },
        { provide: ActivatedRoute, useValue: routeStub({ search: 'web', sourceType: 'Website', status: 'Active', page: '2', size: '50' }) },
        { provide: Router, useValue: router },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(BookingSourcePageComponent);
    fixture.detectChanges();

    expect(service.listBookingSources).toHaveBeenCalledWith(expect.objectContaining({
      page: 2,
      size: 50,
      search: 'web',
      sourceType: 'Website',
      status: 'Active',
    }));
    expect(router.navigate).toHaveBeenCalledWith([], expect.objectContaining({
      queryParams: expect.objectContaining({ search: 'web', sourceType: 'Website', status: 'Active', page: 2, size: 50 }),
      replaceUrl: true,
    }));
  });

  it('preserves travel agent tab filters and paging through page changes', async () => {
    const service = travelAgentService();
    await TestBed.configureTestingModule({
      imports: [TravelAgentPageComponent],
      providers: [
        { provide: SourceChannelService, useValue: service },
        { provide: ActivatedRoute, useValue: routeStub({ hotelId: 'hotel-1', search: 'booking', agentType: 'OTA', status: 'Active', page: '2', size: '20' }) },
        { provide: Router, useValue: { navigate: vi.fn() } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(TravelAgentPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.changePage({ pageIndex: 2, pageSize: 50 });

    expect(service.listTravelAgents).toHaveBeenLastCalledWith('hotel-1', expect.objectContaining({
      page: 3,
      size: 50,
      search: 'booking',
      agentType: 'OTA',
      status: 'Active',
    }));
  });

  it('keeps booking source draft values visible after validation failures', async () => {
    const service = bookingService();
    service.createBookingSource.mockReturnValue(throwError(() => ({
      error: {
        message: 'Unable to save booking source.',
        errors: { bookingSourceCode: ['Booking source code already exists.'] },
      },
    })));
    await TestBed.configureTestingModule({
      imports: [BookingSourcePageComponent],
      providers: [
        { provide: SourceChannelService, useValue: service },
        { provide: ActivatedRoute, useValue: routeStub() },
        { provide: Router, useValue: { navigate: vi.fn() } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(BookingSourcePageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.openDialog();
    component.draft = {
      bookingSourceCode: 'MOBILE_APP',
      bookingSourceName: 'Mobile App',
      sourceType: 'Mobile',
      commissionApplicable: true,
      defaultCommissionType: 'Percentage',
      defaultCommissionValue: 5,
      externalSourceCode: 'MOBILE',
      displayOrder: 2,
      status: 'Active',
    };
    component.markDialogDirty();
    component.save();

    expect(component.dialogOpen).toBe(true);
    expect(component.draft.bookingSourceCode).toBe('MOBILE_APP');
    expect(component.fieldError('bookingSourceCode')).toBe('Booking source code already exists.');
  });
});

function routeStub(params: Record<string, string> = {}) {
  return { snapshot: { queryParamMap: convertToParamMap(params) } };
}

function bookingService() {
  return {
    getLookups: vi.fn(() => of({
      sourceTypes: ['Direct', 'Website', 'Mobile'],
      agentTypes: [],
      commissionTypes: ['None', 'Percentage'],
      statuses: ['Active', 'Inactive'],
      hotels: [],
    })),
    listBookingSources: vi.fn(() => of({ items: [], totalCount: 0, page: 1, size: 20, pageSize: 20 })),
    createBookingSource: vi.fn(() => of({})),
    updateBookingSource: vi.fn(() => of(null)),
    deleteBookingSource: vi.fn(() => of(null)),
  };
}

function travelAgentService() {
  return {
    getLookups: vi.fn(() => of({
      sourceTypes: [],
      agentTypes: ['TravelAgent', 'OTA'],
      commissionTypes: ['None', 'Percentage'],
      statuses: ['Active', 'Inactive'],
      hotels: [{ id: 'hotel-1', code: 'HTL', name: 'Atithi Test Hotel', status: 'Active' }],
    })),
    listTravelAgents: vi.fn(() => of({ items: [], totalCount: 0, page: 1, size: 20, pageSize: 20 })),
    createTravelAgent: vi.fn(() => of({})),
    updateTravelAgent: vi.fn(() => of(null)),
    deleteTravelAgent: vi.fn(() => of(null)),
  };
}
