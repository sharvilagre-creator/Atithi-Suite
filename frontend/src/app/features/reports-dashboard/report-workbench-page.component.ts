import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Subscription } from 'rxjs';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { ReportColumn, ReportDefinition, ReportExportFormat, ReportQuery, ReportResult, ReportRow } from '../../core/models/reports-dashboard.model';
import { LanguageService } from '../../core/services/language.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../core/services/reports-dashboard.service';
import { TranslationService } from '../../core/services/translation.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-report-workbench-page',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityPagerComponent],
  template: `
    <section class="rw-page">
      <header class="rw-heading">
        <section class="rw-title">
          <p>{{ reportCategoryText }}</p>
          <h1>{{ reportNameText }}</h1>
          <section class="rw-meta">
            <span>{{ selectedHotelName }}</span>
            <span>{{ t('reports.meta.dateRange', '{from} to {to}', { from: fromDate, to: toDate }) }}</span>
            <span>{{ t('reports.meta.records', '{count} records', { count: totalCount }) }}</span>
          </section>
        </section>
        <section class="rw-heading-actions">
          <button class="rw-secondary" type="button" (click)="print()" [disabled]="!report">{{ 'reports.actions.print' | t }}</button>
          <button class="rw-secondary" type="button" (click)="export('Excel')" [disabled]="!report || exporting">{{ 'reports.actions.exportExcel' | t }}</button>
          <button class="rw-secondary" type="button" (click)="export('Pdf')" [disabled]="!report || exporting">{{ 'reports.actions.exportPdf' | t }}</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="rw-alert">{{ errorMessage }}</section>
      }
      @if (exportMessage) {
        <section class="rw-export">{{ exportMessage }}</section>
      }

      <section class="rw-toolbar" [attr.aria-label]="t('reports.filters.title', 'Report filters')">
        <label>
          <span>{{ 'reports.filters.report' | t }}</span>
          <select [(ngModel)]="reportCode" (ngModelChange)="reportChanged($event)">
            @for (definition of definitions; track definition.reportCode) {
              <option [value]="definition.reportCode">{{ reportTitle(definition.reportCode, definition.reportName) }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ 'reports.filters.hotel' | t }}</span>
          <select [(ngModel)]="hotelId">
            <option value="">{{ 'reports.filters.allHotels' | t }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ 'reports.filters.fromDate' | t }}</span>
          <input type="date" [(ngModel)]="fromDate" />
        </label>
        <label>
          <span>{{ 'reports.filters.toDate' | t }}</span>
          <input type="date" [(ngModel)]="toDate" />
        </label>
        <label>
          <span>{{ 'reports.filters.bookingStatus' | t }}</span>
          <select [(ngModel)]="bookingStatus">
            <option value="">{{ 'reports.filters.all' | t }}</option>
            <option value="Confirmed">{{ 'status.booking.confirmed' | t }}</option>
            <option value="CheckedIn">{{ 'status.booking.checkedIn' | t }}</option>
            <option value="CheckedOut">{{ 'status.booking.checkedOut' | t }}</option>
            <option value="Cancelled">{{ 'status.booking.cancelled' | t }}</option>
            <option value="NoShow">{{ 'status.booking.noShow' | t }}</option>
            <option value="Hold">{{ 'status.booking.hold' | t }}</option>
          </select>
        </label>
        <label>
          <span>{{ 'reports.filters.paymentStatus' | t }}</span>
          <select [(ngModel)]="paymentStatus">
            <option value="">{{ 'reports.filters.all' | t }}</option>
            <option value="Unpaid">{{ 'status.payment.unpaid' | t }}</option>
            <option value="PartiallyPaid">{{ 'status.payment.partiallyPaid' | t }}</option>
            <option value="Paid">{{ 'status.payment.paid' | t }}</option>
            <option value="RefundDue">{{ 'status.payment.refundDue' | t }}</option>
            <option value="Refunded">{{ 'status.payment.refunded' | t }}</option>
          </select>
        </label>
        <label>
          <span>{{ t('reports.filters.overlayType', 'Demand Overlay') }}</span>
          <select [(ngModel)]="overlayType">
            <option value="">{{ t('reports.filters.allDemandDates', 'All demand dates') }}</option>
            @for (option of overlayTypeOptions; track option.value) {
              <option [value]="option.value">{{ option.label }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('reports.filters.demandLevel', 'Demand Level') }}</span>
          <select [(ngModel)]="demandLevel">
            <option value="">{{ t('reports.filters.allDemandLevels', 'All demand levels') }}</option>
            @for (option of demandLevelOptions; track option.value) {
              <option [value]="option.value">{{ option.label }}</option>
            }
          </select>
        </label>
        <label class="search-field">
          <span>{{ 'reports.filters.search' | t }}</span>
          <input type="search" [(ngModel)]="searchText" [placeholder]="t('reports.filters.searchPlaceholder', 'Booking, guest, invoice, receipt')" (keyup.enter)="viewReport()" />
        </label>
        <section class="rw-actions">
          <button class="rw-primary" type="button" (click)="viewReport()" [disabled]="loading || !reportCode">
            {{ loading ? ('reports.actions.loading' | t) : ('reports.actions.viewReport' | t) }}
          </button>
          <button type="button" (click)="reset()">{{ 'reports.actions.reset' | t }}</button>
        </section>
      </section>

      <section class="rw-summary">
        <article class="records">
          <span>{{ 'reports.summary.totalRecords' | t }}</span>
          <strong>{{ report?.summary?.totalRecords || 0 }}</strong>
        </article>
        <article class="amount">
          <span>{{ 'reports.summary.totalAmount' | t }}</span>
          <strong>{{ money(report?.summary?.totalAmount || 0) }}</strong>
        </article>
        <article class="paid">
          <span>{{ 'reports.summary.totalPaid' | t }}</span>
          <strong>{{ money(report?.summary?.totalPaid || 0) }}</strong>
        </article>
        <article class="balance">
          <span>{{ 'reports.summary.totalBalance' | t }}</span>
          <strong>{{ money(report?.summary?.totalBalance || 0) }}</strong>
        </article>
      </section>

      <section class="rw-report">
        <header>
          <section>
            <h2>{{ reportCategoryText || ('reports.common.report' | t) }}</h2>
            <span>{{ reportNameText || ('reports.common.reportResults' | t) }}</span>
          </section>
        </header>

        <section class="rw-table-wrap app-list-table-wrap">
          <table class="app-list-table report-workbench-grid">
            <thead>
              <tr>
                @for (column of columns; track column.key) {
                  <th
                    class="report-sort-header"
                    [class.right]="column.align === 'right'"
                    [class.amenity-dom-sortable]="true"
                    [class.amenity-dom-sort-asc]="sortBy === column.key && sortDirection === 'asc'"
                    [class.amenity-dom-sort-desc]="sortBy === column.key && sortDirection === 'desc'"
                    [attr.aria-sort]="ariaSort(column.key)"
                  >
                    <button
                      class="amenity-sort-button"
                      type="button"
                      [class.is-active]="sortBy === column.key"
                      [class.asc]="sortBy === column.key && sortDirection === 'asc'"
                      [class.desc]="sortBy === column.key && sortDirection === 'desc'"
                      (click)="sort(column.key)"
                    >
                      {{ columnLabel(column) }}
                    </button>
                  </th>
                }
              </tr>
            </thead>
            <tbody>
              @for (row of rows; track rowKey(row, $index)) {
                <tr>
                  @for (column of columns; track column.key) {
                    <td [attr.data-label]="columnLabel(column)" [class.right]="column.align === 'right'" [class.money-cell]="column.dataType === 'currency'">{{ format(row, column) }}</td>
                  }
                </tr>
              } @empty {
                <tr><td class="rw-empty" [attr.colspan]="columns.length || 1">{{ loading ? ('reports.loadingReport' | t) : ('reports.noRecordsFound' | t) }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <app-amenity-pager
          [length]="totalCount"
          [pageIndex]="pageNumber - 1"
          [pageSize]="pageSize"
          [pageSizeOptions]="[25, 50, 100]"
          [enableExport]="false"
          [enableDomSorting]="false"
          (page)="changePage($event)"
        />
      </section>
    </section>
  `,
  styles: [`
    :host { display: table-cell; width: auto; height: calc(100vh - 60px); min-width: 0; min-height: 0; vertical-align: top; background: #f3f7fb; }
    .rw-page { display: grid; align-content: start; gap: 12px; width: 100%; height: calc(100vh - 60px); min-width: 0; min-height: 0; box-sizing: border-box; padding: clamp(10px, 1.4vw, 18px); padding-bottom: clamp(110px, 12vh, 150px); overflow-x: hidden; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #91a5b9 #e6edf4; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #f3f7fb; color: #14263b; font-family: Raleway, Arial, sans-serif; }
    .rw-page > * { min-width: 0; }
    .rw-page::-webkit-scrollbar { width: 11px; height: 11px; }
    .rw-page::-webkit-scrollbar-track { background: #e6edf4; }
    .rw-page::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .rw-page::-webkit-scrollbar-thumb:hover { background: #6f849a; }
    .rw-heading { display: flex; justify-content: space-between; gap: 16px; align-items: center; padding: 16px 18px; border: 1px solid #c8d6e5; border-top: 3px solid #0b6770; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .04); }
    .rw-title { display: grid; gap: 5px; min-width: 0; }
    .rw-heading p, .rw-heading h1 { margin: 0; }
    .rw-heading p { color: #0b6770; font-size: 11px; font-weight: 900; text-transform: uppercase; }
    .rw-heading h1 { color: #102b4a; font-size: clamp(20px, 2vw, 28px); font-weight: 800; line-height: 1.15; }
    .rw-meta { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
    .rw-meta span { display: inline-flex; min-height: 24px; align-items: center; border: 1px solid #d4e0eb; background: #f8fbfd; color: #4b6178; padding: 2px 9px; font-size: 12px; font-weight: 800; }
    .rw-heading-actions { display: flex; align-items: center; justify-content: flex-end; gap: 8px; flex-wrap: wrap; }
    .rw-toolbar { display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: 10px; align-items: end; padding: 12px; border: 1px solid #c8d6e5; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); }
    label { display: grid; min-width: 0; gap: 5px; color: #435872; font-size: 11px; font-weight: 900; }
    input, select { width: 100%; min-width: 0; height: 36px; box-sizing: border-box; border: 1px solid #bac8d8; background: #fff; color: #122338; padding: 0 10px; font: inherit; font-size: 12px; font-weight: 800; }
    input:focus, select:focus { border-color: #0b6770; outline: 2px solid rgba(11, 103, 112, .14); outline-offset: 0; }
    button { min-height: 36px; box-sizing: border-box; border: 1px solid #9daec2; background: #fff; color: #102b4a; padding: 8px 12px; font-size: 12px; font-weight: 900; text-align: center; white-space: nowrap; }
    button:not(:disabled):hover { border-color: #0b6770; background: #eaf5f7; }
    button:disabled { opacity: .48; cursor: not-allowed; }
    .rw-primary { border-color: #073b5c; background: #073b5c; color: #fff; }
    .rw-primary:not(:disabled):hover { background: #052b43; color: #fff; }
    .rw-secondary { min-width: 112px; }
    .rw-actions { display: flex; gap: 8px; align-items: end; }
    .rw-alert, .rw-export { padding: 12px 14px; border: 1px solid #e2aaa8; background: #fff5f5; color: #8b2525; font-size: 13px; font-weight: 900; }
    .rw-export { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .rw-summary { display: grid; grid-template-columns: repeat(4, minmax(150px, 1fr)); gap: 10px; }
    .rw-summary article { display: grid; align-content: space-between; min-height: 86px; padding: 12px 13px; border: 1px solid #c8d6e5; border-top: 4px solid #64748b; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); }
    .rw-summary article.amount { border-top-color: #0f766e; }
    .rw-summary article.paid { border-top-color: #15803d; }
    .rw-summary article.balance { border-top-color: #d97706; }
    .rw-summary span { color: #5e7188; font-size: 11px; font-weight: 900; }
    .rw-summary strong { color: #09233f; font-size: clamp(18px, 1.5vw, 24px); line-height: 1; }
    .rw-report { display: block; min-width: 0; min-height: 0; border: 1px solid #c8d6e5; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); }
    .rw-report > header { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 12px 13px; border-bottom: 1px solid #d9e2ec; background: #fbfdff; }
    .rw-report h2 { margin: 0; color: #173755; font-size: 15px; font-weight: 900; }
    .rw-report header span { color: #65778a; font-size: 12px; font-weight: 800; }
    .rw-page-size { display: flex; gap: 8px; align-items: center; }
    .rw-page-size select { width: 92px; height: 34px; }
    .rw-table-wrap { width: 100%; max-width: 100%; max-height: none; overflow-x: auto; overflow-y: visible; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; background: var(--atithi-list-table-row-background-color, #fff); }
    .rw-table-wrap::-webkit-scrollbar { width: 10px; height: 10px; }
    .rw-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .rw-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .report-workbench-grid { min-width: 100%; }
    .report-workbench-grid th,
    .report-workbench-grid td { text-align: left; }
    .report-workbench-grid .report-sort-header .amenity-sort-button {
      min-height: 44px;
      border: 0;
      background: transparent;
      padding: 0;
      color: inherit;
      text-align: inherit;
    }
    .report-workbench-grid .report-sort-header .amenity-sort-button:not(:disabled):hover {
      border-color: transparent;
      background: transparent;
    }
    .report-workbench-grid .report-sort-header.amenity-dom-sortable::after { display: none; }
    .report-workbench-grid .right .amenity-sort-button { text-align: right; }
    .money-cell { font-variant-numeric: tabular-nums; }
    .right { text-align: right; }
    .rw-empty { padding: 26px; color: #65778a; text-align: center; font-weight: 900; }
    .rw-pager { display: flex; justify-content: flex-end; gap: 10px; align-items: center; padding: 12px; border-top: 1px solid #e0e7ef; }
    .rw-pager span { color: #425670; font-size: 12px; font-weight: 900; }
    @media (max-width: 1460px) {
      .rw-toolbar { grid-template-columns: repeat(4, minmax(150px, 1fr)); }
      .search-field { grid-column: span 2; }
    }
    @media (max-width: 860px) {
      :host { display: block; height: auto; }
      .rw-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
      .rw-heading, .rw-report > header { flex-direction: column; align-items: stretch; }
      .rw-heading-actions, .rw-actions, .rw-pager { flex-wrap: wrap; justify-content: stretch; }
      .rw-heading-actions button, .rw-actions button, .rw-pager button { flex: 1 1 120px; }
      .rw-toolbar, .rw-summary { grid-template-columns: 1fr 1fr; }
      .search-field { grid-column: span 2; }
    }
    @media (max-width: 720px) {
      .rw-report { display: block; }
      .rw-table-wrap { max-height: none; overflow: visible; padding: 10px; background: #f6f9fc; }
      table, thead, tbody, tr, th, td { display: block; min-width: 0; width: 100%; }
      thead { display: none; }
      tbody { display: grid; gap: 10px; }
      tbody tr { display: grid; gap: 0; border: 1px solid #d2dee9; background: #fff; }
      tbody tr:hover { background: #fff; }
      td { display: flex; justify-content: space-between; gap: 14px; align-items: center; min-height: 34px; box-sizing: border-box; padding: 8px 10px; border-bottom: 1px solid #e7edf4; text-align: right; }
      td::before { content: attr(data-label); color: #5f7187; font-size: 11px; font-weight: 900; text-align: left; }
      td:last-child { border-bottom: 0; }
      td.right { text-align: right; }
      .rw-empty { display: block; text-align: center; }
      .rw-empty::before { content: ''; }
    }
    @media (max-width: 560px) {
      .rw-page { padding: 8px; padding-bottom: 70px; }
      .rw-heading { padding: 13px; }
      .rw-heading h1 { font-size: 20px; }
      .rw-heading-actions { display: grid; grid-template-columns: 1fr; }
      .rw-meta span { width: 100%; box-sizing: border-box; }
      .rw-toolbar, .rw-summary { grid-template-columns: 1fr; }
      .search-field { grid-column: auto; }
      .rw-actions { display: grid; grid-template-columns: 1fr 1fr; }
      .rw-summary article { min-height: 72px; }
    }
    @media print {
      .rw-toolbar, .rw-heading-actions, app-amenity-pager { display: none; }
      .rw-page { background: #fff; padding: 0; }
      .rw-heading, .rw-summary article, .rw-report { border-color: #999; }
      .rw-meta span { border: 0; padding: 0; }
      .report-workbench-grid { min-width: 0; font-size: 10px; }
      .report-workbench-grid th,
      .report-workbench-grid td { padding: 5px; }
    }
  `],
})
export class ReportWorkbenchPageComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly hotelsApi = inject(RateInventoryService);
  private readonly api = inject(ReportsDashboardService);
  private readonly language = inject(LanguageService);
  private readonly translations = inject(TranslationService);
  private readonly subscriptions = new Subscription();

  definitions: ReportDefinition[] = [];
  hotels: RateInventoryLookup[] = [];
  reportCode = 'booking-report';
  hotelId = '';
  fromDate = firstDayOfMonth();
  toDate = today();
  bookingStatus = '';
  paymentStatus = '';
  overlayType = '';
  demandLevel = '';
  searchText = '';
  pageNumber = 1;
  pageSize = 25;
  sortBy = '';
  sortDirection = 'asc';
  loading = false;
  exporting = false;
  errorMessage = '';
  exportMessage = '';
  report: ReportResult | null = null;
  readonly overlayTypeOptions = DEMAND_OVERLAY_TYPE_OPTIONS;
  readonly demandLevelOptions = DEMAND_LEVEL_OPTIONS;

  get selectedDefinition() {
    return this.definitions.find(definition => definition.reportCode === this.reportCode) ?? null;
  }

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.id === this.hotelId)?.name ?? this.t('reports.filters.allHotels', 'All hotels');
  }

  get reportNameText() {
    const code = this.report?.reportCode || this.selectedDefinition?.reportCode || this.reportCode;
    const fallback = this.report?.reportName || this.selectedDefinition?.reportName || this.t('reports.workbench.title', 'Report Workbench');
    return this.reportTitle(code, fallback);
  }

  get reportCategoryText() {
    const category = this.report?.reportCategory || this.selectedDefinition?.reportCategory;
    return this.reportCategory(category, this.t('reports.common.reports', 'Reports'));
  }

  get columns(): ReportColumn[] {
    return this.report?.columns ?? [];
  }

  get rows(): ReportRow[] {
    const rows = this.report?.rows ?? [];
    if (rows.length <= this.pageSize) {
      return rows;
    }

    const start = (Math.max(1, this.pageNumber) - 1) * this.pageSize;
    return rows.slice(start, start + this.pageSize);
  }

  get totalCount() {
    return this.report?.totalCount ?? 0;
  }

  get totalPages() {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  reportTitle(reportCode: string | undefined, fallback: string) {
    return this.translations.translateOrDefault(reportCode ? `reports.report.${reportCode}.name` : undefined, fallback);
  }

  reportCategory(category: string | undefined | null, fallback: string) {
    const key = REPORT_CATEGORY_KEYS[(category ?? '').trim().toLowerCase()];
    return this.translations.translateOrDefault(key ? `reports.category.${key}` : undefined, category || fallback);
  }

  columnLabel(column: ReportColumn) {
    const specificKey = `reports.report.${this.reportCode}.column.${column.key}`;
    const generalFallback = this.translations.translateOrDefault(`reports.column.${column.key}`, column.label);
    return this.translations.translateOrDefault(specificKey, generalFallback);
  }

  ngOnInit() {
    this.subscriptions.add(this.route.paramMap.subscribe(params => {
      this.reportCode = params.get('reportCode') || 'booking-report';
      if (this.definitions.length) this.viewReport();
    }));
    this.loadLookups();
  }

  ngOnDestroy() {
    this.subscriptions.unsubscribe();
  }

  reportChanged(reportCode: string) {
    this.router.navigate(['/admin/reports', reportCode || 'booking-report']);
  }

  viewReport() {
    if (!this.reportCode) return;
    const requestedPageNumber = this.pageNumber;
    const requestedPageSize = this.pageSize;
    this.loading = true;
    this.errorMessage = '';
    this.exportMessage = '';
    this.api.report(this.reportCode, this.query()).subscribe({
      next: report => {
        this.report = report;
        this.pageNumber = requestedPageNumber;
        this.pageSize = requestedPageSize;
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('reports.error.loadReport', 'Unable to load report.'));
        this.report = null;
        this.loading = false;
      },
    });
  }

  reset() {
    this.fromDate = firstDayOfMonth();
    this.toDate = today();
    this.bookingStatus = '';
    this.paymentStatus = '';
    this.overlayType = '';
    this.demandLevel = '';
    this.searchText = '';
    this.pageNumber = 1;
    this.pageSize = 25;
    this.sortBy = '';
    this.sortDirection = 'asc';
    this.viewReport();
  }

  sort(columnKey: string) {
    if (this.sortBy === columnKey) {
      this.sortDirection = this.sortDirection === 'desc' ? 'asc' : 'desc';
    } else {
      this.sortBy = columnKey;
      this.sortDirection = 'asc';
    }
    this.pageNumber = 1;
    this.viewReport();
  }

  ariaSort(columnKey: string) {
    if (this.sortBy !== columnKey) return 'none';
    return this.sortDirection === 'desc' ? 'descending' : 'ascending';
  }

  previous() {
    if (this.pageNumber <= 1) return;
    this.pageNumber -= 1;
    this.viewReport();
  }

  next() {
    if (this.pageNumber >= this.totalPages) return;
    this.pageNumber += 1;
    this.viewReport();
  }

  changePage(event: AmenityPageEvent) {
    this.pageNumber = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.viewReport();
  }

  pageSizeChanged(value: number) {
    this.pageSize = Number(value) || 25;
    this.pageNumber = 1;
    this.viewReport();
  }

  export(format: ReportExportFormat) {
    this.exporting = true;
    this.exportMessage = '';
    this.errorMessage = '';
    this.api.export(this.reportCode, {
      hotelId: this.hotelId || null,
      exportFormat: format,
      filters: this.query(),
    }).subscribe({
      next: response => {
        this.exportMessage = this.t('reports.export.queued', '{fileName} queued as {format}.', {
          fileName: response.fileName || response.reportCode,
          format: response.exportFormat,
        });
        this.exporting = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('reports.error.exportReport', 'Unable to export report.'));
        this.exporting = false;
      },
    });
  }

  print() {
    window.print();
  }

  rowKey(row: ReportRow, index: number) {
    return `${row['bookingId'] || row['invoiceNumber'] || row['receiptNumber'] || row['taskNumber'] || row['requestNumber'] || index}`;
  }

  format(row: ReportRow, column: ReportColumn) {
    const value = row[column.key];
    if (value === null || value === undefined || value === '') return '--';
    if (column.dataType === 'currency') return this.money(Number(value));
    if (column.dataType === 'number') return new Intl.NumberFormat(this.language.currentLanguage, { maximumFractionDigits: 2 }).format(Number(value));
    if (column.dataType === 'date') return String(value).slice(0, 10);
    const localized = row[`${column.key}Label`];
    if (localized !== null && localized !== undefined && localized !== '') {
      return String(localized);
    }
    return this.valueLabel(String(value), column.key);
  }

  money(value: number) {
    return new Intl.NumberFormat(this.language.currentLanguage, { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value ?? 0);
  }

  private valueLabel(value: string, columnKey: string) {
    const prefix = valueTranslationPrefix(columnKey, this.reportCode);
    if (!prefix) {
      return value;
    }

    return this.translations.translateOrDefault(`${prefix}.${enumKey(value)}`, value);
  }

  private query(): ReportQuery {
    return {
      hotelId: this.hotelId || null,
      fromDate: this.fromDate || null,
      toDate: this.toDate || null,
      bookingStatus: this.bookingStatus || null,
      paymentStatus: this.paymentStatus || null,
      overlayType: this.overlayType || null,
      demandLevel: this.demandLevel || null,
      searchText: this.searchText || null,
      pageNumber: this.pageNumber,
      pageSize: this.pageSize,
      sortBy: this.sortBy || null,
      sortDirection: this.sortDirection,
    };
  }

  private loadLookups() {
    this.hotelsApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        this.loadDefinitions();
      },
      error: error => this.errorMessage = apiMessage(error, this.t('reports.error.loadHotels', 'Unable to load hotels.')),
    });
  }

  private loadDefinitions() {
    this.api.definitions().subscribe({
      next: definitions => {
        this.definitions = definitions;
        if (!this.definitions.some(definition => definition.reportCode === this.reportCode)) {
          this.reportCode = this.definitions[0]?.reportCode ?? 'booking-report';
        }
        this.viewReport();
      },
      error: error => this.errorMessage = apiMessage(error, this.t('reports.error.loadDefinitions', 'Unable to load report definitions.')),
    });
  }
}

const REPORT_CATEGORY_KEYS: Record<string, string> = {
  reservation: 'reservation',
  occupancy: 'occupancy',
  payment: 'payment',
  invoice: 'invoice',
  tax: 'tax',
  housekeeping: 'housekeeping',
  maintenance: 'maintenance',
};

const DEMAND_OVERLAY_TYPE_OPTIONS = [
  { value: 'Holiday', label: 'Holiday' },
  { value: 'Season', label: 'Season' },
  { value: 'Event', label: 'Event' },
  { value: 'LongWeekend', label: 'Long Weekend' },
];

const DEMAND_LEVEL_OPTIONS = [
  { value: 'Low', label: 'Low' },
  { value: 'Normal', label: 'Normal' },
  { value: 'High', label: 'High' },
  { value: 'Peak', label: 'Peak' },
];

function valueTranslationPrefix(columnKey: string, reportCode: string) {
  if (columnKey === 'bookingStatus') return 'status.booking';
  if (columnKey === 'paymentStatus' && reportCode === 'invoice-report') return 'status.invoice';
  if (columnKey === 'paymentStatus') return 'status.payment';
  if (columnKey === 'taskStatus' && reportCode === 'maintenance-request-report') return 'housekeeping.requestStatus';
  if (columnKey === 'taskStatus') return 'housekeeping.taskStatus';
  if (columnKey === 'priority') return 'housekeeping.priority';
  if (columnKey === 'paymentDirection') return 'reports.paymentDirection';
  if (columnKey === 'paymentType') return 'reports.paymentType';
  return '';
}

function enumKey(value: string) {
  const compact = value.replace(/[\s_-]+/g, '');
  const overrides: Record<string, string> = {
    CheckedIn: 'checkedIn',
    CheckedOut: 'checkedOut',
    NoShow: 'noShow',
    PendingPayment: 'pendingPayment',
    PartiallyPaid: 'partiallyPaid',
    RefundDue: 'refundDue',
  };
  return overrides[compact] ?? (compact ? compact[0].toLowerCase() + compact.slice(1) : compact);
}

function today() {
  return new Date().toISOString().slice(0, 10);
}

function firstDayOfMonth() {
  const date = new Date();
  return new Date(date.getFullYear(), date.getMonth(), 1).toISOString().slice(0, 10);
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
