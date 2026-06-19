import { Directive, OnDestroy, OnInit, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import type { Observable } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import type { AuthState, UserHotel } from '../../core/models/auth.model';
import type {
  LinenApiResponse,
  LinenDocument,
  LinenDocumentQuery,
  LinenDocumentType,
  LinenPagedResponse,
  SaveLinenDocumentLineRequest,
  SaveLinenDocumentRequest,
} from '../../core/models/linen-laundry.model';
import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterField,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';

export const ACTIVE_STATUSES = ['Active', 'Inactive'] as const;
export const DOCUMENT_STATUSES = ['', 'Draft', 'Submitted', 'Sent', 'PartiallyReceived', 'Received', 'Approved', 'Rejected', 'Posted', 'Cancelled'] as const;

export interface LinenDocumentWorkflowConfig {
  title: string;
  subtitle: string;
  documentType: LinenDocumentType;
  lineMode: 'quantity' | 'outward' | 'inward' | 'issue' | 'damage';
  showRoom: boolean;
  showFloor: boolean;
  showBooking: boolean;
  showSource: boolean;
  showFromTo: boolean;
  showLaundry: boolean;
  showDestinations: boolean;
  showIssue: boolean;
  showDamage: boolean;
}

export function todayInput() {
  return new Date().toISOString().slice(0, 10);
}

export function nowInput() {
  return new Date().toISOString().slice(0, 16);
}

export function money(value: number | null | undefined) {
  return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value ?? 0);
}

export function quantity(value: number | null | undefined) {
  return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 3 }).format(value ?? 0);
}

export function statusClass(status: string | null | undefined) {
  const normalized = (status ?? '').toLowerCase();
  if (['posted', 'approved', 'received', 'active'].includes(normalized)) return 'is-good';
  if (['draft', 'submitted', 'sent', 'partiallyreceived'].includes(normalized)) return 'is-work';
  if (['cancelled', 'rejected', 'inactive'].includes(normalized)) return 'is-stop';
  return '';
}

export function linenHotelOptions(user: AuthState | null | undefined): UserHotel[] {
  return [...(user?.hotels ?? [])]
    .filter(hotel => hotel.canAccessHotel)
    .sort((left, right) => {
      if (left.isPrimaryHotel !== right.isPrimaryHotel) return left.isPrimaryHotel ? -1 : 1;
      return left.hotelName.localeCompare(right.hotelName);
    });
}

export function selectLinenHotelId(user: AuthState | null | undefined, requestedHotelId = '') {
  const hotels = linenHotelOptions(user);
  if (requestedHotelId && (!hotels.length || hotels.some(hotel => hotel.hotelId === requestedHotelId))) {
    return requestedHotelId;
  }
  if (user?.selectedHotelId && hotels.some(hotel => hotel.hotelId === user.selectedHotelId)) {
    return user.selectedHotelId;
  }
  return hotels[0]?.hotelId ?? '';
}

export function emptyDocumentLine(mode: LinenDocumentWorkflowConfig['lineMode']): SaveLinenDocumentLineRequest {
  return {
    sourceLineId: null,
    linenItemId: '',
    quantity: 1,
    dirtyQuantity: mode === 'outward' ? 1 : null,
    sentQuantity: mode === 'outward' ? 1 : null,
    receivedCleanQuantity: mode === 'inward' ? 1 : 0,
    damagedQuantity: 0,
    lostQuantity: 0,
    rejectedQuantity: 0,
    replacementCost: 0,
    recoveryAmount: 0,
    conditionStatus: mode === 'quantity' ? 'Clean' : null,
    direction: mode === 'quantity' ? 'Increase' : null,
    reason: mode === 'damage' ? 'Operational damage' : null,
    remarks: null,
  };
}

export function emptyDocument(mode: LinenDocumentWorkflowConfig['lineMode']): SaveLinenDocumentRequest {
  return {
    roomId: null,
    floorId: null,
    bookingId: null,
    sourceLocationId: null,
    fromLocationId: null,
    toLocationId: null,
    dirtyDestinationLocationId: null,
    cleanDestinationLocationId: null,
    damagedDestinationLocationId: null,
    lostDestinationLocationId: null,
    laundryProviderId: null,
    laundryType: 'ExternalVendor',
    laundryOutwardId: null,
    documentDateTimeUtc: nowInput(),
    businessDate: todayInput(),
    expectedReturnDate: null,
    challanNumber: null,
    cleaningChargeAmount: 0,
    vendorInvoiceNumber: null,
    housekeepingTaskId: null,
    issueToType: 'Department',
    recordType: 'Damage',
    responsibleParty: 'Unknown',
    approvalRequired: mode === 'damage',
    guestFolioId: null,
    remarks: null,
    lines: [emptyDocumentLine(mode)],
  };
}

@Directive()
export abstract class LinenRoutedPageBase implements OnInit, OnDestroy {
  route = inject(ActivatedRoute);
  service = inject(LinenLaundryService);
  auth = inject(AuthService);
  protected readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
  hotels: UserHotel[] = [];
  hotelId = '';
  loading = false;
  errorMessage = '';

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? 'Select hotel';
  }

  ngOnInit() {
    const user = this.auth.currentUser();
    this.hotels = linenHotelOptions(user);
    this.hotelId = selectLinenHotelId(user, this.route.snapshot.queryParamMap.get('hotelId') ?? '');
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  abstract load(): void;

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.errorMessage = '';
    this.registerShellFilters();
    if (hotelId) this.load();
    else this.clearData();
  }

  setBusy<T>(source: Observable<T>, next: (value: T) => void) {
    this.loading = true;
    this.errorMessage = '';
    source.subscribe({
      next: value => {
        next(value);
        this.loading = false;
      },
      error: error => {
        this.errorMessage = readError(error);
        this.loading = false;
      },
    });
  }

  protected registerShellFilters(): void {
    const config = this.shellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  protected shellFilterScreenId(): string {
    return `housekeeping-maintenance-${this.constructor.name}`;
  }

  protected shellFilterTitle(): string {
    return 'Housekeeping filters';
  }

  protected extraShellFilterFields(): ShellTopFilterField[] {
    return [];
  }

  protected extraShellFilterValues(): ShellTopFilterValues {
    return {};
  }

  protected applyExtraShellFilters(_values: ShellTopFilterValues): void {}

  protected clearData(): void {}

  private shellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: this.shellFilterScreenId(),
      title: this.shellFilterTitle(),
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
        },
        ...this.extraShellFilterFields(),
      ],
      values: {
        hotelId: this.hotelId,
        ...this.extraShellFilterValues(),
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
    this.applyExtraShellFilters(values);
    this.errorMessage = '';
    this.registerShellFilters();
    if (this.hotelId) this.load();
    else this.clearData();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: 'Select hotel', value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.hotelName, value: hotel.hotelId })),
    ];
  }
}

@Directive()
export abstract class LinenDocumentWorkflowBase extends LinenRoutedPageBase {
  abstract readonly config: LinenDocumentWorkflowConfig;
  query: LinenDocumentQuery = { status: '', pageNumber: 1, pageSize: 25 };
  rows: LinenDocument[] = [];
  form: SaveLinenDocumentRequest = emptyDocument('quantity');
  selectedDocument: LinenDocument | null = null;
  actionRemarks = '';

  override ngOnInit() {
    this.form = emptyDocument(this.config.lineMode);
    super.ngOnInit();
  }

  override load() {
    if (!this.hotelId) {
      this.rows = [];
      return;
    }
    this.setBusy(this.service.documents(this.hotelId, this.config.documentType, this.query), page => {
      this.rows = page.items;
    });
  }

  submit() {
    if (!this.hotelId) {
      this.errorMessage = 'Hotel id is required.';
      return;
    }
    this.setBusy(this.service.saveDocument(this.hotelId, this.config.documentType, this.form), response => {
      this.selectedDocument = response.data;
      this.form = emptyDocument(this.config.lineMode);
      this.load();
    });
  }

  post(document: LinenDocument) {
    this.documentAction(this.service.postDocument(this.hotelId, this.config.documentType, document.documentId, { businessDate: todayInput(), remarks: this.actionRemarks }));
  }

  cancel(document: LinenDocument) {
    this.documentAction(this.service.cancelDocument(this.hotelId, this.config.documentType, document.documentId, { remarks: this.actionRemarks }));
  }

  approveSelected(approved: boolean) {
    if (!this.selectedDocument) return;
    this.documentAction(this.service.approveDamageLoss(this.hotelId, this.selectedDocument.documentId, { approved, remarks: this.actionRemarks }));
  }

  createGuestCharge() {
    if (!this.selectedDocument) return;
    this.setBusy(this.service.createDamageLossGuestCharge(this.hotelId, this.selectedDocument.documentId, { description: this.actionRemarks }), () => {
      this.actionRemarks = '';
      this.load();
    });
  }

  select(document: LinenDocument) {
    this.selectedDocument = document;
  }

  addLine() {
    this.form.lines = [...this.form.lines, emptyDocumentLine(this.config.lineMode)];
  }

  removeLine(index: number) {
    this.form.lines = this.form.lines.filter((_, lineIndex) => lineIndex !== index);
  }

  lineMovement(line: SaveLinenDocumentLineRequest) {
    return quantity((line.receivedCleanQuantity || 0) + (line.damagedQuantity || 0) + (line.lostQuantity || 0) + (line.rejectedQuantity || 0) || line.sentQuantity || line.quantity);
  }

  formatQuantity(value: number | null | undefined) {
    return quantity(value);
  }

  formatMoney(value: number | null | undefined) {
    return money(value);
  }

  badgeClass(status: string | null | undefined) {
    return statusClass(status);
  }

  private documentAction(source: Observable<LinenApiResponse<LinenDocument>>) {
    if (!this.hotelId) return;
    this.setBusy(source, response => {
      this.selectedDocument = response.data;
      this.actionRemarks = '';
      this.load();
    });
  }

  applySearch() {
    this.query.pageNumber = 1;
    this.load();
  }

  protected override shellFilterScreenId(): string {
    return `housekeeping-maintenance-${this.config.documentType}`;
  }

  protected override extraShellFilterFields(): ShellTopFilterField[] {
    return [
      {
        id: 'status',
        label: 'Status',
        type: 'select',
        options: this.documentStatusOptions(),
      },
      {
        id: 'fromDate',
        label: 'From',
        type: 'date',
        width: 'sm',
      },
      {
        id: 'toDate',
        label: 'To',
        type: 'date',
        width: 'sm',
      },
    ];
  }

  protected override extraShellFilterValues(): ShellTopFilterValues {
    return {
      status: this.query.status ?? '',
      fromDate: this.query.fromDate ?? '',
      toDate: this.query.toDate ?? '',
    };
  }

  protected override applyExtraShellFilters(values: ShellTopFilterValues): void {
    this.query = {
      ...this.query,
      status: values['status'] || '',
      fromDate: values['fromDate'] || undefined,
      toDate: values['toDate'] || undefined,
      pageNumber: 1,
    };
  }

  protected override clearData(): void {
    this.rows = [];
  }

  private documentStatusOptions(): ShellTopFilterOption[] {
    return DOCUMENT_STATUSES.map(status => ({ label: status || 'All', value: status }));
  }
}

export const LINEN_DOCUMENT_WORKFLOW_TEMPLATE = `
  <section class="linen-page">
    <header class="linen-heading">
      <section>
        <p>Housekeeping & Maintenance</p>
        <h1>{{ config.title }}</h1>
        <span>{{ config.subtitle }}</span>
      </section>
      <section class="linen-heading-actions">
        <button type="button" class="linen-button primary" (click)="load()" [disabled]="loading || !hotelId">Refresh</button>
      </section>
    </header>

    @if (errorMessage) {
      <section class="linen-alert">{{ errorMessage }}</section>
    }

    <section class="linen-toolbar">
      <label>
        <span>Search</span>
        <input [(ngModel)]="query.search" placeholder="Number or remarks" (keyup.enter)="applySearch()" />
      </label>
    </section>

    <section class="linen-workspace">
      <form class="linen-panel linen-form" (ngSubmit)="submit()">
        <header>
          <h2>Draft {{ config.title }}</h2>
          <button type="submit" class="linen-button primary" [disabled]="loading || !hotelId">Save Draft</button>
        </header>

        <section class="linen-form-grid">
          @if (config.showRoom) {
            <label><span>Room ID</span><input [(ngModel)]="form.roomId" name="roomId" /></label>
          }
          @if (config.showFloor) {
            <label><span>Floor ID</span><input type="number" [(ngModel)]="form.floorId" name="floorId" /></label>
          }
          @if (config.showBooking) {
            <label><span>Booking ID</span><input [(ngModel)]="form.bookingId" name="bookingId" /></label>
          }
          @if (config.showSource) {
            <label><span>Source Location</span><input [(ngModel)]="form.sourceLocationId" name="sourceLocationId" /></label>
          }
          @if (config.showFromTo) {
            <label><span>From Location</span><input [(ngModel)]="form.fromLocationId" name="fromLocationId" /></label>
            <label><span>To Location</span><input [(ngModel)]="form.toLocationId" name="toLocationId" /></label>
          }
          @if (config.showDestinations) {
            <label><span>Dirty Destination</span><input [(ngModel)]="form.dirtyDestinationLocationId" name="dirtyDestinationLocationId" /></label>
            <label><span>Clean Destination</span><input [(ngModel)]="form.cleanDestinationLocationId" name="cleanDestinationLocationId" /></label>
            <label><span>Damaged Destination</span><input [(ngModel)]="form.damagedDestinationLocationId" name="damagedDestinationLocationId" /></label>
            <label><span>Lost Destination</span><input [(ngModel)]="form.lostDestinationLocationId" name="lostDestinationLocationId" /></label>
          }
          @if (config.showLaundry) {
            <label><span>Laundry Provider</span><input [(ngModel)]="form.laundryProviderId" name="laundryProviderId" /></label>
            <label><span>Laundry Type</span><select [(ngModel)]="form.laundryType" name="laundryType"><option>ExternalVendor</option><option>Internal</option></select></label>
            <label><span>Outward ID</span><input [(ngModel)]="form.laundryOutwardId" name="laundryOutwardId" /></label>
            <label><span>Expected Return</span><input type="date" [(ngModel)]="form.expectedReturnDate" name="expectedReturnDate" /></label>
            <label><span>Challan</span><input [(ngModel)]="form.challanNumber" name="challanNumber" /></label>
            <label><span>Cleaning Charge</span><input type="number" min="0" step="0.01" [(ngModel)]="form.cleaningChargeAmount" name="cleaningChargeAmount" /></label>
            <label><span>Vendor Invoice</span><input [(ngModel)]="form.vendorInvoiceNumber" name="vendorInvoiceNumber" /></label>
          }
          @if (config.showIssue) {
            <label><span>Issue To</span><select [(ngModel)]="form.issueToType" name="issueToType"><option>Room</option><option>FloorPantry</option><option>HousekeepingCart</option><option>Department</option></select></label>
          }
          @if (config.showDamage) {
            <label><span>Record Type</span><select [(ngModel)]="form.recordType" name="recordType"><option>Damage</option><option>Lost</option><option>Discard</option><option>UnderRepair</option><option>WriteOff</option><option>VendorRecovery</option></select></label>
            <label><span>Responsible</span><select [(ngModel)]="form.responsibleParty" name="responsibleParty"><option>Guest</option><option>Staff</option><option>LaundryVendor</option><option>Unknown</option><option>HotelOperationalLoss</option></select></label>
            <label class="linen-check"><input type="checkbox" [(ngModel)]="form.approvalRequired" name="approvalRequired" /> Approval required</label>
            <label><span>Guest Folio ID</span><input [(ngModel)]="form.guestFolioId" name="guestFolioId" /></label>
          }
          <label><span>Task ID</span><input [(ngModel)]="form.housekeepingTaskId" name="housekeepingTaskId" /></label>
          <label><span>Business Date</span><input type="date" [(ngModel)]="form.businessDate" name="businessDate" /></label>
          <label class="linen-wide"><span>Remarks</span><input [(ngModel)]="form.remarks" name="remarks" /></label>
        </section>

        <section class="linen-lines">
          <header>
            <h3>Lines</h3>
            <button type="button" class="linen-button" (click)="addLine()">Add Line</button>
          </header>
          @for (line of form.lines; track $index; let i = $index) {
            <section class="linen-line-row">
              <label><span>Item ID</span><input [(ngModel)]="line.linenItemId" [name]="'item' + i" /></label>
              @if (config.lineMode === 'inward') {
                <label><span>Outward Line</span><input [(ngModel)]="line.sourceLineId" [name]="'sourceLine' + i" /></label>
                <label><span>Sent</span><input type="number" min="0" step="0.001" [(ngModel)]="line.sentQuantity" [name]="'sent' + i" /></label>
                <label><span>Clean</span><input type="number" min="0" step="0.001" [(ngModel)]="line.receivedCleanQuantity" [name]="'clean' + i" /></label>
                <label><span>Damaged</span><input type="number" min="0" step="0.001" [(ngModel)]="line.damagedQuantity" [name]="'damaged' + i" /></label>
                <label><span>Lost</span><input type="number" min="0" step="0.001" [(ngModel)]="line.lostQuantity" [name]="'lost' + i" /></label>
                <label><span>Rejected</span><input type="number" min="0" step="0.001" [(ngModel)]="line.rejectedQuantity" [name]="'rejected' + i" /></label>
                <label><span>Reason</span><input [(ngModel)]="line.reason" [name]="'reason' + i" /></label>
              } @else if (config.lineMode === 'outward') {
                <label><span>Dirty Qty</span><input type="number" min="0" step="0.001" [(ngModel)]="line.dirtyQuantity" [name]="'dirty' + i" /></label>
                <label><span>Sent Qty</span><input type="number" min="0" step="0.001" [(ngModel)]="line.sentQuantity" [name]="'sent' + i" /></label>
              } @else if (config.lineMode === 'damage') {
                <label><span>Qty</span><input type="number" min="0" step="0.001" [(ngModel)]="line.quantity" [name]="'qty' + i" /></label>
                <label><span>Replacement</span><input type="number" min="0" step="0.01" [(ngModel)]="line.replacementCost" [name]="'replacement' + i" /></label>
                <label><span>Recovery</span><input type="number" min="0" step="0.01" [(ngModel)]="line.recoveryAmount" [name]="'recovery' + i" /></label>
                <label><span>Reason</span><input [(ngModel)]="line.reason" [name]="'reason' + i" /></label>
              } @else {
                <label><span>Qty</span><input type="number" min="0" step="0.001" [(ngModel)]="line.quantity" [name]="'qty' + i" /></label>
              }
              <label><span>Remarks</span><input [(ngModel)]="line.remarks" [name]="'lineRemarks' + i" /></label>
              <button type="button" class="linen-icon-button" title="Remove line" (click)="removeLine(i)" [disabled]="form.lines.length === 1">x</button>
            </section>
          }
        </section>
      </form>

      <section class="linen-panel">
        <header>
          <h2>Documents</h2>
          <label><span>Action Remarks</span><input [(ngModel)]="actionRemarks" /></label>
        </header>
        <section class="linen-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Number</th>
                <th>Status</th>
                <th>Date</th>
                <th>Room</th>
                <th>Lines</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (row of rows; track row.documentId) {
                <tr>
                  <td><strong>{{ row.documentNumber }}</strong></td>
                  <td><span class="linen-badge" [ngClass]="badgeClass(row.status)">{{ row.status }}</span></td>
                  <td>{{ row.documentDateTimeUtc | date:'short' }}</td>
                  <td>{{ row.roomNumber || row.roomId || '-' }}</td>
                  <td>{{ row.lines.length }}</td>
                  <td class="linen-actions">
                    <button type="button" class="linen-button" (click)="select(row)">View</button>
                    <button type="button" class="linen-button primary" (click)="post(row)" [disabled]="row.status === 'Posted' || row.status === 'Cancelled'">Post</button>
                    <button type="button" class="linen-button danger" (click)="cancel(row)" [disabled]="row.status === 'Posted' || row.status === 'Cancelled'">Cancel</button>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="linen-empty">{{ loading ? 'Loading documents' : 'No documents found' }}</td></tr>
              }
            </tbody>
          </table>
        </section>
      </section>
    </section>

    @if (selectedDocument) {
      <section class="linen-panel linen-detail">
        <header>
          <h2>{{ selectedDocument.documentNumber }}</h2>
          <span class="linen-badge" [ngClass]="badgeClass(selectedDocument.status)">{{ selectedDocument.status }}</span>
        </header>
        @if (config.showDamage) {
          <section class="linen-actions">
            <button type="button" class="linen-button primary" (click)="approveSelected(true)">Approve</button>
            <button type="button" class="linen-button danger" (click)="approveSelected(false)">Reject</button>
            <button type="button" class="linen-button" (click)="createGuestCharge()">Guest Charge</button>
          </section>
        }
        <section class="linen-detail-grid">
          <span>Posted transaction</span><strong>{{ selectedDocument.postedTransactionId || '-' }}</strong>
          <span>Guest charge</span><strong>{{ selectedDocument.guestFolioChargeId || '-' }}</strong>
          <span>Remarks</span><strong>{{ selectedDocument.remarks || '-' }}</strong>
        </section>
        <section class="linen-table-wrap">
          <table>
            <thead><tr><th>Item</th><th>Quantity</th><th>Recovery</th><th>Reason</th></tr></thead>
            <tbody>
              @for (line of selectedDocument.lines; track line.lineId) {
                <tr>
                  <td>{{ line.itemCode }} {{ line.itemName }}</td>
                  <td>{{ formatQuantity(line.quantity || line.sentQuantity || line.receivedCleanQuantity) }}</td>
                  <td>{{ formatMoney(line.recoveryAmount) }}</td>
                  <td>{{ line.reason || '-' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </section>
      </section>
    }
  </section>
`;

function readError(error: unknown) {
  if (typeof error === 'object' && error !== null && 'error' in error) {
    const body = (error as { error?: { message?: string } }).error;
    if (body?.message) return body.message;
  }
  return 'The linen request could not be completed.';
}
