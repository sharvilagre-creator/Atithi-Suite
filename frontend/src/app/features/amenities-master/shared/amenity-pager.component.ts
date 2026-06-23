import {
  AfterViewInit,
  AfterViewChecked,
  Component,
  ElementRef,
  EventEmitter,
  HostListener,
  Input,
  OnChanges,
  OnDestroy,
  OnInit,
  Output,
  SimpleChanges,
  effect,
  inject,
} from '@angular/core';
import { ListPreferencesService, normalizeRowsPerPage } from '../../../core/services/list-preferences.service';
import { TranslationService } from '../../../core/services/translation.service';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityExportFormat, exportDomTable } from './table-export';

export interface AmenityPageEvent {
  pageIndex: number;
  pageSize: number;
}

@Component({
  selector: 'app-amenity-pager',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    <footer class="amenity-pager pms-pager" [attr.aria-label]="'common.tablePagination' | t">
      @if (showScrollActions) {
        <section class="amenity-scroll-actions" [attr.aria-label]="label('common.scrollColumns', 'Scroll Columns')">
          <button
            class="amenity-scroll-button"
            type="button"
            [attr.aria-label]="label('common.scrollColumnsLeft', 'Scroll columns left')"
            (click)="scrollColumns('left')"
          >
            <span class="amenity-scroll-icon" aria-hidden="true">&laquo;</span>
            <span class="amenity-scroll-text">{{ label('common.scrollColumns', 'Scroll Columns') }}</span>
          </button>
          <button
            class="amenity-scroll-button"
            type="button"
            [attr.aria-label]="label('common.scrollColumnsRight', 'Scroll columns right')"
            (click)="scrollColumns('right')"
          >
            <span class="amenity-scroll-text">{{ label('common.scrollColumns', 'Scroll Columns') }}</span>
            <span class="amenity-scroll-icon" aria-hidden="true">&raquo;</span>
          </button>
        </section>
      }

      <section class="amenity-page-summary">
        <span>{{ label('common.page', 'Page') }}</span>
        <input
          class="amenity-page-current"
          type="number"
          min="1"
          [max]="totalPages"
          [value]="pageIndex + 1"
          [attr.aria-label]="label('common.currentPage', 'Current page')"
          (change)="goToPage(($any($event.target).value))"
          (keyup.enter)="goToPage(($any($event.target).value))"
        />
        <span>{{ label('common.of', 'of') }} {{ totalPages }}</span>
        <span class="amenity-page-total">{{ label('common.total', 'Total') }}: {{ length }}</span>
      </section>

      <section class="amenity-pager-tools">
        <label class="amenity-page-size">
          <span>{{ label('common.rows', 'Rows') }}</span>
          <select [value]="pageSize" (change)="changePageSize($event)">
            @for (option of effectivePageSizeOptions; track option) {
              <option [value]="option">{{ option }}</option>
            }
          </select>
        </label>

        <section class="amenity-page-actions" [attr.aria-label]="'common.pageNavigation' | t">
          <button class="amenity-page-button amenity-page-nav amenity-page-first" type="button" [disabled]="!canPrevious" [attr.aria-label]="label('common.firstPage', 'First page')" (click)="goFirst()"></button>
          <button class="amenity-page-button amenity-page-nav amenity-page-prev" type="button" [disabled]="!canPrevious" [attr.aria-label]="label('common.previous', 'Previous')" (click)="goPrevious()"></button>
          <button class="amenity-page-button amenity-page-nav amenity-page-next" type="button" [disabled]="!canNext" [attr.aria-label]="label('common.next', 'Next')" (click)="goNext()"></button>
          <button class="amenity-page-button amenity-page-nav amenity-page-last" type="button" [disabled]="!canNext" [attr.aria-label]="label('common.lastPage', 'Last page')" (click)="goLast()"></button>
        </section>
      </section>
    </footer>
  `,
})
export class AmenityPagerComponent implements AfterViewInit, AfterViewChecked, OnChanges, OnInit, OnDestroy {
  private readonly elementRef = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly translations = inject(TranslationService);
  private readonly listPreferences = inject(ListPreferencesService);
  private setupTimer: number | null = null;
  private serialNumberSignature = '';
  private exportHost: HTMLSpanElement | null = null;
  private exportButton: HTMLButtonElement | null = null;
  private exportButtonText: HTMLSpanElement | null = null;
  private exportPopover: HTMLSpanElement | null = null;
  private exportMenuOpen = false;
  private initialized = false;
  private appliedPreferredPageSize: number | null = null;
  private readonly exportUnlisteners: Array<() => void> = [];

  @Input() length = 0;
  @Input() pageIndex = 0;
  @Input() pageSize = 8;
  @Input() pageSizeOptions: number[] = [8, 20, 50, 100];
  @Input() enableExport = true;
  @Input() enableDomSorting = true;
  @Input() enableDomPagination = false;
  @Input() enableSerialNumber = true;
  @Input() showScrollActions = true;
  @Input() exportTitle = 'Listing';
  @Input() exportFileName = 'listing';
  @Output() page = new EventEmitter<AmenityPageEvent>();

  constructor() {
    effect(() => {
      const rowsPerPage = this.listPreferences.rowsPerPage();
      if (this.initialized) this.queuePreferredPageSize(rowsPerPage);
    });
  }

  get effectivePageSizeOptions() {
    const options = [
      this.pageSize,
      this.listPreferences.rowsPerPage(),
      ...this.pageSizeOptions,
    ]
      .map(option => normalizeRowsPerPage(option))
      .filter((option): option is number => option !== null);

    return Array.from(new Set(options)).sort((first, second) => first - second);
  }

  get startItem() {
    return this.length === 0 ? 0 : this.pageIndex * this.pageSize + 1;
  }

  get endItem() {
    return Math.min(this.length, (this.pageIndex + 1) * this.pageSize);
  }

  get totalPages() {
    return Math.max(1, Math.ceil(this.length / this.pageSize));
  }

  get canPrevious() {
    return this.pageIndex > 0;
  }

  get canNext() {
    return this.endItem < this.length;
  }

  ngAfterViewInit() {
    this.scheduleUiSetup();
  }

  ngOnInit() {
    this.initialized = true;
    this.queuePreferredPageSize(this.listPreferences.rowsPerPage());
  }

  ngAfterViewChecked() {
    this.updateToolbarExportLabels();
    this.scheduleSerialNumberRefreshIfNeeded();
  }

  ngOnChanges(_changes: SimpleChanges) {
    if (this.enableDomPagination) this.clampPageIndex();
    this.scheduleUiSetup();
    this.updateExportButtonState();
  }

  ngOnDestroy() {
    if (this.setupTimer !== null) window.clearTimeout(this.setupTimer);
    this.removeToolbarExport();
  }

  @HostListener('document:click')
  closeToolbarExportMenu() {
    this.setExportMenuOpen(false);
  }

  goPrevious() {
    if (!this.canPrevious) return;
    const nextPageIndex = this.pageIndex - 1;
    this.pageIndex = nextPageIndex;
    this.page.emit({ pageIndex: nextPageIndex, pageSize: this.pageSize });
    this.scheduleUiSetup();
  }

  goFirst() {
    if (!this.canPrevious) return;
    this.pageIndex = 0;
    this.page.emit({ pageIndex: 0, pageSize: this.pageSize });
    this.scheduleUiSetup();
  }

  goNext() {
    if (!this.canNext) return;
    const nextPageIndex = this.pageIndex + 1;
    this.pageIndex = nextPageIndex;
    this.page.emit({ pageIndex: nextPageIndex, pageSize: this.pageSize });
    this.scheduleUiSetup();
  }

  goLast() {
    if (!this.canNext) return;
    const nextPageIndex = this.totalPages - 1;
    this.pageIndex = nextPageIndex;
    this.page.emit({ pageIndex: nextPageIndex, pageSize: this.pageSize });
    this.scheduleUiSetup();
  }

  changePageSize(event: Event) {
    const nextPageSize = Number((event.target as HTMLSelectElement).value) || 8;
    const firstVisibleItemIndex = this.pageIndex * this.pageSize;
    const nextPageIndex = Math.floor(firstVisibleItemIndex / nextPageSize);
    this.pageIndex = nextPageIndex;
    this.pageSize = nextPageSize;
    this.clampPageIndex();
    this.page.emit({ pageIndex: this.pageIndex, pageSize: nextPageSize });
    this.scheduleUiSetup();
  }

  goToPage(value: number | string) {
    const parsed = Number(value);
    if (!Number.isFinite(parsed)) {
      return;
    }

    const nextPageIndex = Math.min(this.totalPages, Math.max(1, Math.trunc(parsed))) - 1;
    if (nextPageIndex === this.pageIndex) {
      return;
    }

    this.pageIndex = nextPageIndex;
    this.page.emit({ pageIndex: nextPageIndex, pageSize: this.pageSize });
    this.scheduleUiSetup();
  }

  scrollColumns(direction: 'left' | 'right') {
    const host = this.findScrollHost();
    if (!host) {
      return;
    }

    const distance = Math.max(320, Math.floor(host.clientWidth * 0.72));
    host.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
  }

  private queuePreferredPageSize(value: number | null) {
    queueMicrotask(() => this.applyPreferredPageSize(value));
  }

  private applyPreferredPageSize(value: number | null) {
    const preferredPageSize = normalizeRowsPerPage(value);
    if (preferredPageSize === null || preferredPageSize === this.appliedPreferredPageSize) return;

    this.appliedPreferredPageSize = preferredPageSize;
    if (preferredPageSize === this.pageSize) return;

    const firstVisibleItemIndex = this.pageIndex * this.pageSize;
    const nextPageIndex = Math.floor(firstVisibleItemIndex / preferredPageSize);
    this.pageIndex = nextPageIndex;
    this.pageSize = preferredPageSize;
    this.clampPageIndex();
    this.page.emit({ pageIndex: this.pageIndex, pageSize: preferredPageSize });
    this.scheduleUiSetup();
  }

  private scheduleUiSetup() {
    if (this.setupTimer !== null) window.clearTimeout(this.setupTimer);
    this.setupTimer = window.setTimeout(() => {
      this.setupTimer = null;
      this.ensureSerialNumberColumn();
      this.setupDomSorting();
      this.setupToolbarExport();
      this.applyDomPagination();
      this.updateSerialNumberCells();
    });
  }

  private scheduleSerialNumberRefreshIfNeeded() {
    if (!this.enableSerialNumber) return;

    const signature = this.currentSerialNumberSignature();
    if (signature === this.serialNumberSignature) return;
    this.serialNumberSignature = signature;
    this.scheduleUiSetup();
  }

  private setupToolbarExport() {
    if (!this.enableExport) {
      this.removeToolbarExport();
      return;
    }

    const toolbar = this.findExportToolbar();
    if (!toolbar) {
      this.removeToolbarExport();
      return;
    }

    if (!this.exportHost) this.createToolbarExport();
    if (!this.exportHost) return;

    const referenceNode = this.exportInsertionReference(toolbar);
    if (this.exportHost.parentElement !== toolbar || this.exportHost.nextElementSibling !== referenceNode) {
      toolbar.insertBefore(this.exportHost, referenceNode);
    }
    this.updateExportButtonState();
  }

  private createToolbarExport() {
    const host = document.createElement('span');
    host.className = 'amenity-export-menu amenity-toolbar-export-menu';

    const button = document.createElement('button');
    button.className = 'amenity-primary-button amenity-export-trigger';
    button.type = 'button';
    button.setAttribute('aria-haspopup', 'menu');
    button.setAttribute('aria-expanded', 'false');
    button.setAttribute('aria-label', this.t('common.export'));

    const icon = document.createElement('span');
    icon.className = 'amenity-export-icon';
    icon.setAttribute('aria-hidden', 'true');
    const text = document.createElement('span');
    text.textContent = this.t('common.export');
    const arrow = document.createElement('span');
    arrow.className = 'amenity-export-arrow';
    arrow.setAttribute('aria-hidden', 'true');
    button.append(icon, text, arrow);

    const popover = document.createElement('span');
    popover.className = 'amenity-export-popover';
    popover.setAttribute('role', 'menu');
    popover.hidden = true;

    (['Excel', 'Pdf', 'Csv'] as AmenityExportFormat[]).forEach(format => {
      const item = document.createElement('button');
      item.type = 'button';
      item.setAttribute('role', 'menuitem');
      item.dataset['format'] = format;
      item.textContent = this.t('amenitiesMaster.exportTo', { format });
      const onClick = (event: MouseEvent) => {
        event.stopPropagation();
        this.exportTable(format);
      };
      item.addEventListener('click', onClick);
      this.exportUnlisteners.push(() => item.removeEventListener('click', onClick));
      popover.append(item);
    });

    const onButtonClick = (event: MouseEvent) => this.toggleExportMenu(event);
    const onHostClick = (event: MouseEvent) => event.stopPropagation();
    const onButtonKeydown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') this.setExportMenuOpen(false);
    };
    button.addEventListener('click', onButtonClick);
    button.addEventListener('keydown', onButtonKeydown);
    host.addEventListener('click', onHostClick);
    this.exportUnlisteners.push(
      () => button.removeEventListener('click', onButtonClick),
      () => button.removeEventListener('keydown', onButtonKeydown),
      () => host.removeEventListener('click', onHostClick)
    );

    host.append(button, popover);
    this.exportHost = host;
    this.exportButton = button;
    this.exportButtonText = text;
    this.exportPopover = popover;
  }

  private updateToolbarExportLabels() {
    if (this.exportButton) this.exportButton.setAttribute('aria-label', this.t('common.export'));
    if (this.exportButtonText) this.exportButtonText.textContent = this.t('common.export');
    this.exportPopover?.querySelectorAll('button[data-format]').forEach(item => {
      const format = item.getAttribute('data-format') ?? '';
      item.textContent = this.t('amenitiesMaster.exportTo', { format });
    });
  }

  private toggleExportMenu(event: MouseEvent) {
    event.stopPropagation();
    if (this.length === 0) return;
    this.setExportMenuOpen(!this.exportMenuOpen);
  }

  private setExportMenuOpen(open: boolean) {
    this.exportMenuOpen = open;
    if (this.exportButton) this.exportButton.setAttribute('aria-expanded', String(open));
    if (this.exportPopover) this.exportPopover.hidden = !open;
  }

  private exportTable(format: AmenityExportFormat) {
    const table = this.findTable();
    if (!table) return;
    exportDomTable(table, format, this.exportTitle, this.exportFileName);
    this.setExportMenuOpen(false);
  }

  private updateExportButtonState() {
    if (!this.exportButton) return;
    this.exportButton.disabled = this.length === 0;
  }

  private removeToolbarExport() {
    this.setExportMenuOpen(false);
    this.exportHost?.remove();
    while (this.exportUnlisteners.length) this.exportUnlisteners.pop()?.();
    this.exportHost = null;
    this.exportButton = null;
    this.exportButtonText = null;
    this.exportPopover = null;
  }

  private findExportToolbar() {
    const panel = this.elementRef.nativeElement.closest('.amenity-panel, .amenities-master-surface') as HTMLElement | null;
    if (!panel) return null;

    const selectors = [
      '.amenity-panel-toolbar .toolbar-actions',
      '.template-actions',
      '.toolbar-actions',
      '.provider-list-header',
      '.rule-list-header',
      '.reminder-list-header',
      '.template-list-header',
    ];
    for (const selector of selectors) {
      const toolbar = panel.querySelector(selector);
      if (toolbar instanceof HTMLElement) return toolbar;
    }
    return null;
  }

  private exportInsertionReference(toolbar: HTMLElement) {
    const isActionToolbar = toolbar.classList.contains('toolbar-actions') || toolbar.classList.contains('template-actions');
    if (!isActionToolbar) return null;

    const children = Array.from(toolbar.children).filter(child => child !== this.exportHost);
    const searchIndex = children.findIndex(child => normalizeSortText(child.textContent ?? '').toLowerCase().includes('search'));
    if (searchIndex >= 0) return (children[searchIndex + 1] as HTMLElement | undefined) ?? null;

    const addControl = children.find(child => /\b(add|new)\b/i.test(child.textContent ?? ''));
    if (addControl) return addControl as HTMLElement;

    return (children[1] as HTMLElement | undefined) ?? null;
  }

  private setupDomSorting() {
    if (!this.enableDomSorting) return;

    const table = this.findTable();
    const headers = Array.from(table?.tHead?.rows[0]?.cells ?? []) as HTMLTableCellElement[];
    headers.forEach((header, index) => {
      if (header.dataset['amenitySortBound'] === 'true' || this.isNonSortableHeader(header)) return;
      header.dataset['amenitySortBound'] = 'true';
      header.classList.add('amenity-dom-sortable');
      header.tabIndex = 0;
      header.addEventListener('click', () => this.sortDomTable(index, header));
      header.addEventListener('keydown', event => {
        if (event.key !== 'Enter' && event.key !== ' ') return;
        event.preventDefault();
        this.sortDomTable(index, header);
      });
    });
  }

  private sortDomTable(columnIndex: number, activeHeader: HTMLTableCellElement) {
    const table = this.findTable();
    const body = table?.tBodies[0];
    if (!table || !body) return;

    const currentColumn = table.dataset['amenitySortColumn'];
    const currentDirection = table.dataset['amenitySortDirection'];
    const nextDirection = currentColumn === String(columnIndex) && currentDirection === 'asc' ? 'desc' : 'asc';
    table.dataset['amenitySortColumn'] = String(columnIndex);
    table.dataset['amenitySortDirection'] = nextDirection;

    Array.from(table.tHead?.rows[0]?.cells ?? []).forEach(header => {
      header.classList.remove('amenity-dom-sort-asc', 'amenity-dom-sort-desc');
      header.setAttribute('aria-sort', 'none');
    });
    activeHeader.classList.add(nextDirection === 'asc' ? 'amenity-dom-sort-asc' : 'amenity-dom-sort-desc');
    activeHeader.setAttribute('aria-sort', nextDirection === 'asc' ? 'ascending' : 'descending');

    const multiplier = nextDirection === 'asc' ? 1 : -1;
    Array.from(body.rows)
      .sort((left, right) => multiplier * compareCellText(left.cells[columnIndex]?.textContent ?? '', right.cells[columnIndex]?.textContent ?? ''))
      .forEach(row => body.appendChild(row));
    this.applyDomPagination();
  }

  private findTable() {
    const host = this.elementRef.nativeElement;
    const scopedHost = host.closest([
      '.amenity-table-wrap',
      '.app-list-table-wrap',
      '.system-admin-table-wrap',
      '.ops-table-wrap',
      '.arrival-table-wrap',
      '.hm-board',
      '.hm-table-wrap',
      '.gateway-table-wrap',
      '.grid-panel',
      '.rw-report',
    ].join(', ')) as HTMLElement | null;
    const scopedTable = scopedHost ? this.lastTableBefore(scopedHost, host) ?? scopedHost.querySelector('table') : null;
    if (scopedTable instanceof HTMLTableElement) return scopedTable;

    return this.previousTable(host);
  }

  private isNonSortableHeader(header: HTMLTableCellElement) {
    const label = (header.textContent ?? '').trim().toLowerCase();
    return header.classList.contains('amenity-sr-no-cell') ||
      !label ||
      ['action', 'actions', 'manage'].includes(label) ||
      Boolean(header.querySelector('.amenity-sort-button, button, a, input, select'));
  }

  private applyDomPagination() {
    if (!this.enableDomPagination) return;

    const body = this.findTable()?.tBodies[0];
    if (!body) return;

    this.clampPageIndex();
    const start = this.pageIndex * this.pageSize;
    const end = start + this.pageSize;
    Array.from(body.rows).forEach((row, index) => {
      row.hidden = index < start || index >= end;
    });
  }

  private clampPageIndex() {
    const totalPages = Math.max(1, Math.ceil(this.length / this.pageSize));
    this.pageIndex = Math.max(0, Math.min(this.pageIndex, totalPages - 1));
  }

  private ensureSerialNumberColumn() {
    const table = this.findTable();
    if (!table) return;

    if (!this.enableSerialNumber || table.dataset['serialNumber'] === 'false' || table.classList.contains('no-sr-no')) {
      this.removeSerialNumberColumn(table);
      return;
    }

    table.classList.add('amenity-has-sr-no');
    const headerRow = table.tHead?.rows[0];
    if (!headerRow) return;

    const serialHeader = this.serialCell(headerRow.cells) ?? this.createSerialHeaderCell();
    serialHeader.textContent = this.t('common.srNo');
    serialHeader.setAttribute('aria-label', this.t('common.serialNumber'));
    if (headerRow.firstElementChild !== serialHeader) {
      headerRow.insertBefore(serialHeader, headerRow.firstElementChild);
    }
  }

  private updateSerialNumberCells() {
    const table = this.findTable();
    const body = table?.tBodies[0];
    if (!table || !body || !this.enableSerialNumber) return;

    const rows = Array.from(body.rows);
    const pageOffset = this.enableDomPagination ? 0 : Math.max(0, this.pageIndex) * this.pageSize;
    let dataRowIndex = 0;

    rows.forEach((row, rowIndex) => {
      if (this.isEmptyBodyRow(row)) {
        this.removeSerialCell(row);
        this.expandEmptyRowColspan(row, table);
        return;
      }

      this.restoreEmptyRowColspan(row);
      let cell = this.serialCell(row.cells);
      if (!cell) {
        cell = this.createSerialBodyCell();
      }

      cell.setAttribute('data-label', this.t('common.srNo'));
      if (row.firstElementChild !== cell) {
        row.insertBefore(cell, row.firstElementChild);
      }

      const serialNumber = this.enableDomPagination ? rowIndex + 1 : pageOffset + dataRowIndex + 1;
      cell.textContent = String(serialNumber);
      dataRowIndex += 1;
    });

    this.serialNumberSignature = this.currentSerialNumberSignature();
  }

  private removeSerialNumberColumn(table: HTMLTableElement) {
    table.classList.remove('amenity-has-sr-no');
    table.querySelectorAll('.amenity-sr-no-cell').forEach(cell => cell.remove());
    Array.from(table.tBodies[0]?.rows ?? []).forEach(row => this.restoreEmptyRowColspan(row));
  }

  private createSerialHeaderCell() {
    const cell = document.createElement('th');
    cell.className = 'amenity-sr-no-cell';
    cell.scope = 'col';
    cell.textContent = this.t('common.srNo');
    cell.setAttribute('aria-label', this.t('common.serialNumber'));
    cell.style.width = '64px';
    return cell;
  }

  private createSerialBodyCell() {
    const cell = document.createElement('td');
    cell.className = 'amenity-sr-no-cell';
    cell.setAttribute('data-label', this.t('common.srNo'));
    cell.style.width = '64px';
    return cell;
  }

  private serialCell(cells: HTMLCollectionOf<HTMLTableCellElement>) {
    return Array.from(cells).find(cell => cell.classList.contains('amenity-sr-no-cell')) ?? null;
  }

  private removeSerialCell(row: HTMLTableRowElement) {
    this.serialCell(row.cells)?.remove();
  }

  private isEmptyBodyRow(row: HTMLTableRowElement) {
    const cells = Array.from(row.cells).filter(cell => !cell.classList.contains('amenity-sr-no-cell'));
    return cells.length === 1 && cells[0].colSpan > 1;
  }

  private expandEmptyRowColspan(row: HTMLTableRowElement, table: HTMLTableElement) {
    const cell = Array.from(row.cells).find(item => !item.classList.contains('amenity-sr-no-cell'));
    if (!cell) return;
    if (!cell.dataset['originalColspan']) cell.dataset['originalColspan'] = String(cell.colSpan);
    const headerCount = table.tHead?.rows[0]?.cells.length ?? cell.colSpan;
    cell.colSpan = Math.max(Number(cell.dataset['originalColspan']) + 1, headerCount);
  }

  private restoreEmptyRowColspan(row: HTMLTableRowElement) {
    Array.from(row.cells).forEach(cell => {
      const original = cell.dataset['originalColspan'];
      if (!original) return;
      cell.colSpan = Number(original);
      delete cell.dataset['originalColspan'];
    });
  }

  private currentSerialNumberSignature() {
    const table = this.findTable();
    if (!table) return 'no-table';
    const headerCells = Array.from(table.tHead?.rows[0]?.cells ?? []);
    const headerSerialIndex = headerCells.findIndex(cell => cell.classList.contains('amenity-sr-no-cell'));
    const bodyRows = Array.from(table.tBodies[0]?.rows ?? []);
    const serialCells = table.tBodies[0]?.querySelectorAll('td.amenity-sr-no-cell').length ?? 0;
    const firstRowSerialIndex = bodyRows[0]
      ? Array.from(bodyRows[0].cells).findIndex(cell => cell.classList.contains('amenity-sr-no-cell'))
      : -1;
    return [
      this.enableSerialNumber,
      this.enableDomPagination,
      this.pageIndex,
      this.pageSize,
      bodyRows.length,
      serialCells,
      headerSerialIndex,
      firstRowSerialIndex,
    ].join('|');
  }

  private previousTable(host: HTMLElement) {
    let element = host.previousElementSibling;
    while (element) {
      const table = this.lastTableIn(element);
      if (table) return table;
      element = element.previousElementSibling;
    }

    const parent = host.parentElement;
    return parent ? this.lastTableBefore(parent, host) : null;
  }

  private lastTableIn(element: Element) {
    if (element instanceof HTMLTableElement) return element;
    const tables = Array.from(element.querySelectorAll('table')) as HTMLTableElement[];
    return tables.length ? tables[tables.length - 1] : null;
  }

  private lastTableBefore(scope: HTMLElement, host: HTMLElement) {
    const tables = Array.from(scope.querySelectorAll('table')) as HTMLTableElement[];
    const previousTables = tables.filter(table => Boolean(table.compareDocumentPosition(host) & Node.DOCUMENT_POSITION_FOLLOWING));
    return previousTables.length ? previousTables[previousTables.length - 1] : null;
  }

  private findScrollHost() {
    const table = this.findTable();
    let element = table?.parentElement ?? null;

    while (element) {
      const overflowX = getComputedStyle(element).overflowX;
      if ((overflowX === 'auto' || overflowX === 'scroll' || overflowX === 'overlay') && element.scrollWidth > element.clientWidth + 4) {
        return element;
      }
      element = element.parentElement;
    }

    return null;
  }

  label(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private t(key: string, params?: Record<string, string | number>) {
    return this.translations.translate(key, params);
  }
}

function compareCellText(left: string, right: string) {
  const leftText = normalizeSortText(left);
  const rightText = normalizeSortText(right);
  const leftNumber = parseNumber(leftText);
  const rightNumber = parseNumber(rightText);
  if (leftNumber !== null && rightNumber !== null) return leftNumber - rightNumber;

  const leftDate = Date.parse(leftText);
  const rightDate = Date.parse(rightText);
  if (Number.isFinite(leftDate) && Number.isFinite(rightDate)) return leftDate - rightDate;

  return leftText.localeCompare(rightText, undefined, { numeric: true, sensitivity: 'base' });
}

function normalizeSortText(value: string) {
  return value.replace(/\s+/g, ' ').trim();
}

function parseNumber(value: string) {
  const cleaned = value.replace(/[\u20b9$,%\s,]/g, '');
  if (!/^-?\d+(\.\d+)?$/.test(cleaned)) return null;
  const parsed = Number(cleaned);
  return Number.isFinite(parsed) ? parsed : null;
}
