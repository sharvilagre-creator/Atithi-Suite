import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { ShellTopFilterDrawerService } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { BookingSourcePageComponent } from './booking-source-page.component';
import { SourceChannelUnsavedChangesService } from './source-channel-unsaved-changes.service';

describe('BookingSourcePageComponent', () => {
  let fixture: ComponentFixture<BookingSourcePageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = sourceChannelService();
    await TestBed.configureTestingModule({
      imports: [BookingSourcePageComponent],
      providers: [
        { provide: SourceChannelService, useValue: service },
        ShellTopFilterDrawerService,
        { provide: ActivatedRoute, useValue: routeStub() },
        { provide: Router, useValue: { navigate: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BookingSourcePageComponent);
    fixture.detectChanges();
  });

  it('moves booking source filters except search into the top drawer', () => {
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('input[type="search"]')).not.toBeNull();
    expect(fixture.nativeElement.querySelectorAll('header.source-channel-toolbar select').length).toBe(0);
    expect(shellFilters.fields().map(field => field.id)).toEqual(['sourceType', 'status']);

    shellFilters.setFilter('sourceType', 'Website');
    shellFilters.setFilter('status', 'Inactive');
    shellFilters.applyFilters();

    expect(service['listBookingSources']).toHaveBeenLastCalledWith(expect.objectContaining({
      page: 1,
      sourceType: 'Website',
      status: 'Inactive',
    }));
  });

  it('renders requested grid columns', () => {
    const headers = Array.from(fixture.nativeElement.querySelectorAll('th') as NodeListOf<HTMLElement>).map(item => item.textContent.trim());

    expect(headers).toEqual([
      'Booking Source Code',
      'Booking Source Name',
      'Source Type',
      'Commission Applicable',
      'Display Order',
      'Status',
      'Actions',
    ]);
  });

  it('renders form fields, required indicators, and requested values', () => {
    fixture.componentInstance.openDialog();
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    const options = Array.from(fixture.nativeElement.querySelectorAll('option') as NodeListOf<HTMLElement>).map(item => item.textContent.trim());

    expect(text).toContain('Booking Source Code *');
    expect(text).toContain('Booking Source Name *');
    expect(text).toContain('Source Type *');
    expect(text).toContain('Commission Applicable *');
    expect(text).toContain('Default Commission Type');
    expect(text).toContain('Default Commission Value');
    expect(text).toContain('External Source Code');
    expect(options).toEqual(expect.arrayContaining(['Direct', 'OTA', 'Agent', 'Corporate', 'Internal', 'Mobile', 'Website']));
    expect(options).toEqual(expect.arrayContaining(['None', 'Percentage', 'FixedAmount', 'PerBooking', 'PerNight']));
  });

  it('shows field-level validation messages without clearing the draft', () => {
    const component = fixture.componentInstance;
    component.openDialog();
    component.draft.bookingSourceCode = 'MOBILE_APP';
    component.fieldErrors = { bookingSourceCode: ['Booking source code already exists.'] };
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Booking source code already exists.');
    expect(component.draft.bookingSourceCode).toBe('MOBILE_APP');
  });

  it('confirms before deleting a booking source', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);

    fixture.componentInstance.remove(fixture.componentInstance.rows[0]);

    expect(window.confirm).toHaveBeenCalledWith('Delete booking source WEBSITE?');
    expect(service['deleteBookingSource']).toHaveBeenCalledWith(1);
  });

  it('publishes dirty state for tab navigation warnings', () => {
    const unsaved = TestBed.inject(SourceChannelUnsavedChangesService);

    fixture.componentInstance.openDialog();
    fixture.componentInstance.markDialogDirty();

    expect(unsaved.hasUnsavedChanges()).toBe(true);
  });
});

function routeStub(params: Record<string, string> = {}) {
  return { snapshot: { queryParamMap: convertToParamMap(params) } };
}

function sourceChannelService() {
  return {
    getLookups: vi.fn(() => of({
      sourceTypes: ['Direct', 'OTA', 'Agent', 'Corporate', 'Internal', 'Mobile', 'Website'],
      agentTypes: ['TravelAgent', 'OTA'],
      commissionTypes: ['None', 'Percentage', 'FixedAmount', 'PerBooking', 'PerNight'],
      statuses: ['Active', 'Inactive'],
      hotels: [],
    })),
    listBookingSources: vi.fn(() => of({
      items: [{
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
      }],
      totalCount: 1,
      page: 1,
      size: 20,
      pageSize: 20,
    })),
    createBookingSource: vi.fn(() => of({})),
    updateBookingSource: vi.fn(() => of(null)),
    deleteBookingSource: vi.fn(() => of(null)),
  };
}
