import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { BookingSourcePageComponent } from './booking-source-page.component';
import { TravelAgentPageComponent } from './travel-agent-page.component';

describe('Source & Channels error handling', () => {
  afterEach(() => TestBed.resetTestingModule());

  it('shows failed booking source load errors and allows retry', async () => {
    const service = bookingService();
    service.listBookingSources
      .mockReturnValueOnce(throwError(() => new Error('load failed')))
      .mockReturnValueOnce(of({ items: [bookingSource()], totalCount: 1, page: 1, size: 20, pageSize: 20 }));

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

    expect(component.error).toBe('Unable to load booking sources.');

    component.load();

    expect(component.error).toBe('');
    expect(component.rows.map(row => row.bookingSourceCode)).toEqual(['WEBSITE']);
  });

  it('keeps booking source dialog values visible after failed save', async () => {
    const service = bookingService();
    service.createBookingSource.mockReturnValue(throwError(() => ({
      error: {
        message: 'Validation failed.',
        errors: { defaultCommissionValue: ['Commission value is required.'] },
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
    component.draft.bookingSourceCode = 'MOBILE_APP';
    component.draft.defaultCommissionType = 'Percentage';
    component.markDialogDirty();

    component.save();

    expect(component.dialogOpen).toBe(true);
    expect(component.draft.bookingSourceCode).toBe('MOBILE_APP');
    expect(component.saveError).toBe('Validation failed.');
    expect(component.fieldError('defaultCommissionValue')).toBe('Commission value is required.');
  });

  it('shows booking source delete errors after confirmation', async () => {
    const service = bookingService();
    service.deleteBookingSource.mockReturnValue(throwError(() => new Error('delete failed')));
    vi.spyOn(window, 'confirm').mockReturnValue(true);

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

    fixture.componentInstance.remove(fixture.componentInstance.rows[0]);

    expect(fixture.componentInstance.error).toBe('Unable to delete booking source.');
  });

  it('keeps travel agent dialog values visible after failed save', async () => {
    const service = travelAgentService();
    service.createTravelAgent.mockReturnValue(throwError(() => ({
      error: {
        message: 'Unable to save travel agent or OTA.',
        errors: { contactEmail: ['Contact email must be a valid email address.'] },
      },
    })));

    await TestBed.configureTestingModule({
      imports: [TravelAgentPageComponent],
      providers: [
        { provide: SourceChannelService, useValue: service },
        { provide: ActivatedRoute, useValue: routeStub() },
        { provide: Router, useValue: { navigate: vi.fn() } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(TravelAgentPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    component.openDialog();
    component.draft.agentCode = 'OTA-BOOKING';
    component.draft.contactEmail = 'not-an-email';
    component.markDialogDirty();

    component.save();

    expect(component.dialogOpen).toBe(true);
    expect(component.draft.agentCode).toBe('OTA-BOOKING');
    expect(component.saveError).toBe('Unable to save travel agent or OTA.');
    expect(component.fieldError('contactEmail')).toBe('Contact email must be a valid email address.');
  });
});

function routeStub() {
  return { snapshot: { queryParamMap: convertToParamMap({}) } };
}

function bookingSource() {
  return {
    id: 1,
    bookingSourceCode: 'WEBSITE',
    bookingSourceName: 'Website',
    sourceType: 'Website',
    commissionApplicable: false,
    defaultCommissionType: 'None',
    defaultCommissionValue: 0,
    externalSourceCode: 'WEB',
    displayOrder: 1,
    status: 'Active',
  };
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
    listBookingSources: vi.fn(() => of({ items: [bookingSource()], totalCount: 1, page: 1, size: 20, pageSize: 20 })),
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
