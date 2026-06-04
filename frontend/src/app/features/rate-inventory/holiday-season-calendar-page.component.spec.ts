import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { DemandCalendarService } from '../../core/services/demand-calendar.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import { HolidaySeasonCalendarPageComponent } from './holiday-season-calendar-page.component';

describe('HolidaySeasonCalendarPageComponent', () => {
  it('renders holiday calendar tabs and loaded calendar data', async () => {
    const { fixture } = await setup();

    expect(fixture.nativeElement.textContent).toContain('Holiday Calendars');
    expect(fixture.nativeElement.textContent).toContain('Holiday Dates');
    expect(fixture.nativeElement.textContent).toContain('Hotel Mapping');
    expect(fixture.nativeElement.textContent).toContain('Import Holidays');
    expect(fixture.nativeElement.textContent).toContain('Seasons');
    expect(fixture.nativeElement.textContent).toContain('Rate Rules');
    expect(fixture.nativeElement.textContent).toContain('India National 2026');
  });

  it('normalizes calendar code before saving a new calendar', async () => {
    const { fixture, demandCalendarService } = await setup();
    const component = fixture.componentInstance;

    component.calendarDraft = {
      calendarCode: 'pune_events_2026',
      calendarName: 'Pune Events 2026',
      countryCode: 'IN',
      stateCode: 'Maharashtra',
      cityName: 'Pune',
      calendarScope: 'City',
      yearNumber: 2026,
      isSystemCalendar: false,
      status: 'Active',
    };

    component.saveCalendar();

    expect(demandCalendarService.createHolidayCalendar).toHaveBeenCalledWith(expect.objectContaining({
      calendarCode: 'PUNE_EVENTS_2026',
      calendarName: 'Pune Events 2026',
    }));
  });

  it('parses import rows and shows review results', async () => {
    const { fixture, demandCalendarService } = await setup();
    const component = fixture.componentInstance;
    component.activeTab = 'import';
    component.importText = '2026-08-15,Independence Day,NationalHoliday,High,true,true,#FFF3CD,National holiday';

    component.importRows();
    fixture.detectChanges();

    expect(demandCalendarService.importHolidayCalendarItems).toHaveBeenCalledWith('calendar-1', expect.objectContaining({
      rows: [expect.objectContaining({
        rowNumber: 1,
        holidayDate: '2026-08-15',
        holidayName: 'Independence Day',
        isPublicHoliday: true,
        isRateImpact: true,
      })],
    }));
    expect(fixture.nativeElement.textContent).toContain('Import staged for review.');
  });

  it('normalizes season code and saves a season for the selected hotel', async () => {
    const { fixture, demandCalendarService } = await setup();
    const component = fixture.componentInstance;
    component.activeTab = 'seasons';
    component.seasonDraft = {
      seasonCode: 'year_end_peak',
      seasonName: 'Year End Peak',
      seasonNameLocal: '',
      seasonType: 'PeakSeason',
      demandLevel: 'Peak',
      displayColor: '#F8D7DA',
      iconName: 'trending-up',
      isRateImpact: true,
      status: 'Active',
    };

    component.saveSeason();

    expect(demandCalendarService.createSeason).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      seasonCode: 'YEAR_END_PEAK',
      seasonName: 'Year End Peak',
    }));
  });

  it('submits, approves, and applies season rate rules from the rules tab', async () => {
    const { fixture, demandCalendarService } = await setup();
    const component = fixture.componentInstance;
    component.activeTab = 'rules';
    const rule = component.rateRules[0];
    vi.spyOn(window, 'confirm').mockReturnValue(true);

    component.submitRateRule({ ...rule, approvalStatus: 'Draft' });
    component.approveRateRule({ ...rule, approvalStatus: 'PendingApproval' });
    component.applyRateRule({ ...rule, approvalStatus: 'Approved' });
    fixture.detectChanges();

    expect(demandCalendarService.submitSeasonRateRuleForApproval).toHaveBeenCalledWith('hotel-1', 'rule-1');
    expect(demandCalendarService.approveSeasonRateRule).toHaveBeenCalledWith('hotel-1', 'rule-1');
    expect(demandCalendarService.applySeasonRateRule).toHaveBeenCalledWith('hotel-1', 'rule-1');
    expect(fixture.nativeElement.textContent).toContain('Rate rule applied to 4 rows.');
  });
});

async function setup() {
  TestBed.resetTestingModule();
  const demandCalendarService = {
    listHolidayCalendars: vi.fn(() => of([
      {
        holidayCalendarId: 'calendar-1',
        calendarCode: 'IN_NATIONAL_2026',
        calendarName: 'India National 2026',
        countryCode: 'IN',
        calendarScope: 'National',
        yearNumber: 2026,
        isSystemCalendar: true,
        status: 'Active',
      },
    ])),
    createHolidayCalendar: vi.fn(() => of({
      holidayCalendarId: 'calendar-2',
      calendarCode: 'PUNE_EVENTS_2026',
      calendarName: 'Pune Events 2026',
      countryCode: 'IN',
      calendarScope: 'City',
      yearNumber: 2026,
      isSystemCalendar: false,
      status: 'Active',
    })),
    updateHolidayCalendar: vi.fn(() => of(null)),
    deleteHolidayCalendar: vi.fn(() => of(null)),
    listHolidayCalendarItems: vi.fn(() => of([])),
    createHolidayCalendarItem: vi.fn(() => of({})),
    updateHolidayCalendarItem: vi.fn(() => of(null)),
    deleteHolidayCalendarItem: vi.fn(() => of(null)),
    listHotelHolidayCalendarMappings: vi.fn(() => of([])),
    createHotelHolidayCalendarMapping: vi.fn(() => of({ id: 'mapping-1' })),
    updateHotelHolidayCalendarMapping: vi.fn(() => of(null)),
    deleteHotelHolidayCalendarMapping: vi.fn(() => of(null)),
    importHolidayCalendarItems: vi.fn(() => of({
      holidayImportBatchId: 'batch-1',
      holidayCalendarId: 'calendar-1',
      sourceType: 'Spreadsheet',
      yearNumber: 2026,
      status: 'Validated',
      totalRows: 1,
      validRows: 1,
      invalidRows: 0,
      errors: [],
    })),
    listSeasons: vi.fn(() => of([
      {
        seasonId: 'season-1',
        hotelId: 'hotel-1',
        seasonCode: 'YEAR_END_PEAK',
        seasonName: 'Year End Peak',
        seasonType: 'PeakSeason',
        demandLevel: 'Peak',
        displayColor: '#F8D7DA',
        isRateImpact: true,
        status: 'Active',
      },
    ])),
    createSeason: vi.fn(() => of({ seasonId: 'season-2' })),
    updateSeason: vi.fn(() => of(null)),
    deleteSeason: vi.fn(() => of(null)),
    listSeasonDateRanges: vi.fn(() => of([
      {
        seasonDateRangeId: 'range-1',
        seasonId: 'season-1',
        fromDate: '2026-12-20',
        toDate: '2027-01-05',
        appliesToWeekdays: true,
        appliesToWeekends: true,
        status: 'Active',
      },
    ])),
    createSeasonDateRange: vi.fn(() => of({ seasonDateRangeId: 'range-2' })),
    updateSeasonDateRange: vi.fn(() => of(null)),
    deleteSeasonDateRange: vi.fn(() => of(null)),
    listSeasonRateRules: vi.fn(() => of([
      {
        seasonRateRuleId: 'rule-1',
        seasonId: 'season-1',
        hotelId: 'hotel-1',
        adjustmentType: 'PercentageIncrease',
        adjustmentValue: 30,
        minimumStay: 2,
        stopSell: false,
        closedToArrival: false,
        closedToDeparture: false,
        approvalStatus: 'Draft',
        status: 'Active',
      },
    ])),
    createSeasonRateRule: vi.fn(() => of({ seasonRateRuleId: 'rule-2' })),
    updateSeasonRateRule: vi.fn(() => of(null)),
    deleteSeasonRateRule: vi.fn(() => of(null)),
    submitSeasonRateRuleForApproval: vi.fn(() => of({ seasonRateRuleId: 'rule-1', approvalStatus: 'PendingApproval' })),
    approveSeasonRateRule: vi.fn(() => of({ seasonRateRuleId: 'rule-1', approvalStatus: 'Approved' })),
    applySeasonRateRule: vi.fn(() => of({ appliedRows: 4, rule: { seasonRateRuleId: 'rule-1', approvalStatus: 'Applied' } })),
  };
  const rateInventoryService = {
    listHotels: vi.fn(() => of([{ id: 'hotel-1', name: 'Atithi Grand Pune' }])),
    listRoomTypeLookups: vi.fn(() => of([{ id: 'room-type-1', code: 'DLX', name: 'Deluxe', status: 'Active' }])),
    listRatePlanLookups: vi.fn(() => of([{ id: 'rate-plan-1', code: 'BAR', name: 'Best Available', status: 'Active' }])),
  };

  await TestBed.configureTestingModule({
    imports: [HolidaySeasonCalendarPageComponent],
    providers: [
      { provide: DemandCalendarService, useValue: demandCalendarService },
      { provide: RateInventoryService, useValue: rateInventoryService },
      { provide: TranslationService, useValue: { translateOrDefault: (_key: string, fallback: string) => fallback } },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(HolidaySeasonCalendarPageComponent);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return { fixture, demandCalendarService, rateInventoryService };
}
