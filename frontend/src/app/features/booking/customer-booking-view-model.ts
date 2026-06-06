import type { BookingStatus } from '../../core/models/booking.model';
import type {
  CustomerBookingActionState,
  CustomerBookingDetail,
  CustomerBookingSummary as ApiCustomerBookingSummary,
  CustomerDocument,
  CustomerPaymentHistory,
} from '../../core/models/customer-api.model';
import type { CustomerBookingSummary as BookingCardSummary } from '../../core/models/customer-booking.model';

export interface CustomerBookingViewModel extends BookingCardSummary {
  balanceAmount: number;
  paidAmount: number;
  currencyCode: string;
  rowVersion?: string;
  actions: CustomerBookingActionState[];
  documents?: CustomerDocument[];
  payments?: CustomerPaymentHistory[];
}

export function toBookingViewModel(record: ApiCustomerBookingSummary | CustomerBookingDetail): CustomerBookingViewModel {
  const detail = record as Partial<CustomerBookingDetail>;
  const totalAmount = Number(record.grandTotalAmount ?? 0);
  const paidAmount = Number(record.paidAmount ?? 0);
  const balanceAmount = Number(record.balanceAmount ?? 0);

  return {
    bookingId: record.bookingId,
    bookingReference: record.bookingNumber,
    hotelId: record.hotelId,
    roomTypeId: record.roomTypeId ?? '',
    hotelName: record.hotelName,
    roomTypeName: record.roomTypeName,
    checkIn: record.checkInDate,
    checkOut: record.checkoutDate,
    totalNights: Number(record.nights ?? 0),
    baseAmount: totalAmount,
    gstRate: 0,
    gstAmount: 0,
    totalAmount,
    status: mapBookingStatus(record.bookingStatus),
    createdAt: record.checkInDate,
    hotelImageUrl: record.heroImageUrl ?? 'assets/images/hotel-placeholder.jpg',
    location: record.hotelName,
    guestName: detail.guestName ?? 'Guest',
    guestEmail: detail.guestEmail ?? '',
    guestPhone: detail.guestMobileNumber ?? '',
    guests: Number(record.guests ?? 0),
    rooms: Number(record.rooms ?? 0),
    paymentMethod: paymentMethodLabel(record.paymentStatus, balanceAmount),
    cancellationPolicy: cancellationLabel(record.actions),
    paymentStatus: record.paymentStatus,
    balanceAmount,
    paidAmount,
    currencyCode: record.currencyCode,
    rowVersion: detail.rowVersion,
    actions: record.actions ?? [],
    documents: detail.documents ?? [],
    payments: detail.payments ?? [],
  };
}

export function mapBookingStatus(status: string | null | undefined): BookingStatus {
  const normalized = (status ?? '').trim().toLowerCase();
  if (normalized === 'confirmed') return 'Confirmed';
  if (normalized === 'failed') return 'Failed';
  if (normalized === 'expired') return 'Expired';
  if (normalized === 'cancelled' || normalized === 'canceled') return 'Cancelled';
  if (normalized === 'hold') return 'Hold';
  if (normalized === 'pendingpayment' || normalized === 'pending payment') return 'PendingPayment';
  if (normalized === 'refunded') return 'Refunded';
  return 'Pending';
}

export function statusLabel(status: string | null | undefined): string {
  const mapped = status === 'All' ? 'All' : mapBookingStatus(status);
  if (mapped === 'PendingPayment') return 'Pending payment';
  return mapped;
}

export function isCustomerAuthError(error: unknown): boolean {
  const status = Number((error as { status?: number } | null)?.status ?? 0);
  return status === 401 || status === 403;
}

export function isNotFoundError(error: unknown): boolean {
  return Number((error as { status?: number } | null)?.status ?? 0) === 404;
}

function paymentMethodLabel(paymentStatus: string, balanceAmount: number): string {
  if (balanceAmount > 0) return 'Balance due';
  return paymentStatus || 'Paid';
}

function cancellationLabel(actions: CustomerBookingActionState[] | undefined): string {
  const cancelAction = actions?.find(action => action.action.toLowerCase() === 'cancel');
  if (!cancelAction) return '';
  return cancelAction.allowed ? 'Cancellation is available for this booking.' : cancelAction.reason ?? '';
}
