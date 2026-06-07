import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  ApproveLinenDamageLossRequest,
  CreateLinenGuestChargeRequest,
  CreateLinenGuestChargeResponse,
  LinenApiResponse,
  LinenCategory,
  LinenDashboardQuery,
  LinenDashboardResponse,
  LinenDocument,
  LinenDocumentActionRequest,
  LinenDocumentQuery,
  LinenDocumentType,
  LinenItem,
  LinenItemQuery,
  LinenLocation,
  LinenLocationQuery,
  LinenPagedQuery,
  LinenPagedResponse,
  LinenReportQuery,
  LinenReportRow,
  LinenStockBalance,
  LinenStockBalanceQuery,
  LinenStockLedger,
  LinenStockLedgerQuery,
  LinenTaskSummary,
  SaveLinenCategoryRequest,
  SaveLinenDocumentRequest,
  SaveLinenItemRequest,
  SaveLinenLocationRequest,
  SaveLinenParLevelRequest,
} from '../models/linen-laundry.model';

@Injectable({ providedIn: 'root' })
export class LinenLaundryService {
  private readonly http = inject(HttpClient);

  dashboard(hotelId: string, query: LinenDashboardQuery = {}) {
    return this.http.get<LinenDashboardResponse>(this.url(hotelId, 'dashboard'), { params: toParams(query) });
  }

  categories(hotelId: string, query: LinenPagedQuery = {}) {
    return this.http.get<LinenPagedResponse<LinenCategory>>(this.url(hotelId, 'categories'), { params: toParams(query) });
  }

  saveCategory(hotelId: string, request: SaveLinenCategoryRequest, categoryId?: string | null) {
    const body = normalizeCategory(request);
    return categoryId
      ? this.http.put<LinenApiResponse<LinenCategory>>(this.url(hotelId, `categories/${categoryId}`), body)
      : this.http.post<LinenApiResponse<LinenCategory>>(this.url(hotelId, 'categories'), body);
  }

  items(hotelId: string, query: LinenItemQuery = {}) {
    return this.http.get<LinenPagedResponse<LinenItem>>(this.url(hotelId, 'items'), { params: toParams(query) });
  }

  saveItem(hotelId: string, request: SaveLinenItemRequest, itemId?: string | null) {
    const body = normalizeItem(request);
    return itemId
      ? this.http.put<LinenApiResponse<LinenItem>>(this.url(hotelId, `items/${itemId}`), body)
      : this.http.post<LinenApiResponse<LinenItem>>(this.url(hotelId, 'items'), body);
  }

  locations(hotelId: string, query: LinenLocationQuery = {}) {
    return this.http.get<LinenPagedResponse<LinenLocation>>(this.url(hotelId, 'locations'), { params: toParams(query) });
  }

  saveLocation(hotelId: string, request: SaveLinenLocationRequest, locationId?: string | null) {
    const body = normalizeLocation(request);
    return locationId
      ? this.http.put<LinenApiResponse<LinenLocation>>(this.url(hotelId, `locations/${locationId}`), body)
      : this.http.post<LinenApiResponse<LinenLocation>>(this.url(hotelId, 'locations'), body);
  }

  saveParLevel(hotelId: string, request: SaveLinenParLevelRequest, parLevelId?: string | null) {
    const body = {
      ...request,
      status: request.status.trim() || 'Active',
      maximumStockQty: numberOrNull(request.maximumStockQty),
      reorderQty: numberOrNull(request.reorderQty),
    };
    return parLevelId
      ? this.http.put(this.url(hotelId, `par-levels/${parLevelId}`), body)
      : this.http.post(this.url(hotelId, 'par-levels'), body);
  }

  stockBalances(hotelId: string, query: LinenStockBalanceQuery = {}) {
    return this.http.get<LinenPagedResponse<LinenStockBalance>>(this.url(hotelId, 'stock-balances'), { params: toParams(query) });
  }

  stockLedger(hotelId: string, query: LinenStockLedgerQuery = {}) {
    return this.http.get<LinenPagedResponse<LinenStockLedger>>(this.url(hotelId, 'stock-ledger'), { params: toParams(query) });
  }

  saveStockAdjustment(hotelId: string, request: SaveLinenDocumentRequest) {
    return this.http.post<LinenApiResponse<LinenDocument>>(this.url(hotelId, 'stock-adjustments'), normalizeDocument(request));
  }

  postStockAdjustment(hotelId: string, adjustmentId: string, request: LinenDocumentActionRequest = {}) {
    return this.http.post<LinenApiResponse<LinenDocument>>(this.url(hotelId, `stock-adjustments/${adjustmentId}/post`), normalizeAction(request));
  }

  documents(hotelId: string, documentType: LinenDocumentType, query: LinenDocumentQuery = {}) {
    return this.http.get<LinenPagedResponse<LinenDocument>>(this.url(hotelId, documentType), { params: toParams(query) });
  }

  document(hotelId: string, documentType: LinenDocumentType, documentId: string) {
    return this.http.get<LinenDocument>(this.url(hotelId, `${documentType}/${documentId}`));
  }

  saveDocument(hotelId: string, documentType: LinenDocumentType, request: SaveLinenDocumentRequest) {
    return this.http.post<LinenApiResponse<LinenDocument>>(this.url(hotelId, documentType), normalizeDocument(request));
  }

  postDocument(hotelId: string, documentType: LinenDocumentType, documentId: string, request: LinenDocumentActionRequest = {}) {
    return this.http.post<LinenApiResponse<LinenDocument>>(this.url(hotelId, `${documentType}/${documentId}/post`), normalizeAction(request));
  }

  cancelDocument(hotelId: string, documentType: LinenDocumentType, documentId: string, request: LinenDocumentActionRequest = {}) {
    return this.http.post<LinenApiResponse<LinenDocument>>(this.url(hotelId, `${documentType}/${documentId}/cancel`), normalizeAction(request));
  }

  approveDamageLoss(hotelId: string, documentId: string, request: ApproveLinenDamageLossRequest) {
    return this.http.post<LinenApiResponse<LinenDocument>>(this.url(hotelId, `damage-loss/${documentId}/approve`), {
      approved: !!request.approved,
      remarks: clean(request.remarks),
    });
  }

  createDamageLossGuestCharge(hotelId: string, documentId: string, request: CreateLinenGuestChargeRequest = {}) {
    return this.http.post<LinenApiResponse<CreateLinenGuestChargeResponse>>(this.url(hotelId, `damage-loss/${documentId}/create-guest-charge`), {
      folioId: clean(request.folioId),
      description: clean(request.description),
    });
  }

  report(hotelId: string, reportType: string, query: LinenReportQuery = {}) {
    return this.http.get<LinenPagedResponse<LinenReportRow>>(this.url(hotelId, `reports/${reportType}`), { params: toParams(query) });
  }

  taskSummary(hotelId: string, taskId: string) {
    return this.http.get<LinenTaskSummary>(this.url(hotelId, `tasks/${taskId}/summary`));
  }

  private url(hotelId: string, path: string) {
    return `/api/v1/hotels/${hotelId}/housekeeping/linen/${path}`;
  }
}

function toParams(query: object) {
  let params = new HttpParams();
  Object.entries(query).forEach(([key, value]) => {
    if (typeof value === 'string' && value.trim()) params = params.set(key, value.trim());
    if (typeof value === 'number' && Number.isFinite(value)) params = params.set(key, String(value));
    if (typeof value === 'boolean') params = params.set(key, String(value));
  });
  return params;
}

function normalizeCategory(request: SaveLinenCategoryRequest): SaveLinenCategoryRequest {
  return {
    categoryCode: request.categoryCode.trim(),
    categoryName: request.categoryName.trim(),
    description: clean(request.description),
    status: request.status.trim() || 'Active',
  };
}

function normalizeItem(request: SaveLinenItemRequest): SaveLinenItemRequest {
  return {
    ...request,
    itemCode: request.itemCode.trim(),
    itemName: request.itemName.trim(),
    unitOfMeasure: request.unitOfMeasure.trim() || 'Piece',
    standardIssueQty: numberOrNull(request.standardIssueQty),
    replacementCost: numberOrZero(request.replacementCost),
    expectedLifeCycles: numberOrNull(request.expectedLifeCycles),
    status: request.status.trim() || 'Active',
  };
}

function normalizeLocation(request: SaveLinenLocationRequest): SaveLinenLocationRequest {
  return {
    ...request,
    locationCode: request.locationCode.trim(),
    locationName: request.locationName.trim(),
    locationType: request.locationType.trim() || 'MainStore',
    roomId: clean(request.roomId),
    vendorId: clean(request.vendorId),
    floorId: numberOrNull(request.floorId),
    status: request.status.trim() || 'Active',
  };
}

function normalizeDocument(request: SaveLinenDocumentRequest): SaveLinenDocumentRequest {
  return {
    ...request,
    roomId: clean(request.roomId),
    bookingId: clean(request.bookingId),
    sourceLocationId: clean(request.sourceLocationId),
    fromLocationId: clean(request.fromLocationId),
    toLocationId: clean(request.toLocationId),
    dirtyDestinationLocationId: clean(request.dirtyDestinationLocationId),
    cleanDestinationLocationId: clean(request.cleanDestinationLocationId),
    damagedDestinationLocationId: clean(request.damagedDestinationLocationId),
    lostDestinationLocationId: clean(request.lostDestinationLocationId),
    laundryProviderId: clean(request.laundryProviderId),
    laundryOutwardId: clean(request.laundryOutwardId),
    housekeepingTaskId: clean(request.housekeepingTaskId),
    guestFolioId: clean(request.guestFolioId),
    challanNumber: clean(request.challanNumber),
    vendorInvoiceNumber: clean(request.vendorInvoiceNumber),
    remarks: clean(request.remarks),
    cleaningChargeAmount: numberOrZero(request.cleaningChargeAmount),
    lines: request.lines.map(line => ({
      ...line,
      sourceLineId: clean(line.sourceLineId),
      quantity: numberOrZero(line.quantity),
      dirtyQuantity: numberOrNull(line.dirtyQuantity),
      sentQuantity: numberOrNull(line.sentQuantity),
      receivedCleanQuantity: numberOrZero(line.receivedCleanQuantity),
      damagedQuantity: numberOrZero(line.damagedQuantity),
      lostQuantity: numberOrZero(line.lostQuantity),
      rejectedQuantity: numberOrZero(line.rejectedQuantity),
      replacementCost: numberOrZero(line.replacementCost),
      recoveryAmount: numberOrZero(line.recoveryAmount),
      conditionStatus: clean(line.conditionStatus),
      direction: clean(line.direction),
      reason: clean(line.reason),
      remarks: clean(line.remarks),
    })),
  };
}

function normalizeAction(request: LinenDocumentActionRequest): LinenDocumentActionRequest {
  return {
    businessDate: clean(request.businessDate),
    remarks: clean(request.remarks),
  };
}

function clean(value: string | null | undefined) {
  return value?.trim() || null;
}

function numberOrNull(value: number | null | undefined) {
  return typeof value === 'number' && Number.isFinite(value) ? value : null;
}

function numberOrZero(value: number | null | undefined) {
  return typeof value === 'number' && Number.isFinite(value) ? value : 0;
}
