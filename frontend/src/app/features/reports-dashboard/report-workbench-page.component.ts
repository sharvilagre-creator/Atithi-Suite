import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { forkJoin, Subscription } from 'rxjs';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { ReportColumn, ReportDefinition, ReportExportFormat, ReportQuery, ReportResult, ReportRow } from '../../core/models/reports-dashboard.model';
import { LanguageService } from '../../core/services/language.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../core/services/reports-dashboard.service';
import { TranslationService } from '../../core/services/translation.service';
import { repairMojibakeText } from '../../core/text/mojibake.util';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';
import type { AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';
import { exportAmenityTable } from '../amenities-master/shared/table-export';

@Component({
  selector: 'app-report-workbench-page',
  standalone: true,
  imports: [CommonModule, TranslatePipe],
  template: `
    <section class="rw-page pms-page">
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
        <header class="rw-report-head">
          <section>
            <h2>{{ reportCategoryText || ('reports.common.report' | t) }}</h2>
            <span>{{ reportNameText || ('reports.common.reportResults' | t) }}</span>
          </section>
        </header>

        <section class="rw-grid-shell">
          <section class="scroll-columns" aria-label="Report column controls">
            <button type="button" class="scroll-button" (click)="scrollColumns('left')">
              <span class="scroll-icon" aria-hidden="true">&laquo;</span>
              <span class="scroll-text">Scroll Columns</span>
            </button>
            <div class="worksheet-title">{{ reportNameText }}</div>
            <button type="button" class="scroll-button" (click)="scrollColumns('right')">
              <span class="scroll-text">Scroll Columns</span>
              <span class="scroll-icon" aria-hidden="true">&raquo;</span>
            </button>
          </section>

          <section class="rw-table-wrap pms-grid-wrap" #reportTableWrap>
            <table class="pms-table report-workbench-grid" [style.min-width.px]="tableMinWidth()">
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

          <nav class="rw-pager pms-pager" aria-label="Report pagination">
            <section class="pager-side pager-side-left">
              <button type="button" class="pager-btn pager-first" aria-label="First page" [disabled]="pageNumber <= 1" (click)="firstPage()"></button>
              <button type="button" class="pager-btn pager-prev" aria-label="Previous page" [disabled]="pageNumber <= 1" (click)="previous()"></button>
            </section>
            <section class="pager-center">
              <span>Page</span>
              <input
                type="number"
                min="1"
                [max]="totalPages"
                [value]="pageNumber"
                aria-label="Current page"
                (change)="goToPage($any($event.target).value)"
                (keyup.enter)="goToPage($any($event.target).value)"
              />
              <span>of {{ totalPages }}</span>
              <span class="pager-total">Total: {{ totalCount }}</span>
            </section>
            <section class="pager-side pager-side-right">
              <label class="pager-size">
                <span>Rows</span>
                <select [value]="pageSize" (change)="pageSizeChanged($any($event.target).value)">
                  @for (option of pageSizeOptions; track option) {
                    <option [value]="option">{{ option }}</option>
                  }
                </select>
              </label>
              <button type="button" class="pager-btn pager-next" aria-label="Next page" [disabled]="pageNumber >= totalPages" (click)="next()"></button>
              <button type="button" class="pager-btn pager-last" aria-label="Last page" [disabled]="pageNumber >= totalPages" (click)="lastPage()"></button>
            </section>
          </nav>
        </section>
      </section>
    </section>
  `,
  styles: [`
    :host { display: block; width: auto; height: calc(100vh - 60px); min-width: 0; min-height: 0; background: #f4f4f4; }
    .rw-page { display: grid; align-content: start; gap: 10px; width: 100%; height: calc(100vh - 60px); min-width: 0; min-height: 0; box-sizing: border-box; padding: 8px 10px 14px; overflow-x: hidden; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #8da9b8 #edf2f5; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #f4f4f4; color: #111; font: 12px/1.25 Arial, Helvetica, sans-serif; }
    .rw-page > * { min-width: 0; }
    .rw-page::-webkit-scrollbar { width: 10px; height: 10px; }
    .rw-page::-webkit-scrollbar-track { background: #edf2f5; }
    .rw-page::-webkit-scrollbar-thumb { border: 2px solid #edf2f5; border-radius: 999px; background: #8da9b8; }
    .rw-page::-webkit-scrollbar-thumb:hover { background: #6f849a; }
    .rw-heading { display: flex; justify-content: space-between; gap: 14px; align-items: center; padding: 10px 12px; border: 1px solid #b9c0c4; background: #fff; box-shadow: 0 1px 2px rgba(0, 0, 0, 0.06); }
    .rw-title { display: grid; gap: 4px; min-width: 0; }
    .rw-heading p, .rw-heading h1 { margin: 0; }
    .rw-heading p { color: #005a8f; font-size: 11px; font-weight: 700; text-transform: uppercase; }
    .rw-heading h1 { color: #0d2b45; font-size: clamp(20px, 2vw, 26px); font-weight: 700; line-height: 1.1; }
    .rw-meta { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .rw-meta span { display: inline-flex; min-height: 24px; align-items: center; border: 1px solid #cfd7dc; background: #f8fbfd; color: #4b5960; padding: 2px 8px; font-size: 11px; font-weight: 700; }
    .rw-heading-actions { display: flex; align-items: center; justify-content: flex-end; gap: 8px; flex-wrap: wrap; }
    .rw-heading-actions button { min-height: 30px; padding: 0 12px; border: 1px solid #9eb1bb; border-radius: 2px; background: linear-gradient(#fff, #eef2f4); color: #005a7f; font-size: 11px; font-weight: 700; white-space: nowrap; cursor: pointer; }
    .rw-heading-actions button:not(:disabled):hover { border-color: #4ba5d8; background: #d9f0fb; }
    .rw-heading-actions button:disabled { opacity: .55; cursor: default; }
    .rw-alert, .rw-export { padding: 8px 10px; border: 1px solid #e2aaa8; background: #fff5f5; color: #8b2525; font-size: 12px; font-weight: 700; }
    .rw-export { border-color: #a9cfaf; background: #effaf3; color: #116235; }
    .rw-summary { display: grid; grid-template-columns: repeat(4, minmax(150px, 1fr)); gap: 10px; }
    .rw-summary article { display: grid; align-content: space-between; min-height: 78px; padding: 10px 12px; border: 1px solid #b9c0c4; border-top: 2px solid #5f7382; background: #fff; box-shadow: 0 1px 2px rgba(0, 0, 0, 0.04); }
    .rw-summary article.amount { border-top-color: #0078b7; }
    .rw-summary article.paid { border-top-color: #2f8f49; }
    .rw-summary article.balance { border-top-color: #c77910; }
    .rw-summary span { color: #536173; font-size: 11px; font-weight: 700; }
    .rw-summary strong { color: #09233f; font-size: clamp(18px, 1.5vw, 24px); line-height: 1; }
    .rw-report { display: block; min-width: 0; min-height: 0; border: 1px solid #b9c0c4; background: #fff; box-shadow: 0 1px 2px rgba(0, 0, 0, 0.05); }
    .rw-report-head { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 10px 12px; border-bottom: 1px solid #c7c7c7; background: #f7f7f7; }
    .rw-report h2 { margin: 0; color: #173755; font-size: 14px; font-weight: 700; }
    .rw-report-head span { color: #65778a; font-size: 11px; font-weight: 700; }
    .rw-grid-shell { display: flex; min-height: 0; flex: 1 1 auto; flex-direction: column; }
    .scroll-columns { display: flex; height: 38px; flex: 0 0 38px; align-items: center; justify-content: space-between; gap: 8px; padding: 0 5px; border-bottom: 1px solid #aeb4b8; background: #f7f7f7; }
    .scroll-button { display: inline-flex; width: 124px; height: 32px; align-items: center; justify-content: center; gap: 5px; padding: 0 9px; border: 1px solid #8cc7eb; border-radius: 4px; background: #e8f5fc; color: #005f92; cursor: pointer; font: inherit; font-weight: 700; line-height: 1; white-space: nowrap; }
    .scroll-button:hover, .scroll-button:focus-visible { border-color: #4ba5d8; background: #d9f0fb; outline: 2px solid #bfe6f8; outline-offset: 1px; }
    .scroll-icon { display: inline-flex; align-items: center; color: #0088c9; font-size: 25px; font-weight: 700; line-height: 1; }
    .scroll-text { display: inline-flex; align-items: center; font-size: 11px; line-height: 1; }
    .worksheet-title { flex: 1 1 auto; min-width: 0; color: #005a8f; font-size: 16px; font-weight: 500; text-align: center; }
    .rw-table-wrap { min-height: 0; flex: 1 1 auto; border: 0; border-radius: 0; background: #fff; }
    .report-workbench-grid th,
    .report-workbench-grid td { text-align: left; }
    .report-workbench-grid th { position: static; height: 38px; padding: 0 10px; border-right: 1px solid #bfc3c6; border-bottom: 1px solid #bfc3c6; background: #f7f7f7; color: #111; font-size: 11px; font-weight: 700; white-space: nowrap; }
    .report-workbench-grid td { height: 34px; padding: 0 10px; border-right: 1px solid #c7c7c7; border-bottom: 1px solid #c7c7c7; color: #111; font-size: 11px; font-weight: 600; white-space: nowrap; }
    .report-workbench-grid tbody tr:nth-child(even) { background: #f3f3f3; }
    .report-workbench-grid tbody tr:hover { background: #eaf4fa; }
    .report-workbench-grid .report-sort-header .amenity-sort-button { display: inline-flex; align-items: center; min-width: 0; min-height: 38px; padding: 0; border: 0; background: transparent; color: inherit; cursor: pointer; font-size: 11px; font-weight: 700; text-align: left; }
    .report-workbench-grid .report-sort-header .amenity-sort-button:not(:disabled):hover { border-color: transparent; background: transparent; }
    .report-workbench-grid .report-sort-header.amenity-dom-sortable::after { display: none; }
    .report-workbench-grid .right .amenity-sort-button,
    .report-workbench-grid th.right,
    .report-workbench-grid td.right { text-align: right; justify-content: flex-end; }
    .report-workbench-grid th:last-child,
    .report-workbench-grid td:last-child { border-right: 0; }
    .money-cell { font-variant-numeric: tabular-nums; }
    .rw-empty { padding: 24px; color: #65778a; text-align: center; font-weight: 700; }
    .rw-pager { display: grid; grid-template-columns: auto 1fr auto; align-items: center; gap: 8px; min-height: 38px; padding: 6px 8px; border-top: 1px solid #c7c7c7; border-right: 0; border-bottom: 0; border-left: 0; border-radius: 0; }
    .pager-side { display: inline-flex; align-items: center; gap: 4px; }
    .pager-side-right { justify-self: end; }
    .pager-btn { position: relative; width: 38px; height: 25px; border: 1px solid #9eb1bb; border-radius: 2px; background: linear-gradient(#fff, #eef2f4); cursor: pointer; }
    .pager-btn::before, .pager-btn::after { position: absolute; top: 7px; width: 0; height: 0; content: ""; }
    .pager-prev::before, .pager-first::before, .pager-first::after { border-top: 5px solid transparent; border-right: 7px solid #007ac3; border-bottom: 5px solid transparent; }
    .pager-next::before, .pager-last::before, .pager-last::after { border-top: 5px solid transparent; border-bottom: 5px solid transparent; border-left: 7px solid #007ac3; }
    .pager-prev::before { left: 15px; }
    .pager-next::before { left: 16px; }
    .pager-first::before, .pager-last::before { left: 12px; }
    .pager-first::after, .pager-last::after { left: 19px; }
    .pager-center { display: flex; align-items: center; justify-content: center; gap: 5px; color: #005a7f; text-align: center; white-space: nowrap; }
    .pager-center input { width: 35px; height: 17px; padding: 0 2px; border: 1px solid #a8b3b9; border-radius: 3px; color: #111; font-size: 11px; font-weight: 700; line-height: 17px; text-align: center; }
    .pager-total { margin-left: 8px; color: #4b5960; }
    .pager-size { display: inline-flex; align-items: center; gap: 5px; margin-right: 4px; color: #4b5960; font-size: 11px; font-weight: 700; white-space: nowrap; }
    .pager-size select { width: 60px; height: 25px; padding: 0 4px; border: 1px solid #a8b3b9; border-radius: 2px; background: #fff; color: #111; font: inherit; }
    @media (max-width: 980px) {
      :host { height: auto; }
      .rw-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
      .rw-heading { flex-direction: column; align-items: stretch; }
      .rw-heading-actions { justify-content: flex-start; }
      .rw-summary { grid-template-columns: repeat(2, minmax(0, 1fr)); }
      .rw-pager { grid-template-columns: 1fr; }
      .pager-center, .pager-side-right, .pager-side-left { justify-content: center; }
      .pager-side-right { justify-self: center; }
    }
    @media (max-width: 720px) {
      .scroll-columns { display: none; }
      .rw-table-wrap { max-height: none; overflow: visible; padding: 10px; background: #f6f9fc; }
      .report-workbench-grid, .report-workbench-grid thead, .report-workbench-grid tbody, .report-workbench-grid tr, .report-workbench-grid th, .report-workbench-grid td { display: block; min-width: 0; width: 100%; }
      .report-workbench-grid thead { display: none; }
      .report-workbench-grid tbody { display: grid; gap: 10px; }
      .report-workbench-grid tbody tr { display: grid; gap: 0; border: 1px solid #d2dee9; background: #fff; }
      .report-workbench-grid tbody tr:hover { background: #fff; }
      .report-workbench-grid td { display: flex; justify-content: space-between; gap: 14px; align-items: center; min-height: 34px; box-sizing: border-box; padding: 8px 10px; border-right: 0; border-bottom: 1px solid #e7edf4; text-align: right; white-space: normal; }
      .report-workbench-grid td::before { content: attr(data-label); color: #5f7187; font-size: 11px; font-weight: 700; text-align: left; }
      .report-workbench-grid td:last-child { border-bottom: 0; }
      .rw-empty { display: block; text-align: center; }
      .rw-empty::before { content: ''; }
    }
    @media (max-width: 560px) {
      .rw-page { padding: 8px; padding-bottom: 70px; }
      .rw-heading h1 { font-size: 20px; }
      .rw-heading-actions { display: grid; grid-template-columns: 1fr; }
      .rw-meta span { width: 100%; box-sizing: border-box; }
      .rw-summary { grid-template-columns: 1fr; }
    }
    @media print {
      .rw-heading-actions, .scroll-columns, .rw-pager { display: none; }
      .rw-page { background: #fff; padding: 0; }
      .rw-heading, .rw-summary article, .rw-report { border-color: #999; box-shadow: none; }
      .rw-meta span { border: 0; padding: 0; }
      .report-workbench-grid { min-width: 0 !important; font-size: 10px; }
      .report-workbench-grid th, .report-workbench-grid td { padding: 5px; }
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
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly subscriptions = new Subscription();
  private unregisterShellFilters: (() => void) | null = null;
  private exportMessageTimer: ReturnType<typeof setTimeout> | null = null;
  @ViewChild('reportTableWrap') private reportTableWrap?: ElementRef<HTMLElement>;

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
  readonly pageSizeOptions = [25, 50, 100];

  get selectedDefinition() {
    return this.definitions.find(definition => definition.reportCode === this.reportCode) ?? null;
  }

  get selectedHotelName() {
    return this.displayText(this.hotels.find(hotel => hotel.id === this.hotelId)?.name ?? this.t('reports.filters.allHotels', 'All hotels'));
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

  tableMinWidth() {
    return Math.max(980, this.columns.length * 150);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  reportTitle(reportCode: string | undefined, fallback: string) {
    return this.displayText(this.translations.translateOrDefault(reportCode ? `reports.report.${reportCode}.name` : undefined, fallback));
  }

  reportCategory(category: string | undefined | null, fallback: string) {
    const key = REPORT_CATEGORY_KEYS[(category ?? '').trim().toLowerCase()];
    return this.displayText(this.translations.translateOrDefault(key ? `reports.category.${key}` : undefined, category || fallback));
  }

  columnLabel(column: ReportColumn) {
    const specificKey = `reports.report.${this.reportCode}.column.${column.key}`;
    const generalFallback = this.displayText(this.translations.translateOrDefault(`reports.column.${column.key}`, column.label));
    return this.displayText(this.translations.translateOrDefault(specificKey, generalFallback));
  }

  ngOnInit() {
    this.subscriptions.add(this.route.paramMap.subscribe(params => {
      this.reportCode = params.get('reportCode') || 'booking-report';
      if (this.definitions.length) {
        this.registerShellFilters();
        this.viewReport();
      }
    }));
    this.loadLookups();
  }

  ngOnDestroy() {
    this.subscriptions.unsubscribe();
    this.unregisterShellFilters?.();
    this.clearExportMessageTimer();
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
    this.setExportMessage('');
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
    this.registerShellFilters();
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

  firstPage() {
    if (this.pageNumber <= 1) return;
    this.pageNumber = 1;
    this.viewReport();
  }

  next() {
    if (this.pageNumber >= this.totalPages) return;
    this.pageNumber += 1;
    this.viewReport();
  }

  lastPage() {
    if (this.pageNumber >= this.totalPages) return;
    this.pageNumber = this.totalPages;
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

  goToPage(value: number | string) {
    const parsed = Number(value);
    if (!Number.isFinite(parsed)) {
      return;
    }

    const nextPage = Math.min(this.totalPages, Math.max(1, Math.trunc(parsed)));
    if (nextPage === this.pageNumber) {
      return;
    }

    this.pageNumber = nextPage;
    this.viewReport();
  }

  scrollColumns(direction: 'left' | 'right') {
    const target = this.reportTableWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(320, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
  }

  export(format: ReportExportFormat) {
    this.exporting = true;
    this.setExportMessage('');
    this.errorMessage = '';

    const exportPageSize = 200;
    const exportQuery = {
      ...this.query(),
      pageNumber: 1,
      pageSize: exportPageSize,
    };

    this.api.report(this.reportCode, exportQuery).subscribe({
      next: firstPage => {
        const totalPages = Math.max(1, Math.ceil((firstPage.totalCount || firstPage.rows.length) / exportPageSize));
        if (totalPages === 1) {
          this.downloadReportExport(firstPage, format);
          return;
        }

        forkJoin(
          Array.from({ length: totalPages - 1 }, (_, index) =>
            this.api.report(this.reportCode, { ...exportQuery, pageNumber: index + 2 })
          )
        ).subscribe({
          next: pages => {
            this.downloadReportExport({
              ...firstPage,
              rows: [firstPage, ...pages].flatMap(page => page.rows),
            }, format);
          },
          error: error => this.failExport(error),
        });
      },
      error: error => this.failExport(error),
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
      return this.displayText(localized);
    }
    return this.valueLabel(this.displayText(value), column.key);
  }

  money(value: number) {
    return new Intl.NumberFormat(this.language.currentLanguage, { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value ?? 0);
  }

  private valueLabel(value: string, columnKey: string) {
    const prefix = valueTranslationPrefix(columnKey, this.reportCode);
    if (!prefix) {
      return this.displayText(value);
    }

    return this.displayText(this.translations.translateOrDefault(`${prefix}.${enumKey(value)}`, value));
  }

  private displayText(value: unknown): string {
    return repairMojibakeText(String(value ?? ''));
  }

  private exportPayload(report: ReportResult, fileBaseName: string) {
    const columns = report.columns ?? [];
    return {
      title: this.reportTitle(report.reportCode, report.reportName),
      fileBaseName,
      headers: columns.map(column => this.columnLabel(column)),
      rows: report.rows.map(row => columns.map(column => this.format(row, column))),
    };
  }

  private downloadReportExport(report: ReportResult, format: ReportExportFormat): void {
    const fileBaseName = `${this.reportCode}-${timestampForFileName()}`;
    if (format === 'Pdf') {
      if (!this.openReportPdf(report, fileBaseName)) {
        this.errorMessage = this.t('reports.error.popupBlocked', 'Unable to open PDF preview. Please allow pop-ups and try again.');
        this.exporting = false;
        return;
      }

      this.setExportMessage(this.t('reports.export.printOpened', '{fileName}.pdf opened for printing. Choose Save as PDF in the print dialog.', {
        fileName: fileBaseName,
      }));
      this.exporting = false;
      return;
    }

    if (format === 'Excel') {
      this.downloadReportExcel(report, fileBaseName);
    } else {
      exportAmenityTable(this.exportPayload(report, fileBaseName), format);
    }

    const extension = format === 'Csv' ? 'csv' : 'xls';
    const downloadedCount = report.rows.length;
    this.setExportMessage(report.totalCount > downloadedCount
      ? this.t('reports.export.downloadedPartial', '{fileName} downloaded to your browser Downloads folder. Export includes first {count} of {total} records.', {
          fileName: `${fileBaseName}.${extension}`,
          count: downloadedCount,
          total: report.totalCount,
        })
      : this.t('reports.export.downloaded', '{fileName} downloaded to your browser Downloads folder.', {
          fileName: `${fileBaseName}.${extension}`,
        }));
    this.exporting = false;
  }

  private downloadReportExcel(report: ReportResult, fileBaseName: string): void {
    downloadBlob(
      new Blob([this.reportExcelHtml(report, fileBaseName)], { type: 'application/vnd.ms-excel;charset=utf-8;' }),
      `${safeFileName(fileBaseName)}.xls`
    );
  }

  private setExportMessage(message: string): void {
    this.clearExportMessageTimer();
    this.exportMessage = message;
    if (!message) {
      return;
    }

    this.exportMessageTimer = setTimeout(() => {
      this.exportMessage = '';
      this.exportMessageTimer = null;
    }, 5000);
  }

  private clearExportMessageTimer(): void {
    if (!this.exportMessageTimer) {
      return;
    }

    clearTimeout(this.exportMessageTimer);
    this.exportMessageTimer = null;
  }

  private openReportPdf(report: ReportResult, fileBaseName: string): boolean {
    const popup = window.open('', '_blank', 'width=1120,height=780');
    if (!popup) {
      return false;
    }

    popup.document.write(this.reportPdfHtml(report, fileBaseName));
    popup.document.close();
    popup.focus();
    popup.print();
    return true;
  }

  private reportExcelHtml(report: ReportResult, fileBaseName: string): string {
    const title = this.reportTitle(report.reportCode, report.reportName);
    const columns = report.columns ?? [];
    const rows = report.rows ?? [];
    const generatedOn = new Intl.DateTimeFormat(this.language.currentLanguage, {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(new Date());
    const summary = [
      { label: this.t('reports.summary.totalRecords', 'Total Records'), value: new Intl.NumberFormat(this.language.currentLanguage).format(report.summary?.totalRecords ?? report.totalCount ?? rows.length) },
      { label: this.t('reports.summary.totalAmount', 'Total Amount'), value: this.money(report.summary?.totalAmount ?? 0) },
      { label: this.t('reports.summary.totalPaid', 'Total Paid'), value: this.money(report.summary?.totalPaid ?? 0) },
      { label: this.t('reports.summary.totalBalance', 'Total Balance'), value: this.money(report.summary?.totalBalance ?? 0) },
    ];
    const filters = this.reportFilterItems(generatedOn);

    return `<!doctype html>
      <html xmlns:o="urn:schemas-microsoft-com:office:office" xmlns:x="urn:schemas-microsoft-com:office:excel" xmlns="http://www.w3.org/TR/REC-html40">
        <head>
          <meta charset="utf-8">
          <meta name="ProgId" content="Excel.Sheet">
          <meta name="Generator" content="Atithi Suite">
          <title>${escapeHtml(title)}</title>
          <!--[if gte mso 9]><xml><x:ExcelWorkbook><x:ExcelWorksheets><x:ExcelWorksheet><x:Name>${escapeHtml(title.slice(0, 31))}</x:Name><x:WorksheetOptions><x:DisplayGridlines/><x:Print><x:ValidPrinterInfo/><x:HorizontalResolution>600</x:HorizontalResolution><x:VerticalResolution>600</x:VerticalResolution></x:Print></x:WorksheetOptions></x:ExcelWorksheet></x:ExcelWorksheets></x:ExcelWorkbook></xml><![endif]-->
          <style>
            body { color: #10263d; font-family: Arial, Helvetica, sans-serif; }
            table { border-collapse: collapse; margin-bottom: 10px; }
            td, th { border: 1px solid #ccd8e3; padding: 7px 8px; vertical-align: top; mso-number-format: "\\@"; }
            .report-title-table { width: 900px; }
            .meta-table { width: 760px; }
            .summary-table { width: 760px; }
            .report-workbook { width: auto; }
            .title { background: #102b4a; color: #fff; font-size: 20px; font-weight: 700; }
            .subtitle { background: #e8f2f8; color: #24425f; font-size: 11px; font-weight: 700; }
            .section { background: #174a72; color: #fff; font-size: 12px; font-weight: 700; }
            .label { width: 130px; background: #f2f6fa; color: #5b7085; font-weight: 700; }
            .value { width: 250px; background: #fff; color: #10263d; }
            .summary-label { width: 160px; background: #eaf5f7; color: #0b6770; font-weight: 700; }
            .summary-value { width: 160px; background: #fff; color: #10263d; font-size: 14px; font-weight: 700; }
            .header { background: #174a72; color: #fff; font-size: 11px; font-weight: 700; text-align: center; }
            .data-even { background: #f7fafc; }
            .right { text-align: right; }
            .empty { color: #60758a; font-weight: 700; text-align: center; }
          </style>
        </head>
        <body>
          <table class="report-title-table">
            <tr><td class="title">${escapeHtml(title)}</td></tr>
            <tr><td class="subtitle">${escapeHtml(report.reportCategory || this.t('reports.common.reports', 'Reports'))} | ${escapeHtml(fileBaseName)}.xls</td></tr>
          </table>
          <table class="meta-table">
            <tr><td class="section" colspan="4">${escapeHtml(this.t('reports.filters.title', 'Report filters'))}</td></tr>
            ${chunkPairs(filters).map(pair => `<tr>${pair.map(item => `<td class="label">${escapeHtml(item.label)}</td><td class="value">${escapeHtml(item.value)}</td>`).join('')}${excelEmptyCells(4 - pair.length * 2)}</tr>`).join('')}
          </table>
          <table class="summary-table">
            <tr><td class="section" colspan="4">${escapeHtml(this.t('reports.common.summary', 'Summary'))}</td></tr>
            <tr>${summary.map(item => `<td class="summary-label">${escapeHtml(item.label)}</td>`).join('')}</tr>
            <tr>${summary.map(item => `<td class="summary-value">${escapeHtml(item.value)}</td>`).join('')}</tr>
          </table>
          <table class="report-workbook">
            <colgroup>${columns.map(column => `<col style="width: ${excelColumnWidth(column)}px">`).join('')}</colgroup>
            <tr>${columns.map(column => `<th class="header ${column.align === 'right' ? 'right' : ''}">${escapeHtml(this.columnLabel(column))}</th>`).join('')}</tr>
            ${rows.length
              ? rows.map((row, index) => `<tr>${columns.map(column => `<td class="${index % 2 ? 'data-even ' : ''}${column.align === 'right' ? 'right' : ''}">${escapeHtml(this.format(row, column))}</td>`).join('')}</tr>`).join('')
              : `<tr><td class="empty" colspan="${Math.max(1, columns.length)}">${escapeHtml(this.t('reports.noRecordsFound', 'No records found.'))}</td></tr>`}
          </table>
          <table class="report-title-table">
            <tr><td class="subtitle">${escapeHtml(this.t('reports.export.generatedBy', 'Generated from Atithi Suite'))}</td></tr>
          </table>
        </body>
      </html>`;
  }

  private reportPdfHtml(report: ReportResult, fileBaseName: string): string {
    const title = this.reportTitle(report.reportCode, report.reportName);
    const columns = report.columns ?? [];
    const rows = report.rows ?? [];
    const generatedOn = new Intl.DateTimeFormat(this.language.currentLanguage, {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(new Date());
    const summary = [
      { label: this.t('reports.summary.totalRecords', 'Total Records'), value: new Intl.NumberFormat(this.language.currentLanguage).format(report.summary?.totalRecords ?? report.totalCount ?? rows.length) },
      { label: this.t('reports.summary.totalAmount', 'Total Amount'), value: this.money(report.summary?.totalAmount ?? 0) },
      { label: this.t('reports.summary.totalPaid', 'Total Paid'), value: this.money(report.summary?.totalPaid ?? 0) },
      { label: this.t('reports.summary.totalBalance', 'Total Balance'), value: this.money(report.summary?.totalBalance ?? 0) },
    ];
    const filters = this.reportFilterItems(generatedOn);

    return `<!doctype html>
      <html>
        <head>
          <meta charset="utf-8">
          <title>${escapeHtml(title)}</title>
          <style>
            @page { size: A4 landscape; margin: 11mm; }
            * { box-sizing: border-box; }
            body { margin: 0; color: #10263d; background: #fff; font-family: Arial, Helvetica, sans-serif; font-size: 11px; line-height: 1.35; }
            .report-shell { display: grid; gap: 12px; }
            .report-header { display: grid; grid-template-columns: minmax(0, 1fr) auto; gap: 18px; align-items: start; padding-bottom: 10px; border-bottom: 2px solid #174a72; }
            .report-title { display: grid; gap: 3px; }
            .report-title span { color: #0b6770; font-size: 10px; font-weight: 700; text-transform: uppercase; }
            h1 { margin: 0; color: #102b4a; font-size: 22px; line-height: 1.15; }
            .report-file { color: #516579; text-align: right; font-size: 10px; word-break: break-all; }
            .filter-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 7px; }
            .filter-item, .summary-card { border: 1px solid #d5e0ea; background: #f8fbfd; padding: 7px 8px; break-inside: avoid; }
            .filter-item span, .summary-card span { display: block; color: #5b7085; font-size: 9px; font-weight: 700; text-transform: uppercase; }
            .filter-item strong, .summary-card strong { display: block; margin-top: 2px; color: #10263d; font-size: 11px; word-break: break-word; }
            .summary-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 8px; }
            .summary-card { border-top: 3px solid #174a72; background: #fff; }
            .summary-card strong { font-size: 15px; }
            table { width: 100%; border-collapse: collapse; table-layout: fixed; font-size: 9.5px; }
            thead { display: table-header-group; }
            th { background: #174a72; color: #fff; font-weight: 700; text-align: left; }
            th, td { border: 1px solid #ccd8e3; padding: 5px 6px; vertical-align: top; overflow-wrap: anywhere; }
            tbody tr:nth-child(even) td { background: #f6f9fc; }
            tr { break-inside: avoid; page-break-inside: avoid; }
            .right { text-align: right; }
            .empty { padding: 18px; text-align: center; color: #60758a; font-weight: 700; }
            .footer { margin-top: 8px; color: #66798c; font-size: 9px; text-align: right; }
            @media screen { body { padding: 18px; background: #eef4f8; } .report-shell { max-width: 1180px; margin: 0 auto; padding: 18px; background: #fff; box-shadow: 0 8px 28px rgba(16, 38, 61, .18); } }
            @media print { body { padding: 0; } .report-shell { gap: 10px; } }
          </style>
        </head>
        <body>
          <main class="report-shell">
            <header class="report-header">
              <section class="report-title">
                <span>${escapeHtml(report.reportCategory || this.t('reports.common.reports', 'Reports'))}</span>
                <h1>${escapeHtml(title)}</h1>
              </section>
              <section class="report-file">${escapeHtml(fileBaseName)}.pdf</section>
            </header>
            <section class="filter-grid">${filters.map(item => `<div class="filter-item"><span>${escapeHtml(item.label)}</span><strong>${escapeHtml(item.value)}</strong></div>`).join('')}</section>
            <section class="summary-grid">${summary.map(item => `<div class="summary-card"><span>${escapeHtml(item.label)}</span><strong>${escapeHtml(item.value)}</strong></div>`).join('')}</section>
            <section>
              <table>
                <thead><tr>${columns.map(column => `<th class="${column.align === 'right' ? 'right' : ''}">${escapeHtml(this.columnLabel(column))}</th>`).join('')}</tr></thead>
                <tbody>
                  ${rows.length
                    ? rows.map(row => `<tr>${columns.map(column => `<td class="${column.align === 'right' ? 'right' : ''}">${escapeHtml(this.format(row, column))}</td>`).join('')}</tr>`).join('')
                    : `<tr><td class="empty" colspan="${Math.max(1, columns.length)}">${escapeHtml(this.t('reports.noRecordsFound', 'No records found.'))}</td></tr>`}
                </tbody>
              </table>
            </section>
            <footer class="footer">${escapeHtml(this.t('reports.export.generatedBy', 'Generated from Atithi Suite'))}</footer>
          </main>
        </body>
      </html>`;
  }

  private reportFilterItems(generatedOn: string): Array<{ label: string; value: string }> {
    return [
      { label: this.t('reports.filters.hotel', 'Hotel'), value: this.selectedHotelName },
      { label: this.t('reports.filters.fromDate', 'From Date'), value: this.fromDate || '--' },
      { label: this.t('reports.filters.toDate', 'To Date'), value: this.toDate || '--' },
      { label: this.t('reports.export.generatedOn', 'Generated On'), value: generatedOn },
      { label: this.t('reports.filters.bookingStatus', 'Booking Status'), value: this.bookingStatus ? this.valueLabel(this.bookingStatus, 'bookingStatus') : this.t('reports.filters.all', 'All') },
      { label: this.t('reports.filters.paymentStatus', 'Payment Status'), value: this.paymentStatus ? this.valueLabel(this.paymentStatus, 'paymentStatus') : this.t('reports.filters.all', 'All') },
      { label: this.t('reports.filters.overlayType', 'Demand Overlay'), value: this.overlayType || this.t('reports.filters.allDemandDates', 'All demand dates') },
      { label: this.t('reports.filters.demandLevel', 'Demand Level'), value: this.demandLevel || this.t('reports.filters.allDemandLevels', 'All demand levels') },
      { label: this.t('reports.filters.search', 'Search'), value: this.searchText || this.t('reports.filters.all', 'All') },
    ];
  }

  private failExport(error: unknown): void {
    this.errorMessage = apiMessage(error, this.t('reports.error.exportReport', 'Unable to export report.'));
    this.exporting = false;
  }

  private registerShellFilters(): void {
    if (!this.definitions.length) {
      return;
    }

    const config = this.reportShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private reportShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'report-workbench',
      title: this.t('reports.filters.title', 'Report filters'),
      fields: [
        {
          id: 'reportCode',
          label: this.t('reports.filters.report', 'Report'),
          type: 'select',
          options: this.reportOptions(),
          defaultValue: this.reportCode,
          countAsActive: false,
          width: 'lg',
        },
        {
          id: 'hotelId',
          label: this.t('reports.filters.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          defaultValue: this.hotelId,
          countAsActive: false,
          width: 'lg',
        },
        {
          id: 'fromDate',
          label: this.t('reports.filters.fromDate', 'From Date'),
          type: 'date',
          defaultValue: firstDayOfMonth(),
          countAsActive: false,
          width: 'sm',
        },
        {
          id: 'toDate',
          label: this.t('reports.filters.toDate', 'To Date'),
          type: 'date',
          defaultValue: today(),
          countAsActive: false,
          width: 'sm',
        },
        {
          id: 'bookingStatus',
          label: this.t('reports.filters.bookingStatus', 'Booking Status'),
          type: 'select',
          options: this.bookingStatusOptions(),
        },
        {
          id: 'paymentStatus',
          label: this.t('reports.filters.paymentStatus', 'Payment Status'),
          type: 'select',
          options: this.paymentStatusOptions(),
        },
        {
          id: 'overlayType',
          label: this.t('reports.filters.overlayType', 'Demand Overlay'),
          type: 'select',
          options: [
            { label: this.t('reports.filters.allDemandDates', 'All demand dates'), value: '' },
            ...this.overlayTypeOptions,
          ],
        },
        {
          id: 'demandLevel',
          label: this.t('reports.filters.demandLevel', 'Demand Level'),
          type: 'select',
          options: [
            { label: this.t('reports.filters.allDemandLevels', 'All demand levels'), value: '' },
            ...this.demandLevelOptions,
          ],
        },
        {
          id: 'searchText',
          label: this.t('reports.filters.search', 'Search'),
          type: 'search',
          placeholder: this.t('reports.filters.searchPlaceholder', 'Booking, guest, invoice, receipt'),
          width: 'lg',
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private reportOptions(): ShellTopFilterOption[] {
    return this.definitions.map(definition => ({
      label: this.reportTitle(definition.reportCode, definition.reportName),
      value: definition.reportCode,
    }));
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('reports.filters.allHotels', 'All hotels'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id })),
    ];
  }

  private bookingStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('reports.filters.all', 'All'), value: '' },
      { label: this.t('status.booking.confirmed', 'Confirmed'), value: 'Confirmed' },
      { label: this.t('status.booking.checkedIn', 'Checked-in'), value: 'CheckedIn' },
      { label: this.t('status.booking.checkedOut', 'Checked-out'), value: 'CheckedOut' },
      { label: this.t('status.booking.cancelled', 'Cancelled'), value: 'Cancelled' },
      { label: this.t('status.booking.noShow', 'No-show'), value: 'NoShow' },
      { label: this.t('status.booking.hold', 'Hold'), value: 'Hold' },
    ];
  }

  private paymentStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('reports.filters.all', 'All'), value: '' },
      { label: this.t('status.payment.unpaid', 'Unpaid'), value: 'Unpaid' },
      { label: this.t('status.payment.partiallyPaid', 'Partially Paid'), value: 'PartiallyPaid' },
      { label: this.t('status.payment.paid', 'Paid'), value: 'Paid' },
      { label: this.t('status.payment.refundDue', 'Refund Due'), value: 'RefundDue' },
      { label: this.t('status.payment.refunded', 'Refunded'), value: 'Refunded' },
    ];
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      reportCode: this.reportCode,
      hotelId: this.hotelId,
      fromDate: this.fromDate,
      toDate: this.toDate,
      bookingStatus: this.bookingStatus,
      paymentStatus: this.paymentStatus,
      overlayType: this.overlayType,
      demandLevel: this.demandLevel,
      searchText: this.searchText,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const nextReportCode = values['reportCode'] || 'booking-report';
    const reportCodeChanged = nextReportCode !== this.reportCode;

    this.reportCode = nextReportCode;
    this.hotelId = values['hotelId'] ?? '';
    this.fromDate = values['fromDate'] || firstDayOfMonth();
    this.toDate = values['toDate'] || today();
    this.bookingStatus = values['bookingStatus'] || '';
    this.paymentStatus = values['paymentStatus'] || '';
    this.overlayType = values['overlayType'] || '';
    this.demandLevel = values['demandLevel'] || '';
    this.searchText = values['searchText'] || '';
    this.pageNumber = 1;

    this.registerShellFilters();

    if (reportCodeChanged) {
      this.reportChanged(nextReportCode);
      return;
    }

    this.viewReport();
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
        this.registerShellFilters();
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

function escapeHtml(value: string) {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function chunkPairs<T>(items: T[]): T[][] {
  const rows: T[][] = [];
  for (let index = 0; index < items.length; index += 2) {
    rows.push(items.slice(index, index + 2));
  }
  return rows;
}

function excelEmptyCells(count: number) {
  return count > 0 ? Array.from({ length: count }, () => '<td></td>').join('') : '';
}

function excelColumnWidth(column: ReportColumn) {
  const key = column.key.toLowerCase();
  if (key.includes('remarks') || key.includes('description') || key.includes('issue')) return 240;
  if (key.includes('guest') || key.includes('roomtype') || key.includes('source')) return 170;
  if (key.includes('number') || key.includes('mobile') || key.includes('invoice') || key.includes('receipt')) return 135;
  if (key.includes('status')) return 130;
  if (key.includes('date') || key.includes('checkin') || key.includes('checkout')) return 115;
  if (column.align === 'right' || key.includes('amount') || key.includes('total') || key.includes('balance') || key.includes('paid')) return 120;
  return 125;
}

function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}

function safeFileName(value: string) {
  return value.trim().replace(/[^a-z0-9-_]+/gi, '-').replace(/^-+|-+$/g, '') || 'export';
}

function timestampForFileName() {
  const date = new Date();
  const year = date.getFullYear();
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  const hours = `${date.getHours()}`.padStart(2, '0');
  const minutes = `${date.getMinutes()}`.padStart(2, '0');
  const seconds = `${date.getSeconds()}`.padStart(2, '0');
  return `${year}${month}${day}${hours}${minutes}${seconds}`;
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
