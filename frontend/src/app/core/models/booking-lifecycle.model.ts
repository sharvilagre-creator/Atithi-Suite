export interface CancellationQuoteRequest {
  cancellationReason: string;
  cancelledOnUtc?: string | null;
}

export interface CancelBookingRequest {
  rowVersion: string;
  cancellationReason: string;
  cancellationRemarks?: string | null;
}

export interface NoShowQuoteRequest {
  markedOnUtc?: string | null;
  remarks?: string | null;
}

export interface MarkNoShowRequest {
  rowVersion: string;
  noShowReason: string;
  noShowRemarks?: string | null;
}

export interface CancellationQuoteResponse {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  checkInDate: string;
  checkoutDate: string;
  bookingStatus: string;
  paymentStatus: string;
  grandTotalAmount: number;
  paidAmount: number;
  cancellationCharge: number;
  refundDueAmount: number;
  balanceToCollect: number;
  inventoryWillBeReleased: boolean;
  policyId?: number | null;
  policyName: string;
  rowVersion: string;
  warnings: string[];
}

export interface NoShowQuoteResponse {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  checkInDate: string;
  checkoutDate: string;
  bookingStatus: string;
  paymentStatus: string;
  grandTotalAmount: number;
  paidAmount: number;
  noShowCharge: number;
  refundDueAmount: number;
  balanceToCollect: number;
  inventoryWillBeReleased: boolean;
  policyId?: number | null;
  policyName: string;
  rowVersion: string;
  warnings: string[];
}

export interface CancelBookingResponse {
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  paymentStatus: string;
  grandTotalAmount: number;
  paidAmount: number;
  cancellationCharge: number;
  refundDueAmount: number;
  balanceToCollect: number;
  inventoryReleased: boolean;
  cancelledOnUtc: string;
  statusHistoryId: string;
  snapshotId: string;
  rowVersion: string;
}

export interface MarkNoShowResponse {
  bookingId: string;
  bookingNumber: string;
  bookingStatus: string;
  paymentStatus: string;
  grandTotalAmount: number;
  paidAmount: number;
  noShowCharge: number;
  refundDueAmount: number;
  balanceToCollect: number;
  inventoryReleased: boolean;
  markedOnUtc: string;
  statusHistoryId: string;
  snapshotId: string;
  rowVersion: string;
}

export interface NoShowCandidatesResponse {
  hotelId: string;
  selectedDate: string;
  items: NoShowCandidate[];
}

export interface NoShowCandidate {
  bookingId: string;
  bookingNumber: string;
  guestName: string;
  mobileNumber?: string | null;
  checkInDate: string;
  checkoutDate: string;
  expectedArrivalTime?: string | null;
  paymentStatus: string;
  bookingStatus: string;
  paidAmount: number;
  balanceAmount: number;
  rowVersion: string;
}
