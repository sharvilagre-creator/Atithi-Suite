export interface PlannerOverlayQuery {
  fromDate: string;
  toDate: string;
  includeHolidays?: boolean;
  includeSeasons?: boolean;
  includeEvents?: boolean;
  includeWeekends?: boolean;
  includeLongWeekends?: boolean;
  includeRateRules?: boolean;
}

export interface PlannerOverlayResponse {
  hotelId: string;
  fromDate: string;
  toDate: string;
  overlays: PlannerOverlay[];
}

export interface HolidayCalendarListQuery {
  hotelId?: string | null;
  year?: number | null;
  scope?: string | null;
  status?: string | null;
}

export type PlannerOverlayType = 'Holiday' | 'Season' | 'Event' | 'LongWeekend' | 'Weekend' | 'RateRule' | string;
export type PlannerDemandLevel = 'Low' | 'Normal' | 'High' | 'Peak' | string;

export interface PlannerOverlay {
  overlayId?: string | null;
  date?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  overlayType: PlannerOverlayType;
  title: string;
  titleLocal?: string | null;
  holidayType?: string | null;
  seasonType?: string | null;
  demandLevel: PlannerDemandLevel;
  displayColor?: string | null;
  iconName?: string | null;
  priority: number;
  isRateImpact: boolean;
  minimumStay?: number | null;
  rateRuleSummary?: string | null;
  tooltip?: string | null;
  source?: string | null;
}

export interface HolidayCalendar {
  holidayCalendarId: string;
  calendarCode: string;
  calendarName: string;
  countryCode: string;
  stateCode?: string | null;
  cityName?: string | null;
  calendarScope: string;
  yearNumber: number;
  isSystemCalendar: boolean;
  status: string;
}

export interface UpsertHolidayCalendarRequest {
  calendarCode: string;
  calendarName: string;
  countryCode?: string | null;
  stateCode?: string | null;
  cityName?: string | null;
  calendarScope: string;
  yearNumber: number;
  isSystemCalendar: boolean;
  status: string;
}

export interface HolidayCalendarItemListQuery {
  fromDate?: string | null;
  toDate?: string | null;
  status?: string | null;
}

export interface HolidayCalendarItem {
  holidayCalendarItemId: string;
  holidayCalendarId: string;
  holidayDate: string;
  holidayName: string;
  holidayNameLocal?: string | null;
  holidayType: string;
  isFullDay: boolean;
  startTime?: string | null;
  endTime?: string | null;
  demandLevel: PlannerDemandLevel;
  displayColor?: string | null;
  iconName?: string | null;
  isPublicHoliday: boolean;
  isRateImpact: boolean;
  notes?: string | null;
  status: string;
  reviewStatus: string;
}

export interface UpsertHolidayCalendarItemRequest {
  holidayCalendarId?: string | null;
  holidayDate: string;
  holidayName: string;
  holidayNameLocal?: string | null;
  holidayType: string;
  isFullDay: boolean;
  startTime?: string | null;
  endTime?: string | null;
  demandLevel: PlannerDemandLevel;
  displayColor?: string | null;
  iconName?: string | null;
  isPublicHoliday: boolean;
  isRateImpact: boolean;
  notes?: string | null;
  status: string;
  reviewStatus: string;
}

export interface HotelHolidayCalendarMapping {
  id: string;
  hotelId: string;
  holidayCalendarId: string;
  calendarName?: string | null;
  isPrimary: boolean;
  applyToPlanner: boolean;
  applyToRateRules: boolean;
  priority: number;
  status: string;
}

export interface UpsertHotelHolidayCalendarMappingRequest {
  holidayCalendarId: string;
  isPrimary: boolean;
  applyToPlanner: boolean;
  applyToRateRules: boolean;
  priority: number;
  status: string;
}

export interface Season {
  seasonId: string;
  hotelId: string;
  seasonCode: string;
  seasonName: string;
  seasonNameLocal?: string | null;
  seasonType: string;
  demandLevel: PlannerDemandLevel;
  displayColor?: string | null;
  iconName?: string | null;
  isRateImpact: boolean;
  status: string;
}

export interface SeasonListQuery {
  year?: number | null;
  status?: string | null;
  seasonType?: string | null;
}

export interface UpsertSeasonRequest {
  seasonCode: string;
  seasonName: string;
  seasonNameLocal?: string | null;
  seasonType: string;
  demandLevel: PlannerDemandLevel;
  displayColor?: string | null;
  iconName?: string | null;
  isRateImpact: boolean;
  status: string;
}

export interface SeasonDateRange {
  seasonDateRangeId: string;
  seasonId: string;
  fromDate: string;
  toDate: string;
  appliesToWeekdays: boolean;
  appliesToWeekends: boolean;
  notes?: string | null;
  status: string;
}

export interface UpsertSeasonDateRangeRequest {
  fromDate: string;
  toDate: string;
  appliesToWeekdays: boolean;
  appliesToWeekends: boolean;
  notes?: string | null;
  status: string;
}

export interface SeasonRateRule {
  seasonRateRuleId: string;
  seasonId: string;
  hotelId: string;
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  adjustmentType: string;
  adjustmentValue: number;
  minimumStay?: number | null;
  maximumStay?: number | null;
  stopSell: boolean;
  closedToArrival: boolean;
  closedToDeparture: boolean;
  approvalStatus: string;
  status: string;
}

export interface UpsertSeasonRateRuleRequest {
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  adjustmentType: string;
  adjustmentValue: number;
  minimumStay?: number | null;
  maximumStay?: number | null;
  stopSell: boolean;
  closedToArrival: boolean;
  closedToDeparture: boolean;
  status: string;
}

export interface ApplySeasonRateRuleResponse {
  rule: SeasonRateRule;
  appliedRows: number;
}

export interface HolidayImportBatch {
  holidayImportBatchId: string;
  hotelId?: string | null;
  holidayCalendarId: string;
  sourceType: string;
  fileName?: string | null;
  yearNumber: number;
  status: string;
  totalRows: number;
  validRows: number;
  invalidRows: number;
  errorSummary?: string | null;
  errors: HolidayImportRowError[];
}

export interface HolidayImportRequest {
  sourceType: string;
  fileName?: string | null;
  rows: HolidayImportRowRequest[];
}

export interface HolidayImportRowRequest {
  rowNumber: number;
  holidayDate?: string | null;
  holidayName?: string | null;
  holidayNameLocal?: string | null;
  holidayType?: string | null;
  demandLevel?: string | null;
  isPublicHoliday?: boolean | null;
  isRateImpact?: boolean | null;
  displayColor?: string | null;
  notes?: string | null;
}

export interface HolidayImportRowError {
  rowNumber: number;
  field: string;
  message: string;
}
