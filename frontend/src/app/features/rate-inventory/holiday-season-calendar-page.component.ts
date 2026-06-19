import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, type Observable } from 'rxjs';
import type {
  HolidayCalendar,
  HolidayCalendarItem,
  HolidayImportBatch,
  HolidayImportRowRequest,
  HotelHolidayCalendarMapping,
  Season,
  SeasonDateRange,
  SeasonRateRule,
  UpsertHolidayCalendarItemRequest,
  UpsertHolidayCalendarRequest,
  UpsertHotelHolidayCalendarMappingRequest,
  UpsertSeasonDateRangeRequest,
  UpsertSeasonRateRuleRequest,
  UpsertSeasonRequest,
} from '../../core/models/demand-calendar.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { DemandCalendarService } from '../../core/services/demand-calendar.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';

type DemandCalendarTab = 'calendars' | 'dates' | 'mapping' | 'import' | 'seasons' | 'ranges' | 'rules';

@Component({
  selector: 'app-holiday-season-calendar-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="demand-calendar-page">
      <header class="demand-toolbar">
        <button type="button" class="amenity-primary-button" (click)="refreshAll()">{{ t('common.refresh', 'Refresh') }}</button>
      </header>

      @if (message) {
        <section class="demand-alert success">{{ message }}</section>
      }
      @if (error) {
        <section class="demand-alert error">{{ error }}</section>
      }

      <nav class="demand-tabs" [attr.aria-label]="t('rateInventory.holidaySeasonCalendar', 'Holiday / Season Calendar')">
        @for (tab of tabs; track tab.key) {
          <button type="button" [class.active]="activeTab === tab.key" (click)="activeTab = tab.key">{{ tab.label }}</button>
        }
      </nav>

      @switch (activeTab) {
        @case ('calendars') {
          <section class="demand-layout">
            <form class="demand-form" #calendarForm="ngForm" (ngSubmit)="saveCalendar()">
              <h4>{{ editingCalendarId ? t('common.edit', 'Edit') : t('common.add', 'Add') }} {{ t('rateInventory.holidayCalendar', 'Holiday Calendar') }}</h4>
              <label><span>{{ t('rateInventory.calendarCode', 'Calendar Code') }} *</span><input required name="calendarCode" [(ngModel)]="calendarDraft.calendarCode" /></label>
              <label><span>{{ t('rateInventory.calendarName', 'Calendar Name') }} *</span><input required name="calendarName" [(ngModel)]="calendarDraft.calendarName" /></label>
              <label><span>{{ t('rateInventory.scope', 'Scope') }} *</span><select required name="calendarScope" [(ngModel)]="calendarDraft.calendarScope"><option *ngFor="let value of calendarScopes" [value]="value">{{ label(value) }}</option></select></label>
              <label><span>{{ t('rateInventory.country', 'Country') }}</span><input name="countryCode" [(ngModel)]="calendarDraft.countryCode" /></label>
              <label><span>{{ t('rateInventory.state', 'State') }}</span><input name="stateCode" [(ngModel)]="calendarDraft.stateCode" /></label>
              <label><span>{{ t('rateInventory.city', 'City') }}</span><input name="cityName" [(ngModel)]="calendarDraft.cityName" /></label>
              <label><span>{{ t('rateInventory.year', 'Year') }} *</span><input required type="number" name="yearNumber" [(ngModel)]="calendarDraft.yearNumber" /></label>
              <label class="inline"><input type="checkbox" name="isSystemCalendar" [(ngModel)]="calendarDraft.isSystemCalendar" /><span>{{ t('rateInventory.systemCalendar', 'System calendar') }}</span></label>
              <label><span>{{ t('common.status', 'Status') }}</span><select name="status" [(ngModel)]="calendarDraft.status"><option value="Active">Active</option><option value="Inactive">Inactive</option></select></label>
              <footer>
                <button type="button" class="amenity-cancel-button" (click)="resetCalendarDraft()">{{ t('common.clear', 'Clear') }}</button>
                <button type="submit" class="amenity-primary-button" [disabled]="calendarForm.invalid">{{ t('common.save', 'Save') }}</button>
              </footer>
            </form>

            <section class="demand-table-wrap">
              <table class="amenity-grid demand-grid">
                <thead><tr><th>Code</th><th>Name</th><th>Scope</th><th>Year</th><th>Status</th><th>Actions</th></tr></thead>
                <tbody>
                  @for (calendar of calendars; track calendar.holidayCalendarId) {
                    <tr [class.selected]="calendar.holidayCalendarId === selectedCalendarId">
                      <td>{{ calendar.calendarCode }}</td>
                      <td>{{ calendar.calendarName }}</td>
                      <td>{{ label(calendar.calendarScope) }}</td>
                      <td>{{ calendar.yearNumber }}</td>
                      <td>{{ calendar.status }}</td>
                      <td class="row-actions">
                        <button type="button" (click)="selectCalendar(calendar)">Select</button>
                        <button type="button" (click)="editCalendar(calendar)">Edit</button>
                        <button type="button" class="warn" (click)="deleteCalendar(calendar)">Disable</button>
                      </td>
                    </tr>
                  } @empty {
                    <tr><td colspan="6" class="empty">No calendars found.</td></tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        }
        @case ('dates') {
          <section class="demand-layout">
            <form class="demand-form" #itemForm="ngForm" (ngSubmit)="saveHolidayItem()">
              <h4>{{ t('rateInventory.holidayDates', 'Holiday Dates') }}</h4>
              <ng-container *ngTemplateOutlet="calendarPicker"></ng-container>
              <label><span>Date *</span><input required type="date" name="holidayDate" [(ngModel)]="itemDraft.holidayDate" /></label>
              <label><span>Name *</span><input required name="holidayName" [(ngModel)]="itemDraft.holidayName" /></label>
              <label><span>Local Name</span><input name="holidayNameLocal" [(ngModel)]="itemDraft.holidayNameLocal" /></label>
              <label><span>Type</span><select name="holidayType" [(ngModel)]="itemDraft.holidayType"><option *ngFor="let value of holidayTypes" [value]="value">{{ label(value) }}</option></select></label>
              <label><span>Demand</span><select name="demandLevel" [(ngModel)]="itemDraft.demandLevel"><option *ngFor="let value of demandLevels" [value]="value">{{ label(value) }}</option></select></label>
              <label><span>Color</span><input name="displayColor" [(ngModel)]="itemDraft.displayColor" /></label>
              <label class="inline"><input type="checkbox" name="isPublicHoliday" [(ngModel)]="itemDraft.isPublicHoliday" /><span>Public holiday</span></label>
              <label class="inline"><input type="checkbox" name="isRateImpact" [(ngModel)]="itemDraft.isRateImpact" /><span>Rate impact</span></label>
              <label><span>Review</span><select name="reviewStatus" [(ngModel)]="itemDraft.reviewStatus"><option *ngFor="let value of reviewStatuses" [value]="value">{{ label(value) }}</option></select></label>
              <label class="span-2"><span>Notes</span><textarea name="notes" [(ngModel)]="itemDraft.notes"></textarea></label>
              <footer>
                <button type="button" class="amenity-cancel-button" (click)="resetItemDraft()">Clear</button>
                <button type="submit" class="amenity-primary-button" [disabled]="itemForm.invalid || !selectedCalendarId">Save</button>
              </footer>
            </form>

            <section class="demand-table-wrap">
              <table class="amenity-grid demand-grid">
                <thead><tr><th>Date</th><th>Name</th><th>Type</th><th>Demand</th><th>Review</th><th>Actions</th></tr></thead>
                <tbody>
                  @for (item of holidayItems; track item.holidayCalendarItemId) {
                    <tr>
                      <td>{{ item.holidayDate }}</td>
                      <td>{{ item.holidayName }}</td>
                      <td>{{ label(item.holidayType) }}</td>
                      <td>{{ label(item.demandLevel) }}</td>
                      <td>{{ label(item.reviewStatus) }}</td>
                      <td class="row-actions"><button type="button" (click)="editHolidayItem(item)">Edit</button><button type="button" class="warn" (click)="deleteHolidayItem(item)">Disable</button></td>
                    </tr>
                  } @empty {
                    <tr><td colspan="6" class="empty">Select a calendar to load dates.</td></tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        }
        @case ('mapping') {
          <section class="demand-layout">
            <form class="demand-form" #mappingForm="ngForm" (ngSubmit)="saveMapping()">
              <h4>{{ t('rateInventory.hotelMapping', 'Hotel Mapping') }}</h4>
              <label><span>Calendar *</span><select required name="holidayCalendarId" [(ngModel)]="mappingDraft.holidayCalendarId"><option value="">Select calendar</option><option *ngFor="let calendar of calendars" [value]="calendar.holidayCalendarId">{{ calendar.calendarName }}</option></select></label>
              <label><span>Priority</span><input type="number" name="priority" [(ngModel)]="mappingDraft.priority" /></label>
              <label class="inline"><input type="checkbox" name="isPrimary" [(ngModel)]="mappingDraft.isPrimary" /><span>Primary</span></label>
              <label class="inline"><input type="checkbox" name="applyToPlanner" [(ngModel)]="mappingDraft.applyToPlanner" /><span>Planner</span></label>
              <label class="inline"><input type="checkbox" name="applyToRateRules" [(ngModel)]="mappingDraft.applyToRateRules" /><span>Rate rules</span></label>
              <label><span>Status</span><select name="status" [(ngModel)]="mappingDraft.status"><option value="Active">Active</option><option value="Inactive">Inactive</option></select></label>
              <footer>
                <button type="button" class="amenity-cancel-button" (click)="resetMappingDraft()">Clear</button>
                <button type="submit" class="amenity-primary-button" [disabled]="mappingForm.invalid || !hotelId">Save</button>
              </footer>
            </form>

            <section class="demand-table-wrap">
              <table class="amenity-grid demand-grid">
                <thead><tr><th>Calendar</th><th>Primary</th><th>Planner</th><th>Rate Rules</th><th>Priority</th><th>Status</th><th>Actions</th></tr></thead>
                <tbody>
                  @for (mapping of mappings; track mapping.id) {
                    <tr>
                      <td>{{ mapping.calendarName || mapping.holidayCalendarId }}</td>
                      <td>{{ yesNo(mapping.isPrimary) }}</td>
                      <td>{{ yesNo(mapping.applyToPlanner) }}</td>
                      <td>{{ yesNo(mapping.applyToRateRules) }}</td>
                      <td>{{ mapping.priority }}</td>
                      <td>{{ mapping.status }}</td>
                      <td class="row-actions"><button type="button" (click)="editMapping(mapping)">Edit</button><button type="button" class="warn" (click)="deleteMapping(mapping)">Disable</button></td>
                    </tr>
                  } @empty {
                    <tr><td colspan="7" class="empty">Select a hotel to view calendar mappings.</td></tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        }
        @case ('import') {
          <section class="demand-layout">
            <form class="demand-form import-form" (ngSubmit)="importRows()">
              <h4>{{ t('rateInventory.importHolidays', 'Import Holidays') }}</h4>
              <ng-container *ngTemplateOutlet="calendarPicker"></ng-container>
              <label><span>File name</span><input name="fileName" [(ngModel)]="importFileName" /></label>
              <label class="span-2">
                <span>Rows</span>
                <textarea name="importText" [(ngModel)]="importText" rows="12" placeholder="HolidayDate,HolidayName,HolidayType,DemandLevel,IsPublicHoliday,IsRateImpact,DisplayColor,Notes"></textarea>
              </label>
              <footer>
                <button type="button" class="amenity-cancel-button" (click)="loadImportSample()">Sample</button>
                <button type="submit" class="amenity-primary-button" [disabled]="!selectedCalendarId || !importText.trim()">Import</button>
              </footer>
            </form>

            <section class="demand-table-wrap import-result">
              @if (importResult) {
                <dl class="result-grid">
                  <div><dt>Status</dt><dd>{{ label(importResult.status) }}</dd></div>
                  <div><dt>Total</dt><dd>{{ importResult.totalRows }}</dd></div>
                  <div><dt>Valid</dt><dd>{{ importResult.validRows }}</dd></div>
                  <div><dt>Invalid</dt><dd>{{ importResult.invalidRows }}</dd></div>
                </dl>
                @if (importResult.errors.length) {
                  <table class="amenity-grid demand-grid">
                    <thead><tr><th>Row</th><th>Field</th><th>Message</th></tr></thead>
                    <tbody><tr *ngFor="let row of importResult.errors"><td>{{ row.rowNumber }}</td><td>{{ row.field }}</td><td>{{ row.message }}</td></tr></tbody>
                  </table>
                }
              } @else {
                <p class="empty">Paste spreadsheet-compatible rows to validate and stage imported holidays for review.</p>
              }
            </section>
          </section>
        }
        @case ('seasons') {
          <section class="demand-layout">
            <form class="demand-form" #seasonForm="ngForm" (ngSubmit)="saveSeason()">
              <h4>{{ editingSeasonId ? t('common.edit', 'Edit') : t('common.add', 'Add') }} Season</h4>
              <label><span>Code *</span><input required name="seasonCode" [(ngModel)]="seasonDraft.seasonCode" /></label>
              <label><span>Name *</span><input required name="seasonName" [(ngModel)]="seasonDraft.seasonName" /></label>
              <label><span>Local Name</span><input name="seasonNameLocal" [(ngModel)]="seasonDraft.seasonNameLocal" /></label>
              <label><span>Type</span><select name="seasonType" [(ngModel)]="seasonDraft.seasonType"><option *ngFor="let value of seasonTypes" [value]="value">{{ label(value) }}</option></select></label>
              <label><span>Demand</span><select name="seasonDemandLevel" [(ngModel)]="seasonDraft.demandLevel"><option *ngFor="let value of demandLevels" [value]="value">{{ label(value) }}</option></select></label>
              <label><span>Color</span><input name="seasonDisplayColor" [(ngModel)]="seasonDraft.displayColor" /></label>
              <label><span>Icon</span><input name="seasonIconName" [(ngModel)]="seasonDraft.iconName" /></label>
              <label class="inline"><input type="checkbox" name="seasonIsRateImpact" [(ngModel)]="seasonDraft.isRateImpact" /><span>Rate impact</span></label>
              <label><span>Status</span><select name="seasonStatus" [(ngModel)]="seasonDraft.status"><option value="Active">Active</option><option value="Inactive">Inactive</option></select></label>
              <footer>
                <button type="button" class="amenity-cancel-button" (click)="resetSeasonDraft()">Clear</button>
                <button type="submit" class="amenity-primary-button" [disabled]="seasonForm.invalid || !hotelId">Save</button>
              </footer>
            </form>

            <section class="demand-table-wrap">
              <table class="amenity-grid demand-grid">
                <thead><tr><th>Code</th><th>Name</th><th>Type</th><th>Demand</th><th>Rate Impact</th><th>Status</th><th>Actions</th></tr></thead>
                <tbody>
                  @for (season of seasons; track season.seasonId) {
                    <tr [class.selected]="season.seasonId === selectedSeasonId">
                      <td>{{ season.seasonCode }}</td>
                      <td>{{ season.seasonName }}</td>
                      <td>{{ label(season.seasonType) }}</td>
                      <td>{{ label(season.demandLevel) }}</td>
                      <td>{{ yesNo(season.isRateImpact) }}</td>
                      <td>{{ season.status }}</td>
                      <td class="row-actions">
                        <button type="button" (click)="selectSeason(season)">Select</button>
                        <button type="button" (click)="editSeason(season)">Edit</button>
                        <button type="button" class="warn" (click)="deleteSeason(season)">Disable</button>
                      </td>
                    </tr>
                  } @empty {
                    <tr><td colspan="7" class="empty">Select a hotel to view seasons.</td></tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        }
        @case ('ranges') {
          <section class="demand-layout">
            <form class="demand-form" #rangeForm="ngForm" (ngSubmit)="saveSeasonRange()">
              <h4>Season Date Ranges</h4>
              <ng-container *ngTemplateOutlet="seasonPicker"></ng-container>
              <label><span>From *</span><input required type="date" name="rangeFromDate" [(ngModel)]="rangeDraft.fromDate" /></label>
              <label><span>To *</span><input required type="date" name="rangeToDate" [(ngModel)]="rangeDraft.toDate" /></label>
              <label class="inline"><input type="checkbox" name="appliesToWeekdays" [(ngModel)]="rangeDraft.appliesToWeekdays" /><span>Weekdays</span></label>
              <label class="inline"><input type="checkbox" name="appliesToWeekends" [(ngModel)]="rangeDraft.appliesToWeekends" /><span>Weekends</span></label>
              <label><span>Status</span><select name="rangeStatus" [(ngModel)]="rangeDraft.status"><option value="Active">Active</option><option value="Inactive">Inactive</option></select></label>
              <label class="span-2"><span>Notes</span><textarea name="rangeNotes" [(ngModel)]="rangeDraft.notes"></textarea></label>
              <footer>
                <button type="button" class="amenity-cancel-button" (click)="resetRangeDraft()">Clear</button>
                <button type="submit" class="amenity-primary-button" [disabled]="rangeForm.invalid || !selectedSeasonId">Save</button>
              </footer>
            </form>

            <section class="demand-table-wrap">
              <table class="amenity-grid demand-grid">
                <thead><tr><th>From</th><th>Exclusive To</th><th>Weekdays</th><th>Weekends</th><th>Status</th><th>Actions</th></tr></thead>
                <tbody>
                  @for (range of seasonRanges; track range.seasonDateRangeId) {
                    <tr>
                      <td>{{ range.fromDate }}</td>
                      <td>{{ range.toDate }}</td>
                      <td>{{ yesNo(range.appliesToWeekdays) }}</td>
                      <td>{{ yesNo(range.appliesToWeekends) }}</td>
                      <td>{{ range.status }}</td>
                      <td class="row-actions"><button type="button" (click)="editSeasonRange(range)">Edit</button><button type="button" class="warn" (click)="deleteSeasonRange(range)">Disable</button></td>
                    </tr>
                  } @empty {
                    <tr><td colspan="6" class="empty">Select a season to view date ranges.</td></tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        }
        @case ('rules') {
          <section class="demand-layout">
            <form class="demand-form" #ruleForm="ngForm" (ngSubmit)="saveSeasonRateRule()">
              <h4>Season Rate Rules</h4>
              <ng-container *ngTemplateOutlet="seasonPicker"></ng-container>
              <label><span>Room Type</span><select name="ruleRoomTypeId" [(ngModel)]="rateRuleDraft.roomTypeId"><option value="">All room types</option><option *ngFor="let roomType of roomTypes" [value]="roomType.id">{{ roomType.name }}</option></select></label>
              <label><span>Rate Plan</span><select name="ruleRatePlanId" [(ngModel)]="rateRuleDraft.ratePlanId"><option value="">All rate plans</option><option *ngFor="let ratePlan of ratePlans" [value]="ratePlan.id">{{ ratePlan.name }}</option></select></label>
              <label><span>Adjustment</span><select name="adjustmentType" [(ngModel)]="rateRuleDraft.adjustmentType"><option *ngFor="let value of adjustmentTypes" [value]="value">{{ label(value) }}</option></select></label>
              <label><span>Value</span><input type="number" min="0" step="0.01" name="adjustmentValue" [(ngModel)]="rateRuleDraft.adjustmentValue" /></label>
              <label><span>Min Stay</span><input type="number" min="1" name="minimumStay" [(ngModel)]="rateRuleDraft.minimumStay" /></label>
              <label><span>Max Stay</span><input type="number" min="1" name="maximumStay" [(ngModel)]="rateRuleDraft.maximumStay" /></label>
              <label class="inline"><input type="checkbox" name="stopSell" [(ngModel)]="rateRuleDraft.stopSell" /><span>Stop sell</span></label>
              <label class="inline"><input type="checkbox" name="closedToArrival" [(ngModel)]="rateRuleDraft.closedToArrival" /><span>CTA</span></label>
              <label class="inline"><input type="checkbox" name="closedToDeparture" [(ngModel)]="rateRuleDraft.closedToDeparture" /><span>CTD</span></label>
              <label><span>Status</span><select name="rateRuleStatus" [(ngModel)]="rateRuleDraft.status"><option value="Active">Active</option><option value="Inactive">Inactive</option></select></label>
              <p class="demand-note span-2">Rate calendar rows change only after approval and Apply.</p>
              <footer>
                <button type="button" class="amenity-cancel-button" (click)="resetRateRuleDraft()">Clear</button>
                <button type="submit" class="amenity-primary-button" [disabled]="ruleForm.invalid || !selectedSeasonId">Save</button>
              </footer>
            </form>

            <section class="demand-table-wrap">
              <table class="amenity-grid demand-grid rate-rule-grid">
                <thead><tr><th>Scope</th><th>Adjustment</th><th>Stay</th><th>Restrictions</th><th>Approval</th><th>Status</th><th>Actions</th></tr></thead>
                <tbody>
                  @for (rule of rateRules; track rule.seasonRateRuleId) {
                    <tr>
                      <td>{{ rateRuleScope(rule) }}</td>
                      <td>{{ label(rule.adjustmentType) }} {{ rule.adjustmentValue }}</td>
                      <td>{{ stayLabel(rule) }}</td>
                      <td>{{ restrictionLabel(rule) }}</td>
                      <td><span class="approval-chip" [class.approved]="rule.approvalStatus === 'Approved'" [class.pending]="rule.approvalStatus === 'PendingApproval'" [class.applied]="rule.approvalStatus === 'Applied'">{{ label(rule.approvalStatus) }}</span></td>
                      <td>{{ rule.status }}</td>
                      <td class="row-actions">
                        <button type="button" (click)="editSeasonRateRule(rule)">Edit</button>
                        <button type="button" (click)="submitRateRule(rule)" [disabled]="rule.approvalStatus !== 'Draft'">Submit</button>
                        <button type="button" (click)="approveRateRule(rule)" [disabled]="rule.approvalStatus !== 'PendingApproval'">Approve</button>
                        <button type="button" (click)="applyRateRule(rule)" [disabled]="rule.approvalStatus !== 'Approved'">Apply</button>
                        <button type="button" class="warn" (click)="deleteRateRule(rule)">Disable</button>
                      </td>
                    </tr>
                  } @empty {
                    <tr><td colspan="7" class="empty">Select a season to view rate rules.</td></tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        }
      }

      <ng-template #calendarPicker>
        <label>
          <span>Calendar *</span>
          <select required name="selectedCalendarId" [(ngModel)]="selectedCalendarId" (ngModelChange)="calendarChanged()">
            <option value="">Select calendar</option>
            @for (calendar of calendars; track calendar.holidayCalendarId) {
              <option [value]="calendar.holidayCalendarId">{{ calendar.calendarName }} ({{ calendar.yearNumber }})</option>
            }
          </select>
        </label>
      </ng-template>

      <ng-template #seasonPicker>
        <label>
          <span>Season *</span>
          <select required name="selectedSeasonId" [(ngModel)]="selectedSeasonId" (ngModelChange)="seasonChanged()">
            <option value="">Select season</option>
            @for (season of seasons; track season.seasonId) {
              <option [value]="season.seasonId">{{ season.seasonName }} ({{ season.seasonCode }})</option>
            }
          </select>
        </label>
      </ng-template>
    </section>
  `,
  styles: [
    `
      .demand-calendar-page {
        display: grid;
        gap: 16px;
      }

      .demand-toolbar,
      .demand-tabs,
      .demand-form footer,
      .row-actions {
        display: flex;
        align-items: end;
        gap: 10px;
        flex-wrap: wrap;
      }

      .demand-toolbar {
        justify-content: flex-end;
      }

      .demand-toolbar label,
      .demand-form label {
        display: grid;
        gap: 5px;
        font-size: 12px;
        font-weight: 700;
        color: #475569;
      }

      .demand-toolbar input,
      .demand-toolbar select,
      .demand-form input,
      .demand-form select,
      .demand-form textarea {
        min-height: 36px;
        border: 1px solid #cbd5e1;
        border-radius: 6px;
        padding: 8px 10px;
        background: #fff;
        color: #0f172a;
      }

      .demand-tabs {
        align-items: center;
        border-bottom: 1px solid #e2e8f0;
      }

      .demand-tabs button {
        border: 0;
        border-bottom: 3px solid transparent;
        background: transparent;
        padding: 10px 12px;
        font-weight: 800;
        color: #475569;
      }

      .demand-tabs button.active {
        color: #0f172a;
        border-bottom-color: #2563eb;
      }

      .demand-layout {
        display: grid;
        grid-template-columns: minmax(260px, 360px) minmax(0, 1fr);
        gap: 16px;
        align-items: start;
      }

      .demand-form {
        display: grid;
        gap: 10px;
        padding: 12px;
        border: 1px solid #e2e8f0;
        border-radius: 8px;
        background: #f8fafc;
      }

      .demand-form h4 {
        margin: 0;
        color: #0f172a;
      }

      .demand-form .inline {
        display: flex;
        align-items: center;
        gap: 8px;
      }

      .demand-form .inline input {
        min-height: auto;
        width: 18px;
        height: 18px;
      }

      .demand-form .span-2 {
        grid-column: 1 / -1;
      }

      .demand-table-wrap {
        overflow: auto;
      }

      .demand-grid {
        min-width: 760px;
      }

      .rate-rule-grid {
        min-width: 980px;
      }

      .demand-grid tr.selected {
        background: #eff6ff;
      }

      .row-actions button,
      .demand-tabs button {
        cursor: pointer;
      }

      .row-actions button {
        border: 1px solid #cbd5e1;
        border-radius: 6px;
        background: #fff;
        padding: 6px 8px;
        font-weight: 700;
      }

      .row-actions .warn {
        color: #991b1b;
      }

      .row-actions button:disabled {
        cursor: not-allowed;
        opacity: 0.5;
      }

      .empty {
        color: #64748b;
        padding: 14px;
      }

      .demand-note {
        margin: 0;
        padding: 8px 10px;
        border: 1px solid #fde68a;
        border-radius: 6px;
        background: #fffbeb;
        color: #92400e;
        font-size: 12px;
        font-weight: 700;
      }

      .approval-chip {
        display: inline-flex;
        min-width: 88px;
        justify-content: center;
        border-radius: 999px;
        padding: 4px 8px;
        background: #f1f5f9;
        color: #334155;
        font-size: 12px;
        font-weight: 800;
      }

      .approval-chip.pending {
        background: #fff7ed;
        color: #9a3412;
      }

      .approval-chip.approved {
        background: #eff6ff;
        color: #1d4ed8;
      }

      .approval-chip.applied {
        background: #ecfdf5;
        color: #047857;
      }

      .demand-alert {
        padding: 10px 12px;
        border-radius: 6px;
        font-weight: 700;
      }

      .demand-alert.success {
        background: #ecfdf5;
        color: #065f46;
      }

      .demand-alert.error {
        background: #fef2f2;
        color: #991b1b;
      }

      .result-grid {
        display: grid;
        grid-template-columns: repeat(4, minmax(0, 1fr));
        gap: 10px;
        margin: 0 0 12px;
      }

      .result-grid div {
        border: 1px solid #e2e8f0;
        border-radius: 8px;
        padding: 10px;
      }

      .result-grid dt {
        font-size: 12px;
        color: #64748b;
      }

      .result-grid dd {
        margin: 0;
        font-weight: 800;
        color: #0f172a;
      }

      @media (max-width: 920px) {
        .demand-layout {
          grid-template-columns: 1fr;
        }

        .result-grid {
          grid-template-columns: repeat(2, minmax(0, 1fr));
        }
      }
    `,
  ],
})
export class HolidaySeasonCalendarPageComponent implements OnInit, OnDestroy {
  private readonly api = inject(DemandCalendarService);
  private readonly rateInventory = inject(RateInventoryService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  readonly tabs: { key: DemandCalendarTab; label: string }[] = [
    { key: 'calendars', label: 'Holiday Calendars' },
    { key: 'dates', label: 'Holiday Dates' },
    { key: 'mapping', label: 'Hotel Mapping' },
    { key: 'import', label: 'Import Holidays' },
    { key: 'seasons', label: 'Seasons' },
    { key: 'ranges', label: 'Date Ranges' },
    { key: 'rules', label: 'Rate Rules' },
  ];
  readonly calendarScopes = ['National', 'State', 'City', 'Hotel', 'Bank', 'Custom'];
  readonly holidayTypes = ['NationalHoliday', 'StateHoliday', 'BankHoliday', 'ReligiousFestival', 'LocalFestival', 'SchoolVacation', 'WeddingSeason', 'LongWeekend', 'LocalEvent', 'CustomHotelEvent'];
  readonly seasonTypes = ['PeakSeason', 'ShoulderSeason', 'LowSeason', 'FestivalSeason', 'WeddingSeason', 'SchoolVacation', 'WeekendSeason', 'CustomSeason'];
  readonly demandLevels = ['Low', 'Normal', 'High', 'Peak'];
  readonly reviewStatuses = ['Draft', 'NeedsReview', 'Confirmed', 'Rejected'];
  readonly adjustmentTypes = ['None', 'FixedIncrease', 'FixedDecrease', 'PercentageIncrease', 'PercentageDecrease', 'OverrideRate'];

  activeTab: DemandCalendarTab = 'calendars';
  hotels: RateInventoryLookup[] = [];
  roomTypes: RateInventoryLookup[] = [];
  ratePlans: RateInventoryLookup[] = [];
  calendars: HolidayCalendar[] = [];
  holidayItems: HolidayCalendarItem[] = [];
  mappings: HotelHolidayCalendarMapping[] = [];
  seasons: Season[] = [];
  seasonRanges: SeasonDateRange[] = [];
  rateRules: SeasonRateRule[] = [];
  importResult: HolidayImportBatch | null = null;
  hotelId = '';
  selectedCalendarId = '';
  selectedSeasonId = '';
  year = new Date().getFullYear();
  status = 'Active';
  message = '';
  error = '';
  loading = false;
  editingCalendarId = '';
  editingItemId = '';
  editingMappingId = '';
  editingSeasonId = '';
  editingRangeId = '';
  editingRateRuleId = '';
  importText = '';
  importFileName = '';

  calendarDraft: UpsertHolidayCalendarRequest = this.emptyCalendarDraft();
  itemDraft: UpsertHolidayCalendarItemRequest = this.emptyItemDraft();
  mappingDraft: UpsertHotelHolidayCalendarMappingRequest = this.emptyMappingDraft();
  seasonDraft: UpsertSeasonRequest = this.emptySeasonDraft();
  rangeDraft: UpsertSeasonDateRangeRequest = this.emptyRangeDraft();
  rateRuleDraft: UpsertSeasonRateRuleRequest = this.emptyRateRuleDraft();

  ngOnInit(): void {
    this.registerShellFilters();
    forkJoin({
      hotels: this.rateInventory.listHotels(),
      calendars: this.api.listHolidayCalendars({ year: this.year, status: this.status }),
    }).subscribe({
      next: result => {
        this.hotels = result.hotels;
        this.hotelId = this.hotels[0]?.id ?? '';
        this.calendars = result.calendars;
        this.selectedCalendarId = this.calendars[0]?.holidayCalendarId ?? '';
        this.calendarDraft = this.emptyCalendarDraft();
        this.seasonDraft = this.emptySeasonDraft();
        this.registerShellFilters();
        this.loadRateLookups();
        this.loadSeasons();
        this.loadItems();
        this.loadMappings();
      },
      error: () => this.error = 'Unable to load holiday calendar setup data.',
    });
  }

  ngOnDestroy(): void {
    this.unregisterShellFilters?.();
  }

  refreshAll(): void {
    this.loadCalendars();
    this.loadItems();
    this.loadMappings();
    this.loadSeasons();
    this.loadRateLookups();
  }

  loadCalendars(): void {
    this.api.listHolidayCalendars({ hotelId: this.hotelId || null, year: this.year, status: this.status || null }).subscribe({
      next: calendars => {
        this.calendars = calendars;
        if (this.selectedCalendarId && !calendars.some(calendar => calendar.holidayCalendarId === this.selectedCalendarId)) {
          this.selectedCalendarId = calendars[0]?.holidayCalendarId ?? '';
        }
        this.loadItems();
      },
      error: () => this.error = 'Unable to load holiday calendars.',
    });
  }

  loadItems(): void {
    if (!this.selectedCalendarId) {
      this.holidayItems = [];
      return;
    }

    this.api.listHolidayCalendarItems(this.selectedCalendarId, { status: this.status || null }).subscribe({
      next: items => this.holidayItems = items,
      error: () => this.error = 'Unable to load holiday dates.',
    });
  }

  loadMappings(): void {
    if (!this.hotelId) {
      this.mappings = [];
      return;
    }

    this.api.listHotelHolidayCalendarMappings(this.hotelId).subscribe({
      next: mappings => this.mappings = mappings,
      error: () => this.error = 'Unable to load hotel calendar mappings.',
    });
  }

  loadRateLookups(): void {
    if (!this.hotelId) {
      this.roomTypes = [];
      this.ratePlans = [];
      return;
    }

    forkJoin({
      roomTypes: this.rateInventory.listRoomTypeLookups(this.hotelId),
      ratePlans: this.rateInventory.listRatePlanLookups(this.hotelId),
    }).subscribe({
      next: result => {
        this.roomTypes = result.roomTypes;
        this.ratePlans = result.ratePlans;
      },
      error: () => this.error = 'Unable to load rate lookups.',
    });
  }

  loadSeasons(): void {
    if (!this.hotelId) {
      this.seasons = [];
      this.selectedSeasonId = '';
      this.seasonRanges = [];
      this.rateRules = [];
      return;
    }

    this.api.listSeasons(this.hotelId, { year: this.year, status: this.status || null }).subscribe({
      next: seasons => {
        this.seasons = seasons;
        if (this.selectedSeasonId && !seasons.some(season => season.seasonId === this.selectedSeasonId)) {
          this.selectedSeasonId = seasons[0]?.seasonId ?? '';
        } else if (!this.selectedSeasonId) {
          this.selectedSeasonId = seasons[0]?.seasonId ?? '';
        }
        this.loadSeasonRanges();
        this.loadRateRules();
      },
      error: () => this.error = 'Unable to load seasons.',
    });
  }

  loadSeasonRanges(): void {
    if (!this.hotelId || !this.selectedSeasonId) {
      this.seasonRanges = [];
      return;
    }

    this.api.listSeasonDateRanges(this.hotelId, this.selectedSeasonId).subscribe({
      next: ranges => this.seasonRanges = ranges,
      error: () => this.error = 'Unable to load season date ranges.',
    });
  }

  loadRateRules(): void {
    if (!this.hotelId || !this.selectedSeasonId) {
      this.rateRules = [];
      return;
    }

    this.api.listSeasonRateRules(this.hotelId, this.selectedSeasonId).subscribe({
      next: rules => this.rateRules = rules,
      error: () => this.error = 'Unable to load season rate rules.',
    });
  }

  hotelChanged(): void {
    this.resetMappingDraft();
    this.resetSeasonDraft();
    this.resetRangeDraft();
    this.resetRateRuleDraft();
    this.registerShellFilters();
    this.loadCalendars();
    this.loadMappings();
    this.loadRateLookups();
    this.loadSeasons();
  }

  calendarChanged(): void {
    this.resetItemDraft();
    this.loadItems();
  }

  seasonChanged(): void {
    this.resetRangeDraft();
    this.resetRateRuleDraft();
    this.loadSeasonRanges();
    this.loadRateRules();
  }

  selectCalendar(calendar: HolidayCalendar): void {
    this.selectedCalendarId = calendar.holidayCalendarId;
    this.activeTab = 'dates';
    this.loadItems();
  }

  saveCalendar(): void {
    this.clearMessages();
    const request = { ...this.calendarDraft, calendarCode: this.calendarDraft.calendarCode.trim().toUpperCase(), yearNumber: Number(this.calendarDraft.yearNumber) };
    const action: Observable<unknown> = this.editingCalendarId
      ? this.api.updateHolidayCalendar(this.editingCalendarId, request)
      : this.api.createHolidayCalendar(request);
    action.subscribe({
      next: () => {
        this.message = 'Holiday calendar saved.';
        this.resetCalendarDraft();
        this.loadCalendars();
      },
      error: (error: unknown) => this.error = this.errorMessage(error, 'Unable to save holiday calendar.'),
    });
  }

  editCalendar(calendar: HolidayCalendar): void {
    this.editingCalendarId = calendar.holidayCalendarId;
    this.calendarDraft = {
      calendarCode: calendar.calendarCode,
      calendarName: calendar.calendarName,
      countryCode: calendar.countryCode,
      stateCode: calendar.stateCode,
      cityName: calendar.cityName,
      calendarScope: calendar.calendarScope,
      yearNumber: calendar.yearNumber,
      isSystemCalendar: calendar.isSystemCalendar,
      status: calendar.status,
    };
  }

  deleteCalendar(calendar: HolidayCalendar): void {
    if (!window.confirm(`Disable ${calendar.calendarName}?`)) return;
    this.api.deleteHolidayCalendar(calendar.holidayCalendarId).subscribe({
      next: () => {
        this.message = 'Holiday calendar disabled.';
        this.loadCalendars();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to disable holiday calendar.'),
    });
  }

  saveHolidayItem(): void {
    if (!this.selectedCalendarId) return;
    this.clearMessages();
    const request = { ...this.itemDraft, holidayCalendarId: this.selectedCalendarId };
    const action: Observable<unknown> = this.editingItemId
      ? this.api.updateHolidayCalendarItem(this.editingItemId, request)
      : this.api.createHolidayCalendarItem(this.selectedCalendarId, request);
    action.subscribe({
      next: () => {
        this.message = 'Holiday date saved.';
        this.resetItemDraft();
        this.loadItems();
      },
      error: (error: unknown) => this.error = this.errorMessage(error, 'Unable to save holiday date.'),
    });
  }

  editHolidayItem(item: HolidayCalendarItem): void {
    this.editingItemId = item.holidayCalendarItemId;
    this.itemDraft = { ...item };
  }

  deleteHolidayItem(item: HolidayCalendarItem): void {
    if (!window.confirm(`Disable ${item.holidayName}?`)) return;
    this.api.deleteHolidayCalendarItem(item.holidayCalendarItemId).subscribe({
      next: () => {
        this.message = 'Holiday date disabled.';
        this.loadItems();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to disable holiday date.'),
    });
  }

  saveMapping(): void {
    if (!this.hotelId) return;
    this.clearMessages();
    const request = { ...this.mappingDraft, priority: Number(this.mappingDraft.priority ?? 0) };
    const action: Observable<unknown> = this.editingMappingId
      ? this.api.updateHotelHolidayCalendarMapping(this.hotelId, this.editingMappingId, request)
      : this.api.createHotelHolidayCalendarMapping(this.hotelId, request);
    action.subscribe({
      next: () => {
        this.message = 'Hotel mapping saved.';
        this.resetMappingDraft();
        this.loadMappings();
      },
      error: (error: unknown) => this.error = this.errorMessage(error, 'Unable to save hotel mapping.'),
    });
  }

  editMapping(mapping: HotelHolidayCalendarMapping): void {
    this.editingMappingId = mapping.id;
    this.mappingDraft = {
      holidayCalendarId: mapping.holidayCalendarId,
      isPrimary: mapping.isPrimary,
      applyToPlanner: mapping.applyToPlanner,
      applyToRateRules: mapping.applyToRateRules,
      priority: mapping.priority,
      status: mapping.status,
    };
  }

  deleteMapping(mapping: HotelHolidayCalendarMapping): void {
    if (!this.hotelId) return;
    if (!window.confirm(`Disable ${mapping.calendarName || 'mapping'}?`)) return;
    this.api.deleteHotelHolidayCalendarMapping(this.hotelId, mapping.id).subscribe({
      next: () => {
        this.message = 'Hotel mapping disabled.';
        this.loadMappings();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to disable hotel mapping.'),
    });
  }

  selectSeason(season: Season): void {
    this.selectedSeasonId = season.seasonId;
    this.activeTab = 'ranges';
    this.loadSeasonRanges();
    this.loadRateRules();
  }

  saveSeason(): void {
    if (!this.hotelId) return;
    this.clearMessages();
    const request = { ...this.seasonDraft, seasonCode: this.seasonDraft.seasonCode.trim().toUpperCase() };
    const action: Observable<unknown> = this.editingSeasonId
      ? this.api.updateSeason(this.hotelId, this.editingSeasonId, request)
      : this.api.createSeason(this.hotelId, request);
    action.subscribe({
      next: () => {
        this.message = 'Season saved.';
        this.resetSeasonDraft();
        this.loadSeasons();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to save season.'),
    });
  }

  editSeason(season: Season): void {
    this.editingSeasonId = season.seasonId;
    this.seasonDraft = {
      seasonCode: season.seasonCode,
      seasonName: season.seasonName,
      seasonNameLocal: season.seasonNameLocal,
      seasonType: season.seasonType,
      demandLevel: season.demandLevel,
      displayColor: season.displayColor,
      iconName: season.iconName,
      isRateImpact: season.isRateImpact,
      status: season.status,
    };
  }

  deleteSeason(season: Season): void {
    if (!this.hotelId) return;
    if (!window.confirm(`Disable ${season.seasonName}?`)) return;
    this.api.deleteSeason(this.hotelId, season.seasonId).subscribe({
      next: () => {
        this.message = 'Season disabled.';
        this.loadSeasons();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to disable season.'),
    });
  }

  saveSeasonRange(): void {
    if (!this.hotelId || !this.selectedSeasonId) return;
    this.clearMessages();
    const request = { ...this.rangeDraft };
    const action: Observable<unknown> = this.editingRangeId
      ? this.api.updateSeasonDateRange(this.hotelId, this.editingRangeId, request)
      : this.api.createSeasonDateRange(this.hotelId, this.selectedSeasonId, request);
    action.subscribe({
      next: () => {
        this.message = 'Season date range saved.';
        this.resetRangeDraft();
        this.loadSeasonRanges();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to save season date range.'),
    });
  }

  editSeasonRange(range: SeasonDateRange): void {
    this.editingRangeId = range.seasonDateRangeId;
    this.rangeDraft = {
      fromDate: range.fromDate,
      toDate: range.toDate,
      appliesToWeekdays: range.appliesToWeekdays,
      appliesToWeekends: range.appliesToWeekends,
      notes: range.notes,
      status: range.status,
    };
  }

  deleteSeasonRange(range: SeasonDateRange): void {
    if (!this.hotelId) return;
    if (!window.confirm('Disable this season date range?')) return;
    this.api.deleteSeasonDateRange(this.hotelId, range.seasonDateRangeId).subscribe({
      next: () => {
        this.message = 'Season date range disabled.';
        this.loadSeasonRanges();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to disable season date range.'),
    });
  }

  saveSeasonRateRule(): void {
    if (!this.hotelId || !this.selectedSeasonId) return;
    this.clearMessages();
    const request: UpsertSeasonRateRuleRequest = {
      ...this.rateRuleDraft,
      roomTypeId: this.rateRuleDraft.roomTypeId || null,
      ratePlanId: this.rateRuleDraft.ratePlanId || null,
      adjustmentValue: Number(this.rateRuleDraft.adjustmentValue ?? 0),
      minimumStay: this.nullableNumber(this.rateRuleDraft.minimumStay),
      maximumStay: this.nullableNumber(this.rateRuleDraft.maximumStay),
    };
    const action: Observable<unknown> = this.editingRateRuleId
      ? this.api.updateSeasonRateRule(this.hotelId, this.editingRateRuleId, request)
      : this.api.createSeasonRateRule(this.hotelId, this.selectedSeasonId, request);
    action.subscribe({
      next: () => {
        this.message = 'Season rate rule saved.';
        this.resetRateRuleDraft();
        this.loadRateRules();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to save season rate rule.'),
    });
  }

  editSeasonRateRule(rule: SeasonRateRule): void {
    this.editingRateRuleId = rule.seasonRateRuleId;
    this.rateRuleDraft = {
      roomTypeId: rule.roomTypeId || '',
      ratePlanId: rule.ratePlanId || '',
      adjustmentType: rule.adjustmentType,
      adjustmentValue: rule.adjustmentValue,
      minimumStay: rule.minimumStay,
      maximumStay: rule.maximumStay,
      stopSell: rule.stopSell,
      closedToArrival: rule.closedToArrival,
      closedToDeparture: rule.closedToDeparture,
      status: rule.status,
    };
  }

  submitRateRule(rule: SeasonRateRule): void {
    if (!this.hotelId) return;
    this.clearMessages();
    this.api.submitSeasonRateRuleForApproval(this.hotelId, rule.seasonRateRuleId).subscribe({
      next: () => {
        this.message = 'Rate rule submitted for approval.';
        this.loadRateRules();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to submit rate rule.'),
    });
  }

  approveRateRule(rule: SeasonRateRule): void {
    if (!this.hotelId) return;
    this.clearMessages();
    this.api.approveSeasonRateRule(this.hotelId, rule.seasonRateRuleId).subscribe({
      next: () => {
        this.message = 'Rate rule approved.';
        this.loadRateRules();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to approve rate rule.'),
    });
  }

  applyRateRule(rule: SeasonRateRule): void {
    if (!this.hotelId) return;
    if (!window.confirm('Apply this approved rate rule to existing room-rate calendar rows?')) return;
    this.clearMessages();
    this.api.applySeasonRateRule(this.hotelId, rule.seasonRateRuleId).subscribe({
      next: result => {
        this.message = `Rate rule applied to ${result.appliedRows} row${result.appliedRows === 1 ? '' : 's'}.`;
        this.loadRateRules();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to apply rate rule.'),
    });
  }

  deleteRateRule(rule: SeasonRateRule): void {
    if (!this.hotelId) return;
    if (!window.confirm('Disable this season rate rule?')) return;
    this.api.deleteSeasonRateRule(this.hotelId, rule.seasonRateRuleId).subscribe({
      next: () => {
        this.message = 'Season rate rule disabled.';
        this.loadRateRules();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to disable season rate rule.'),
    });
  }

  importRows(): void {
    if (!this.selectedCalendarId) return;
    this.clearMessages();
    this.api.importHolidayCalendarItems(this.selectedCalendarId, {
      sourceType: 'Spreadsheet',
      fileName: this.importFileName || null,
      rows: this.parseImportRows(this.importText),
    }).subscribe({
      next: result => {
        this.importResult = result;
        this.message = result.invalidRows ? 'Import staged with row errors to review.' : 'Import staged for review.';
        this.loadItems();
      },
      error: error => this.error = this.errorMessage(error, 'Unable to import holidays.'),
    });
  }

  loadImportSample(): void {
    this.importText = [
      '2026-08-15,Independence Day,NationalHoliday,High,true,true,#FFF3CD,National holiday',
      '2026-08-17,Local Trade Fair,CustomHotelEvent,Peak,false,true,#EDE9FE,Expected room demand',
    ].join('\n');
  }

  resetCalendarDraft(): void {
    this.editingCalendarId = '';
    this.calendarDraft = this.emptyCalendarDraft();
  }

  resetItemDraft(): void {
    this.editingItemId = '';
    this.itemDraft = this.emptyItemDraft();
  }

  resetMappingDraft(): void {
    this.editingMappingId = '';
    this.mappingDraft = this.emptyMappingDraft();
  }

  resetSeasonDraft(): void {
    this.editingSeasonId = '';
    this.seasonDraft = this.emptySeasonDraft();
  }

  resetRangeDraft(): void {
    this.editingRangeId = '';
    this.rangeDraft = this.emptyRangeDraft();
  }

  resetRateRuleDraft(): void {
    this.editingRateRuleId = '';
    this.rateRuleDraft = this.emptyRateRuleDraft();
  }

  t(key: string, fallback: string): string {
    return this.translations.translateOrDefault(key, fallback);
  }

  label(value: string | null | undefined): string {
    return value ? value.replace(/([a-z0-9])([A-Z])/g, '$1 $2') : '-';
  }

  yesNo(value: boolean): string {
    return value ? 'Yes' : 'No';
  }

  rateRuleScope(rule: SeasonRateRule): string {
    const roomType = rule.roomTypeId ? this.roomTypes.find(item => item.id === rule.roomTypeId)?.name || 'Room type' : 'All room types';
    const ratePlan = rule.ratePlanId ? this.ratePlans.find(item => item.id === rule.ratePlanId)?.name || 'Rate plan' : 'All rate plans';
    return `${roomType} / ${ratePlan}`;
  }

  stayLabel(rule: SeasonRateRule): string {
    const minimum = rule.minimumStay ? `Min ${rule.minimumStay}` : 'No min';
    const maximum = rule.maximumStay ? `Max ${rule.maximumStay}` : 'No max';
    return `${minimum}, ${maximum}`;
  }

  private registerShellFilters(): void {
    const config = this.holidayShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private holidayShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'rate-inventory-holiday-season-calendar',
      title: this.t('rateInventory.filtersTitle', 'Rate and inventory filters'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
        },
        {
          id: 'year',
          label: this.t('rateInventory.year', 'Year'),
          type: 'text',
          width: 'sm',
        },
        {
          id: 'status',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: [
            { label: this.t('common.all', 'All'), value: '' },
            { label: 'Active', value: 'Active' },
            { label: 'Inactive', value: 'Inactive' },
          ],
        },
      ],
      values: {
        hotelId: this.hotelId,
        year: String(this.year),
        status: this.status,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.selectHotel', 'Select Hotel'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
    ];
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const nextHotelId = values['hotelId'] || '';
    const hotelChanged = nextHotelId !== this.hotelId;

    this.hotelId = nextHotelId;
    this.year = this.coerceYear(values['year']);
    this.status = values['status'] || '';
    this.registerShellFilters();

    if (hotelChanged) {
      this.hotelChanged();
      return;
    }

    this.refreshAll();
  }

  private coerceYear(value: string | undefined): number {
    const parsed = Number(value);
    if (!Number.isFinite(parsed)) {
      return new Date().getFullYear();
    }

    return Math.min(2100, Math.max(2000, Math.trunc(parsed)));
  }

  restrictionLabel(rule: SeasonRateRule): string {
    const values = [
      rule.stopSell ? 'Stop sell' : null,
      rule.closedToArrival ? 'CTA' : null,
      rule.closedToDeparture ? 'CTD' : null,
    ].filter(Boolean);
    return values.length ? values.join(', ') : '-';
  }

  private emptyCalendarDraft(): UpsertHolidayCalendarRequest {
    return {
      calendarCode: '',
      calendarName: '',
      countryCode: 'IN',
      stateCode: '',
      cityName: '',
      calendarScope: 'National',
      yearNumber: this.year,
      isSystemCalendar: false,
      status: 'Active',
    };
  }

  private emptyItemDraft(): UpsertHolidayCalendarItemRequest {
    return {
      holidayCalendarId: this.selectedCalendarId || null,
      holidayDate: new Date().toISOString().slice(0, 10),
      holidayName: '',
      holidayNameLocal: '',
      holidayType: 'NationalHoliday',
      isFullDay: true,
      startTime: null,
      endTime: null,
      demandLevel: 'High',
      displayColor: '#FFF3CD',
      iconName: '',
      isPublicHoliday: true,
      isRateImpact: false,
      notes: '',
      status: 'Active',
      reviewStatus: 'Confirmed',
    };
  }

  private emptyMappingDraft(): UpsertHotelHolidayCalendarMappingRequest {
    return {
      holidayCalendarId: this.selectedCalendarId || '',
      isPrimary: false,
      applyToPlanner: true,
      applyToRateRules: false,
      priority: 100,
      status: 'Active',
    };
  }

  private emptySeasonDraft(): UpsertSeasonRequest {
    return {
      seasonCode: '',
      seasonName: '',
      seasonNameLocal: '',
      seasonType: 'PeakSeason',
      demandLevel: 'Peak',
      displayColor: '#F8D7DA',
      iconName: 'trending-up',
      isRateImpact: true,
      status: 'Active',
    };
  }

  private emptyRangeDraft(): UpsertSeasonDateRangeRequest {
    const fromDate = `${this.year}-12-20`;
    const toDate = `${this.year + 1}-01-05`;
    return {
      fromDate,
      toDate,
      appliesToWeekdays: true,
      appliesToWeekends: true,
      notes: '',
      status: 'Active',
    };
  }

  private emptyRateRuleDraft(): UpsertSeasonRateRuleRequest {
    return {
      roomTypeId: '',
      ratePlanId: '',
      adjustmentType: 'PercentageIncrease',
      adjustmentValue: 30,
      minimumStay: 2,
      maximumStay: null,
      stopSell: false,
      closedToArrival: false,
      closedToDeparture: false,
      status: 'Active',
    };
  }

  private parseImportRows(value: string): HolidayImportRowRequest[] {
    return value
      .split(/\r?\n/)
      .map(line => line.trim())
      .filter(Boolean)
      .map((line, index) => {
        const [holidayDate, holidayName, holidayType, demandLevel, isPublicHoliday, isRateImpact, displayColor, ...notes] = line.split(',').map(part => part.trim());
        return {
          rowNumber: index + 1,
          holidayDate,
          holidayName,
          holidayType,
          demandLevel,
          isPublicHoliday: this.parseBoolean(isPublicHoliday),
          isRateImpact: this.parseBoolean(isRateImpact),
          displayColor,
          notes: notes.join(', ') || null,
        };
      });
  }

  private parseBoolean(value: string | undefined): boolean | null {
    if (!value) return null;
    if (['true', 'yes', '1', 'y'].includes(value.toLowerCase())) return true;
    if (['false', 'no', '0', 'n'].includes(value.toLowerCase())) return false;
    return null;
  }

  private nullableNumber(value: number | string | null | undefined): number | null {
    if (value === null || value === undefined || value === '') return null;
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : null;
  }

  private clearMessages(): void {
    this.message = '';
    this.error = '';
  }

  private errorMessage(error: unknown, fallback: string): string {
    const response = error as { error?: { message?: string; errors?: Record<string, string[]> } };
    const firstError = response.error?.errors ? Object.values(response.error.errors).flat()[0] : null;
    return firstError || response.error?.message || fallback;
  }
}
