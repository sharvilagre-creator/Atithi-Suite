import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { DemandCalendarService } from './demand-calendar.service';

describe('DemandCalendarService', () => {
  let service: DemandCalendarService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(DemandCalendarService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('serializes planner overlay flags into query parameters', () => {
    service.plannerOverlays('hotel-1', {
      fromDate: '2026-08-01',
      toDate: '2026-08-31',
      includeHolidays: true,
      includeSeasons: true,
      includeEvents: false,
      includeWeekends: true,
      includeLongWeekends: true,
      includeRateRules: false,
    }).subscribe(response => expect(response.overlays).toEqual([]));

    const request = http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/planner-overlays');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('fromDate')).toBe('2026-08-01');
    expect(request.request.params.get('toDate')).toBe('2026-08-31');
    expect(request.request.params.get('includeHolidays')).toBe('true');
    expect(request.request.params.get('includeSeasons')).toBe('true');
    expect(request.request.params.get('includeEvents')).toBe('false');
    expect(request.request.params.get('includeWeekends')).toBe('true');
    expect(request.request.params.get('includeLongWeekends')).toBe('true');
    expect(request.request.params.get('includeRateRules')).toBe('false');
    request.flush({
      hotelId: 'hotel-1',
      fromDate: '2026-08-01',
      toDate: '2026-08-31',
      overlays: [],
    });
  });

  it('lists holiday calendars with hotel, year, scope, and status filters', () => {
    service.listHolidayCalendars({
      hotelId: 'hotel-1',
      year: 2026,
      scope: 'State',
      status: 'Active',
    }).subscribe(response => expect(response).toEqual([]));

    const request = http.expectOne(req => req.url === '/api/v1/holiday-calendars');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('hotelId')).toBe('hotel-1');
    expect(request.request.params.get('year')).toBe('2026');
    expect(request.request.params.get('scope')).toBe('State');
    expect(request.request.params.get('status')).toBe('Active');
    request.flush([]);
  });

  it('creates and updates holiday calendar items through typed endpoints', () => {
    const body = {
      holidayCalendarId: 'calendar-1',
      holidayDate: '2026-08-15',
      holidayName: 'Independence Day',
      holidayType: 'NationalHoliday',
      isFullDay: true,
      demandLevel: 'High',
      isPublicHoliday: true,
      isRateImpact: true,
      status: 'Active',
      reviewStatus: 'Confirmed',
    };

    service.createHolidayCalendarItem('calendar-1', body).subscribe(response => expect(response.holidayName).toBe('Independence Day'));
    const create = http.expectOne('/api/v1/holiday-calendars/calendar-1/items');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(body);
    create.flush({ holidayCalendarItemId: 'item-1', ...body });

    service.updateHolidayCalendarItem('item-1', body).subscribe(response => expect(response).toBeNull());
    const update = http.expectOne('/api/v1/holiday-calendar-items/item-1');
    expect(update.request.method).toBe('PUT');
    update.flush(null);
  });

  it('serializes item filters and imports parsed holiday rows', () => {
    service.listHolidayCalendarItems('calendar-1', {
      fromDate: '2026-08-01',
      toDate: '2026-08-31',
      status: 'Active',
    }).subscribe(response => expect(response).toEqual([]));

    const list = http.expectOne(req => req.url === '/api/v1/holiday-calendars/calendar-1/items');
    expect(list.request.params.get('fromDate')).toBe('2026-08-01');
    expect(list.request.params.get('toDate')).toBe('2026-08-31');
    expect(list.request.params.get('status')).toBe('Active');
    list.flush([]);

    service.importHolidayCalendarItems('calendar-1', {
      sourceType: 'Spreadsheet',
      fileName: 'holidays.xlsx',
      rows: [{ rowNumber: 1, holidayDate: '2026-08-15', holidayName: 'Independence Day', holidayType: 'NationalHoliday', demandLevel: 'High' }],
    }).subscribe(response => expect(response.validRows).toBe(1));

    const importRequest = http.expectOne('/api/v1/holiday-calendars/calendar-1/imports');
    expect(importRequest.request.method).toBe('POST');
    expect(importRequest.request.body.rows[0].rowNumber).toBe(1);
    importRequest.flush({
      holidayImportBatchId: 'batch-1',
      holidayCalendarId: 'calendar-1',
      sourceType: 'Spreadsheet',
      yearNumber: 2026,
      status: 'Validated',
      totalRows: 1,
      validRows: 1,
      invalidRows: 0,
      errors: [],
    });
  });

  it('manages hotel holiday calendar mappings', () => {
    const body = {
      holidayCalendarId: 'calendar-1',
      isPrimary: true,
      applyToPlanner: true,
      applyToRateRules: false,
      priority: 100,
      status: 'Active',
    };

    service.listHotelHolidayCalendarMappings('hotel-1').subscribe(response => expect(response).toEqual([]));
    const list = http.expectOne('/api/v1/hotels/hotel-1/holiday-calendar-mappings');
    expect(list.request.method).toBe('GET');
    list.flush([]);

    service.createHotelHolidayCalendarMapping('hotel-1', body).subscribe(response => expect(response.id).toBe('mapping-1'));
    const create = http.expectOne('/api/v1/hotels/hotel-1/holiday-calendar-mappings');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(body);
    create.flush({ id: 'mapping-1', hotelId: 'hotel-1', ...body });

    service.updateHotelHolidayCalendarMapping('hotel-1', 'mapping-1', body).subscribe(response => expect(response).toBeNull());
    const update = http.expectOne('/api/v1/hotels/hotel-1/holiday-calendar-mappings/mapping-1');
    expect(update.request.method).toBe('PUT');
    update.flush(null);
  });

  it('manages seasons, date ranges, rate rules, and approval actions', () => {
    service.listSeasons('hotel-1', { year: 2026, status: 'Active', seasonType: 'PeakSeason' })
      .subscribe(response => expect(response).toEqual([]));

    const seasons = http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/seasons');
    expect(seasons.request.method).toBe('GET');
    expect(seasons.request.params.get('year')).toBe('2026');
    expect(seasons.request.params.get('status')).toBe('Active');
    expect(seasons.request.params.get('seasonType')).toBe('PeakSeason');
    seasons.flush([]);

    service.createSeasonDateRange('hotel-1', 'season-1', {
      fromDate: '2026-12-20',
      toDate: '2027-01-05',
      appliesToWeekdays: true,
      appliesToWeekends: true,
      status: 'Active',
    }).subscribe(response => expect(response.seasonDateRangeId).toBe('range-1'));

    const range = http.expectOne('/api/v1/hotels/hotel-1/seasons/season-1/date-ranges');
    expect(range.request.method).toBe('POST');
    range.flush({
      seasonDateRangeId: 'range-1',
      seasonId: 'season-1',
      fromDate: '2026-12-20',
      toDate: '2027-01-05',
      appliesToWeekdays: true,
      appliesToWeekends: true,
      status: 'Active',
    });

    service.createSeasonRateRule('hotel-1', 'season-1', {
      adjustmentType: 'PercentageIncrease',
      adjustmentValue: 30,
      minimumStay: 2,
      stopSell: false,
      closedToArrival: false,
      closedToDeparture: false,
      status: 'Active',
    }).subscribe(response => expect(response.approvalStatus).toBe('Draft'));

    const rule = http.expectOne('/api/v1/hotels/hotel-1/seasons/season-1/rate-rules');
    expect(rule.request.method).toBe('POST');
    rule.flush({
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
    });

    service.submitSeasonRateRuleForApproval('hotel-1', 'rule-1').subscribe(response => expect(response.approvalStatus).toBe('PendingApproval'));
    const submit = http.expectOne('/api/v1/hotels/hotel-1/season-rate-rules/rule-1/submit-approval');
    expect(submit.request.method).toBe('POST');
    submit.flush({ seasonRateRuleId: 'rule-1', approvalStatus: 'PendingApproval' });

    service.approveSeasonRateRule('hotel-1', 'rule-1').subscribe(response => expect(response.approvalStatus).toBe('Approved'));
    const approve = http.expectOne('/api/v1/hotels/hotel-1/season-rate-rules/rule-1/approve');
    expect(approve.request.method).toBe('POST');
    approve.flush({ seasonRateRuleId: 'rule-1', approvalStatus: 'Approved' });

    service.applySeasonRateRule('hotel-1', 'rule-1').subscribe(response => expect(response.appliedRows).toBe(4));
    const apply = http.expectOne('/api/v1/hotels/hotel-1/season-rate-rules/rule-1/apply');
    expect(apply.request.method).toBe('POST');
    apply.flush({ appliedRows: 4, rule: { seasonRateRuleId: 'rule-1', approvalStatus: 'Applied' } });
  });
});
