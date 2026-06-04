import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  HolidayCalendar,
  HolidayCalendarItem,
  HolidayCalendarItemListQuery,
  HolidayCalendarListQuery,
  HolidayImportBatch,
  HolidayImportRequest,
  HotelHolidayCalendarMapping,
  PlannerOverlayQuery,
  PlannerOverlayResponse,
  Season,
  SeasonDateRange,
  SeasonListQuery,
  SeasonRateRule,
  ApplySeasonRateRuleResponse,
  UpsertHolidayCalendarItemRequest,
  UpsertHolidayCalendarRequest,
  UpsertHotelHolidayCalendarMappingRequest,
  UpsertSeasonDateRangeRequest,
  UpsertSeasonRateRuleRequest,
  UpsertSeasonRequest,
} from '../models/demand-calendar.model';

@Injectable({ providedIn: 'root' })
export class DemandCalendarService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1';

  plannerOverlays(hotelId: string, query: PlannerOverlayQuery) {
    return this.http.get<PlannerOverlayResponse>(`${this.baseUrl}/hotels/${hotelId}/planner-overlays`, {
      params: toPlannerOverlayParams(query),
    });
  }

  listHolidayCalendars(query: HolidayCalendarListQuery = {}) {
    return this.http.get<HolidayCalendar[]>(`${this.baseUrl}/holiday-calendars`, { params: toHolidayCalendarParams(query) });
  }

  createHolidayCalendar(request: UpsertHolidayCalendarRequest) {
    return this.http.post<HolidayCalendar>(`${this.baseUrl}/holiday-calendars`, request);
  }

  updateHolidayCalendar(holidayCalendarId: string, request: UpsertHolidayCalendarRequest) {
    return this.http.put<void>(`${this.baseUrl}/holiday-calendars/${holidayCalendarId}`, request);
  }

  deleteHolidayCalendar(holidayCalendarId: string) {
    return this.http.delete<void>(`${this.baseUrl}/holiday-calendars/${holidayCalendarId}`);
  }

  listHolidayCalendarItems(holidayCalendarId: string, query: HolidayCalendarItemListQuery = {}) {
    return this.http.get<HolidayCalendarItem[]>(`${this.baseUrl}/holiday-calendars/${holidayCalendarId}/items`, {
      params: toHolidayCalendarItemParams(query),
    });
  }

  createHolidayCalendarItem(holidayCalendarId: string, request: UpsertHolidayCalendarItemRequest) {
    return this.http.post<HolidayCalendarItem>(`${this.baseUrl}/holiday-calendars/${holidayCalendarId}/items`, request);
  }

  updateHolidayCalendarItem(holidayCalendarItemId: string, request: UpsertHolidayCalendarItemRequest) {
    return this.http.put<void>(`${this.baseUrl}/holiday-calendar-items/${holidayCalendarItemId}`, request);
  }

  deleteHolidayCalendarItem(holidayCalendarItemId: string) {
    return this.http.delete<void>(`${this.baseUrl}/holiday-calendar-items/${holidayCalendarItemId}`);
  }

  listHotelHolidayCalendarMappings(hotelId: string) {
    return this.http.get<HotelHolidayCalendarMapping[]>(`${this.baseUrl}/hotels/${hotelId}/holiday-calendar-mappings`);
  }

  createHotelHolidayCalendarMapping(hotelId: string, request: UpsertHotelHolidayCalendarMappingRequest) {
    return this.http.post<HotelHolidayCalendarMapping>(`${this.baseUrl}/hotels/${hotelId}/holiday-calendar-mappings`, request);
  }

  updateHotelHolidayCalendarMapping(hotelId: string, mappingId: string, request: UpsertHotelHolidayCalendarMappingRequest) {
    return this.http.put<void>(`${this.baseUrl}/hotels/${hotelId}/holiday-calendar-mappings/${mappingId}`, request);
  }

  deleteHotelHolidayCalendarMapping(hotelId: string, mappingId: string) {
    return this.http.delete<void>(`${this.baseUrl}/hotels/${hotelId}/holiday-calendar-mappings/${mappingId}`);
  }

  importHolidayCalendarItems(holidayCalendarId: string, request: HolidayImportRequest) {
    return this.http.post<HolidayImportBatch>(`${this.baseUrl}/holiday-calendars/${holidayCalendarId}/imports`, request);
  }

  listSeasons(hotelId: string, query: SeasonListQuery = {}) {
    return this.http.get<Season[]>(`${this.baseUrl}/hotels/${hotelId}/seasons`, { params: toSeasonParams(query) });
  }

  createSeason(hotelId: string, request: UpsertSeasonRequest) {
    return this.http.post<Season>(`${this.baseUrl}/hotels/${hotelId}/seasons`, request);
  }

  updateSeason(hotelId: string, seasonId: string, request: UpsertSeasonRequest) {
    return this.http.put<void>(`${this.baseUrl}/hotels/${hotelId}/seasons/${seasonId}`, request);
  }

  deleteSeason(hotelId: string, seasonId: string) {
    return this.http.delete<void>(`${this.baseUrl}/hotels/${hotelId}/seasons/${seasonId}`);
  }

  listSeasonDateRanges(hotelId: string, seasonId: string) {
    return this.http.get<SeasonDateRange[]>(`${this.baseUrl}/hotels/${hotelId}/seasons/${seasonId}/date-ranges`);
  }

  createSeasonDateRange(hotelId: string, seasonId: string, request: UpsertSeasonDateRangeRequest) {
    return this.http.post<SeasonDateRange>(`${this.baseUrl}/hotels/${hotelId}/seasons/${seasonId}/date-ranges`, request);
  }

  updateSeasonDateRange(hotelId: string, seasonDateRangeId: string, request: UpsertSeasonDateRangeRequest) {
    return this.http.put<void>(`${this.baseUrl}/hotels/${hotelId}/season-date-ranges/${seasonDateRangeId}`, request);
  }

  deleteSeasonDateRange(hotelId: string, seasonDateRangeId: string) {
    return this.http.delete<void>(`${this.baseUrl}/hotels/${hotelId}/season-date-ranges/${seasonDateRangeId}`);
  }

  listSeasonRateRules(hotelId: string, seasonId: string) {
    return this.http.get<SeasonRateRule[]>(`${this.baseUrl}/hotels/${hotelId}/seasons/${seasonId}/rate-rules`);
  }

  createSeasonRateRule(hotelId: string, seasonId: string, request: UpsertSeasonRateRuleRequest) {
    return this.http.post<SeasonRateRule>(`${this.baseUrl}/hotels/${hotelId}/seasons/${seasonId}/rate-rules`, request);
  }

  updateSeasonRateRule(hotelId: string, seasonRateRuleId: string, request: UpsertSeasonRateRuleRequest) {
    return this.http.put<void>(`${this.baseUrl}/hotels/${hotelId}/season-rate-rules/${seasonRateRuleId}`, request);
  }

  deleteSeasonRateRule(hotelId: string, seasonRateRuleId: string) {
    return this.http.delete<void>(`${this.baseUrl}/hotels/${hotelId}/season-rate-rules/${seasonRateRuleId}`);
  }

  submitSeasonRateRuleForApproval(hotelId: string, seasonRateRuleId: string) {
    return this.http.post<SeasonRateRule>(`${this.baseUrl}/hotels/${hotelId}/season-rate-rules/${seasonRateRuleId}/submit-approval`, {});
  }

  approveSeasonRateRule(hotelId: string, seasonRateRuleId: string) {
    return this.http.post<SeasonRateRule>(`${this.baseUrl}/hotels/${hotelId}/season-rate-rules/${seasonRateRuleId}/approve`, {});
  }

  applySeasonRateRule(hotelId: string, seasonRateRuleId: string) {
    return this.http.post<ApplySeasonRateRuleResponse>(`${this.baseUrl}/hotels/${hotelId}/season-rate-rules/${seasonRateRuleId}/apply`, {});
  }
}

function toPlannerOverlayParams(query: PlannerOverlayQuery) {
  let params = new HttpParams()
    .set('fromDate', query.fromDate)
    .set('toDate', query.toDate);

  if (query.includeHolidays !== undefined) params = params.set('includeHolidays', query.includeHolidays);
  if (query.includeSeasons !== undefined) params = params.set('includeSeasons', query.includeSeasons);
  if (query.includeEvents !== undefined) params = params.set('includeEvents', query.includeEvents);
  if (query.includeWeekends !== undefined) params = params.set('includeWeekends', query.includeWeekends);
  if (query.includeLongWeekends !== undefined) params = params.set('includeLongWeekends', query.includeLongWeekends);
  if (query.includeRateRules !== undefined) params = params.set('includeRateRules', query.includeRateRules);

  return params;
}

function toHolidayCalendarParams(query: HolidayCalendarListQuery) {
  let params = new HttpParams();
  if (query.hotelId) params = params.set('hotelId', query.hotelId);
  if (query.year !== undefined && query.year !== null) params = params.set('year', query.year);
  if (query.scope) params = params.set('scope', query.scope);
  if (query.status) params = params.set('status', query.status);
  return params;
}

function toHolidayCalendarItemParams(query: HolidayCalendarItemListQuery) {
  let params = new HttpParams();
  if (query.fromDate) params = params.set('fromDate', query.fromDate);
  if (query.toDate) params = params.set('toDate', query.toDate);
  if (query.status) params = params.set('status', query.status);
  return params;
}

function toSeasonParams(query: SeasonListQuery) {
  let params = new HttpParams();
  if (query.year !== undefined && query.year !== null) params = params.set('year', query.year);
  if (query.status) params = params.set('status', query.status);
  if (query.seasonType) params = params.set('seasonType', query.seasonType);
  return params;
}
