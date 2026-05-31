import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import type {
  CustomerBookingDetail,
  CustomerCancellationQuote,
  CustomerDocument,
  CustomerIdProofUploadResponse,
  CustomerNotification,
  CustomerPaymentSession,
  CustomerReview,
} from '../../core/models/customer-api.model';
import type { CustomerBookingSummary } from '../../core/models/customer-booking.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { CustomerDocumentService } from '../../core/services/customer-document.service';
import { CustomerMobileService } from '../../core/services/customer-mobile.service';
import { BookingDetailComponent } from './booking-detail.component';

describe('BookingDetailComponent', () => {
  afterEach(() => {
    delete (window as typeof window & { Razorpay?: unknown }).Razorpay;
    document.querySelectorAll('script[data-razorpay-checkout="true"]').forEach(script => script.remove());
  });

  it('creates a backend payment session when the customer retries payment', async () => {
    const createPaymentSession = vi.fn(() => of(paymentSession()));
    const { fixture, router } = await setup({
      booking: pendingBooking(),
      customerApi: { createPaymentSession },
    });
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    clickButton(fixture, 'Retry payment');
    await fixture.whenStable();
    await new Promise(resolve => setTimeout(resolve, 0));

    expect(createPaymentSession).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      paymentPurpose: 'BookingPayment',
      gatewayProviderCode: 'RAZORPAY',
    }));
    expect(navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'pending' },
    });
    expect(fixture.nativeElement.textContent).toContain('Confirmation still depends on gateway verification');
  });

  it('shows expired-hold messaging instead of retry action', async () => {
    const { fixture } = await setup({
      booking: {
        ...pendingBooking(),
        status: 'Expired',
        paymentSessionStatus: 'Expired',
        holdExpiresOnUtc: '2026-05-22T10:00:00Z',
      },
    });

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('This payment hold has expired');
    expect(text).not.toContain('Retry payment');
  });

  it('surfaces retry-session creation errors without confirming payment', async () => {
    const createPaymentSession = vi.fn(() => throwError(() => new Error('gateway unavailable')));
    const { fixture, router } = await setup({
      booking: pendingBooking(),
      customerApi: { createPaymentSession },
    });
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    clickButton(fixture, 'Retry payment');
    await fixture.whenStable();
    fixture.detectChanges();

    expect(navigate).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('We could not create a new payment session');
  });

  it('opens retry checkout and maps gateway callbacks to confirmation states', async () => {
    const gateway = installRazorpayMock();
    const createPaymentSession = vi.fn(() => of({
      ...paymentSession(),
      checkoutOptions: {
        key: 'rzp_test_public',
        orderId: 'order_123',
        name: 'Atithi Suite',
        description: 'Booking ATS-100001',
        amountInSubUnits: 236000,
        currencyCode: 'INR',
        prefill: { email: 'raj@example.com', contact: '+919876543210' },
      },
    }));
    const { fixture, router } = await setup({
      booking: pendingBooking(),
      customerApi: { createPaymentSession },
    });
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    clickButton(fixture, 'Retry payment');
    await settle(fixture);

    expect(gateway.Razorpay).toHaveBeenCalledOnce();
    expect(gateway.options.amount).toBe(236000);
    expect(gateway.options.order_id).toBe('order_123');
    expect(gateway.widget.open).toHaveBeenCalledOnce();
    expect(navigate).not.toHaveBeenCalled();

    gateway.options.handler();
    await Promise.resolve();
    expect(navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'verifying' },
    });

    gateway.options.modal.ondismiss();
    await Promise.resolve();
    expect(navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'pending' },
    });

    gateway.triggerFailed();
    await Promise.resolve();
    expect(navigate).toHaveBeenCalledWith(['/bookings/confirmation', 'booking-1'], {
      queryParams: { paymentSessionId: 'session-1', payment: 'failed' },
    });
  });

  it('renders server payment amounts and refreshes status from the backend', async () => {
    const getPaymentStatus = vi.fn(() => of({
      bookingId: 'booking-1',
      bookingStatus: 'Confirmed',
      paymentStatus: 'Paid',
      paymentSessionId: 'session-1',
      paymentSessionStatus: 'Paid',
    }));
    const { fixture } = await setup({
      booking: {
        ...pendingBooking(),
        baseAmount: 4321,
        gstAmount: 555,
        totalAmount: 9876,
      },
      customerApi: { getPaymentStatus },
    });

    expect(fixture.nativeElement.textContent).toContain('9,876');

    clickButton(fixture, 'Refresh status');
    await settle(fixture);

    const text = fixture.nativeElement.textContent as string;
    expect(getPaymentStatus).toHaveBeenCalledWith('booking-1');
    expect(text).toContain('Confirmed');
    expect(text).toContain('Paid');
    expect(text).not.toContain('Retry payment');
  });

  it('renders document actions and related booking notifications', async () => {
    const documents = [
      documentAction({ documentType: 'Voucher', displayName: 'Booking voucher', downloadUrl: '/api/v1/customer/bookings/booking-1/voucher' }),
      documentAction({ documentId: 'invoice-1', documentType: 'Invoice', displayName: 'Invoice INV-1001', downloadUrl: '/api/v1/customer/invoices/invoice-1/download' }),
    ];
    const notifications = [
      notification({ notificationId: 'notification-1', title: 'Payment received', body: 'Your payment was verified.', relatedEntityId: 'booking-1' }),
      notification({ notificationId: 'notification-2', title: 'Other booking', relatedEntityId: 'booking-2' }),
    ];

    const { fixture } = await setup({
      booking: pendingBooking(),
      documents,
      notifications,
    });

    const text = fixture.nativeElement.textContent as string;
    const links = Array.from(fixture.nativeElement.querySelectorAll('a')) as HTMLAnchorElement[];
    expect(text).toContain('Booking voucher');
    expect(text).toContain('Invoice INV-1001');
    expect(text).toContain('Payment received');
    expect(text).not.toContain('Other booking');
    expect(links.some(link => link.href.endsWith('/api/v1/customer/invoices/invoice-1/download'))).toBe(true);
  });

  it('validates, uploads, and deletes private ID proof documents', async () => {
    const uploadIdProof = vi.fn(() => of(idProofUploadResponse()));
    const deleteDocument = vi.fn(() => of(undefined));
    const { fixture } = await setup({
      booking: pendingBooking(),
      customerDocuments: { uploadIdProof, deleteDocument },
    });

    fixture.componentInstance.idProofDocumentNumber.set('A1234567894321');
    fixture.componentInstance.idProofFile.set(new File(['%PDF-test'], 'guest.pdf', { type: 'application/pdf' }));
    clickButton(fixture, 'Upload ID proof');
    await settle(fixture);

    expect(uploadIdProof).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      documentTypeId: 1,
      documentNumber: 'A1234567894321',
    }));
    expect(fixture.nativeElement.textContent).toContain('pending verification');
    expect(fixture.nativeElement.textContent).toContain('Passport ending 4321');

    clickButton(fixture, 'Delete');
    await settle(fixture);

    expect(deleteDocument).toHaveBeenCalledWith('booking-1', 'document-upload-1');
  });

  it('surfaces document upload validation errors before calling the API', async () => {
    const uploadIdProof = vi.fn(() => of(idProofUploadResponse()));
    const { fixture } = await setup({
      booking: pendingBooking(),
      customerDocuments: { uploadIdProof },
    });

    clickButton(fixture, 'Upload ID proof');
    await settle(fixture);

    expect(uploadIdProof).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Document number is required.');

    fixture.componentInstance.idProofDocumentNumber.set('A123');
    fixture.componentInstance.idProofFile.set(new File(['bad'], 'guest.exe', { type: 'application/x-msdownload' }));
    clickButton(fixture, 'Upload ID proof');
    await settle(fixture);

    expect(uploadIdProof).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Only PDF, JPEG, and PNG files are supported.');
  });

  it('submits a post-stay review and shows pending moderation', async () => {
    const submitReview = vi.fn(() => of(customerReview()));
    const { fixture } = await setup({
      booking: postStayBooking(),
      customerApi: { submitReview },
    });

    fixture.componentInstance.reviewRating.set(5);
    fixture.componentInstance.reviewTitle.set('Warm stay');
    fixture.componentInstance.reviewComment.set('Clean room and quick service.');
    clickButton(fixture, 'Submit review');
    await settle(fixture);

    expect(submitReview).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      rating: 5,
      title: 'Warm stay',
      comment: 'Clean room and quick service.',
    }));
    expect(fixture.nativeElement.textContent).toContain('Review submitted for moderation.');
    expect(fixture.nativeElement.textContent).toContain('PendingModeration');
  });

  it('requests a cancellation quote and shows refund details without override controls', async () => {
    const quoteCancellation = vi.fn(() => of(cancellationQuote()));
    const { fixture } = await setup({
      booking: confirmedBooking(),
      customerApi: { quoteCancellation },
    });

    clickButton(fixture, 'Cancel booking');
    writeTextarea(fixture, '#cancellation-reason', 'Travel dates changed');
    clickButton(fixture, 'Get cancellation quote');
    await settle(fixture);

    const text = fixture.nativeElement.textContent as string;
    expect(quoteCancellation).toHaveBeenCalledWith('booking-1', { cancellationReason: 'Travel dates changed' });
    expect(text).toContain('Refund due');
    expect(text).toContain('1,750');
    expect(text.toLowerCase()).not.toContain('override');
  });

  it('surfaces cancellation policy denial from the backend quote', async () => {
    const quoteCancellation = vi.fn(() => of({
      ...cancellationQuote(),
      cancellationAllowed: false,
      denialReason: 'Booking status does not allow cancellation.',
      refundDueAmount: 0,
    }));
    const { fixture } = await setup({
      booking: confirmedBooking(),
      customerApi: { quoteCancellation },
    });

    clickButton(fixture, 'Cancel booking');
    writeTextarea(fixture, '#cancellation-reason', 'Travel dates changed');
    clickButton(fixture, 'Get cancellation quote');
    await settle(fixture);

    expect(fixture.nativeElement.textContent).toContain('Booking status does not allow cancellation.');
    expect(fixture.nativeElement.textContent).not.toContain('Confirm cancellation');
  });

  it('confirms cancellation with quote row version and refreshes success state', async () => {
    const quoteCancellation = vi.fn(() => of(cancellationQuote()));
    const cancelled = {
      ...toApiDetail(confirmedBooking()),
      bookingStatus: 'Cancelled',
      paymentStatus: 'RefundDue',
      refundDueAmount: 1750,
      rowVersion: 'row-version-2',
    };
    const cancelBooking = vi.fn(() => of(cancelled));
    const { fixture } = await setup({
      booking: confirmedBooking(),
      customerApi: { quoteCancellation, cancelBooking },
    });

    clickButton(fixture, 'Cancel booking');
    writeTextarea(fixture, '#cancellation-reason', 'Travel dates changed');
    writeTextarea(fixture, '#cancellation-remarks', 'Refund to original mode');
    clickButton(fixture, 'Get cancellation quote');
    await settle(fixture);
    clickButton(fixture, 'Confirm cancellation');
    await settle(fixture);

    expect(cancelBooking).toHaveBeenCalledWith('booking-1', expect.objectContaining({
      rowVersion: 'quote-row-version',
      cancellationReason: 'Travel dates changed',
      cancellationRemarks: 'Refund to original mode',
    }));
    expect(fixture.nativeElement.textContent).toContain('Booking cancelled.');
    expect(fixture.nativeElement.textContent).toContain('Cancelled');
  });

  it('surfaces cancellation unauthorized and confirm errors', async () => {
    const unauthorized = await setup({
      booking: confirmedBooking(),
      customerApi: { quoteCancellation: vi.fn(() => throwError(() => ({ status: 403 }))) },
    });

    clickButton(unauthorized.fixture, 'Cancel booking');
    writeTextarea(unauthorized.fixture, '#cancellation-reason', 'Travel dates changed');
    clickButton(unauthorized.fixture, 'Get cancellation quote');
    await settle(unauthorized.fixture);

    expect(unauthorized.fixture.nativeElement.textContent).toContain('Sign in with your customer account');

    const confirmError = await setup({
      booking: confirmedBooking(),
      customerApi: {
        quoteCancellation: vi.fn(() => of(cancellationQuote())),
        cancelBooking: vi.fn(() => throwError(() => new Error('offline'))),
      },
    });

    clickButton(confirmError.fixture, 'Cancel booking');
    writeTextarea(confirmError.fixture, '#cancellation-reason', 'Travel dates changed');
    clickButton(confirmError.fixture, 'Get cancellation quote');
    await settle(confirmError.fixture);
    clickButton(confirmError.fixture, 'Confirm cancellation');
    await settle(confirmError.fixture);

    expect(confirmError.fixture.nativeElement.textContent).toContain('We could not cancel this booking');
  });

  it('shows owner-only not-found and unauthorized states', async () => {
    const notFound = await setup({ booking: null, bookingError: { status: 404 } });
    expect(notFound.fixture.nativeElement.textContent).toContain('Booking not found');

    const unauthorized = await setup({ booking: null, bookingError: { status: 403 } });
    expect(unauthorized.fixture.nativeElement.textContent).toContain('Sign in with your customer account');
  });

  it('keeps booking detail actions present across desktop, tablet, and mobile widths', async () => {
    const { fixture } = await setup({ booking: confirmedBooking() });

    verifyResponsiveSurface(fixture, ['Documents', 'Payment summary', 'Cancel booking']);
  });
});

async function setup(options: {
  booking: CustomerBookingSummary | null;
  bookingError?: unknown;
  documents?: CustomerDocument[];
  notifications?: CustomerNotification[];
  customerApi?: Partial<CustomerBookingApiService>;
  customerDocuments?: Partial<CustomerDocumentService>;
}): Promise<{ fixture: ComponentFixture<BookingDetailComponent>; router: Router }> {
  TestBed.resetTestingModule();
  const apiDetail = options.booking ? toApiDetail(options.booking) : null;
  await TestBed.configureTestingModule({
    imports: [BookingDetailComponent],
    providers: [
      provideRouter([]),
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: {
            paramMap: convertToParamMap({ bookingId: options.booking?.bookingId ?? 'missing' }),
          },
        },
      },
      {
        provide: CustomerBookingApiService,
        useValue: {
          getBooking: vi.fn(() => options.bookingError
            ? throwError(() => options.bookingError)
            : of(apiDetail)),
          createPaymentSession: vi.fn(() => of(paymentSession())),
          getPaymentStatus: vi.fn(() => of({
            bookingId: options.booking?.bookingId ?? 'missing',
            bookingStatus: options.booking?.status ?? 'PendingPayment',
            paymentStatus: options.booking?.paymentStatus ?? 'Pending',
            paymentSessionStatus: options.booking?.paymentSessionStatus ?? null,
            holdExpiresOnUtc: options.booking?.holdExpiresOnUtc ?? null,
          })),
          quoteCancellation: vi.fn(() => of(cancellationQuote())),
          cancelBooking: vi.fn(() => of(apiDetail ? { ...apiDetail, bookingStatus: 'Cancelled' } : null)),
          getReview: vi.fn(() => throwError(() => ({ status: 404 }))),
          submitReview: vi.fn(() => of(customerReview())),
          ...options.customerApi,
        },
      },
      {
        provide: CustomerDocumentService,
        useValue: {
          documents: vi.fn(() => of(options.documents ?? apiDetail?.documents ?? [])),
          uploadIdProof: vi.fn(() => of(idProofUploadResponse())),
          deleteDocument: vi.fn(() => of(undefined)),
          ...options.customerDocuments,
        },
      },
      {
        provide: CustomerMobileService,
        useValue: {
          notifications: vi.fn(() => of({
            items: options.notifications ?? [],
            totalCount: options.notifications?.length ?? 0,
            page: 1,
            pageSize: 5,
          })),
        },
      },
    ],
  }).compileComponents();

  const router = TestBed.inject(Router);
  const fixture = TestBed.createComponent(BookingDetailComponent);
  fixture.detectChanges();
  return { fixture, router };
}

async function settle(fixture: ComponentFixture<BookingDetailComponent>) {
  await fixture.whenStable();
  await new Promise(resolve => setTimeout(resolve, 0));
  fixture.detectChanges();
}

function clickButton(fixture: ComponentFixture<BookingDetailComponent>, label: string) {
  const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
  const button = buttons.find(item => item.textContent?.includes(label));
  expect(button).toBeTruthy();
  button!.click();
  fixture.detectChanges();
}

function writeTextarea(fixture: ComponentFixture<BookingDetailComponent>, selector: string, value: string) {
  const textarea = fixture.nativeElement.querySelector(selector) as HTMLTextAreaElement | null;
  expect(textarea).toBeTruthy();
  textarea!.value = value;
  textarea!.dispatchEvent(new Event('input'));
  fixture.detectChanges();
}

function pendingBooking(): CustomerBookingSummary {
  return {
    bookingId: 'booking-1',
    bookingReference: 'ATS-100001',
    hotelId: 'hotel-1',
    roomTypeId: 'room-1',
    hotelName: 'Atithi Grand Pune',
    roomTypeName: 'Deluxe Room',
    checkIn: '2026-06-10',
    checkOut: '2026-06-12',
    totalNights: 2,
    baseAmount: 2000,
    gstRate: 0.18,
    gstAmount: 360,
    totalAmount: 2360,
    status: 'PendingPayment',
    paymentStatus: 'Pending',
    paymentSessionStatus: 'Failed',
    holdExpiresOnUtc: '2099-06-01T10:15:00Z',
    createdAt: '2026-05-23',
    hotelImageUrl: 'hotel.jpg',
    location: 'Pune',
    guestName: 'Raj Patel',
    guestEmail: 'raj@example.com',
    guestPhone: '+919876543210',
    guests: 2,
    rooms: 1,
    paymentMethod: 'Online payment',
    cancellationPolicy: 'Free cancellation until 24 hours before arrival.',
  };
}

function confirmedBooking(): CustomerBookingSummary {
  return {
    ...pendingBooking(),
    status: 'Confirmed',
    paymentStatus: 'Paid',
    paymentSessionStatus: 'Paid',
    holdExpiresOnUtc: undefined,
    paymentMethod: 'Online payment',
  };
}

function postStayBooking(): CustomerBookingSummary {
  return {
    ...confirmedBooking(),
    checkIn: '2026-04-28',
    checkOut: '2026-05-01',
  };
}

function toApiDetail(booking: CustomerBookingSummary): CustomerBookingDetail {
  const status = booking.status === 'PendingPayment' ? 'PendingPayment' : booking.status;
  return {
    bookingId: booking.bookingId,
    bookingNumber: booking.bookingReference,
    hotelId: booking.hotelId,
    hotelName: booking.hotelName,
    roomTypeId: booking.roomTypeId,
    roomTypeName: booking.roomTypeName,
    checkInDate: booking.checkIn,
    checkoutDate: booking.checkOut,
    nights: booking.totalNights,
    rooms: booking.rooms,
    guests: booking.guests,
    bookingStatus: status,
    paymentStatus: booking.paymentStatus ?? 'Pending',
    currencyCode: 'INR',
    grandTotalAmount: booking.totalAmount,
    paidAmount: booking.paymentStatus === 'Paid' ? booking.totalAmount : 0,
    balanceAmount: booking.paymentStatus === 'Paid' ? 0 : booking.totalAmount,
    refundDueAmount: 0,
    heroImageUrl: booking.hotelImageUrl,
    actions: [
      { action: 'Cancel', allowed: booking.status === 'Confirmed' },
      { action: 'Pay', allowed: booking.status === 'PendingPayment' },
    ],
    guestName: booking.guestName,
    guestEmail: booking.guestEmail,
    guestMobileNumber: booking.guestPhone,
    specialRequests: null,
    rowVersion: 'row-version-1',
    roomLines: [
      {
        roomTypeId: booking.roomTypeId,
        roomTypeName: booking.roomTypeName,
        ratePlanId: 'rate-1',
        ratePlanName: 'Flexible',
        rooms: booking.rooms,
        adults: booking.guests,
        children: 0,
        lineTotalAmount: booking.totalAmount,
      },
    ],
    payments: [
      {
        paymentId: 'payment-1',
        receiptNumber: 'RCT-1001',
        paymentType: 'BookingPayment',
        paymentMode: 'Razorpay',
        amount: booking.paymentStatus === 'Paid' ? booking.totalAmount : 0,
        currencyCode: 'INR',
        paymentStatus: booking.paymentStatus ?? 'Pending',
        paidOnUtc: null,
        maskedTransactionReference: '********7890',
      },
    ],
    documents: [documentAction({ documentType: 'Voucher', displayName: 'Booking voucher' })],
  };
}

function documentAction(overrides: Partial<CustomerDocument> = {}): CustomerDocument {
  return {
    documentId: null,
    bookingId: 'booking-1',
    documentType: 'Voucher',
    displayName: 'Booking voucher',
    status: 'Available',
    downloadUrl: '/api/v1/customer/bookings/booking-1/voucher',
    uploadedOnUtc: null,
    ...overrides,
  };
}

function notification(overrides: Partial<CustomerNotification> = {}): CustomerNotification {
  return {
    notificationId: 'notification-1',
    eventCode: 'BOOKING_CONFIRMED',
    title: 'Booking confirmed',
    body: 'Your booking is confirmed.',
    channel: 'InApp',
    isRead: false,
    createdOnUtc: '2026-05-30T10:00:00Z',
    readOnUtc: null,
    relatedEntityType: 'Booking',
    relatedEntityId: 'booking-1',
    ...overrides,
  };
}

function idProofUploadResponse(overrides: Partial<CustomerIdProofUploadResponse> = {}): CustomerIdProofUploadResponse {
  return {
    documentId: 'document-upload-1',
    bookingId: 'booking-1',
    documentType: 'Passport',
    displayName: 'Passport ending 4321',
    status: 'PendingVerification',
    uploadedOnUtc: '2026-05-30T10:00:00Z',
    ...overrides,
  };
}

function customerReview(overrides: Partial<CustomerReview> = {}): CustomerReview {
  return {
    reviewId: 'review-1',
    bookingId: 'booking-1',
    hotelId: 'hotel-1',
    rating: 5,
    title: 'Warm stay',
    comment: 'Clean room and quick service.',
    status: 'PendingModeration',
    submittedOnUtc: '2026-05-30T10:00:00Z',
    ...overrides,
  };
}

function cancellationQuote(overrides: Partial<CustomerCancellationQuote> = {}): CustomerCancellationQuote {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'ATS-100001',
    bookingStatus: 'Confirmed',
    paymentStatus: 'Paid',
    grandTotalAmount: 2360,
    paidAmount: 2360,
    cancellationCharge: 610,
    refundDueAmount: 1750,
    balanceToCollect: 0,
    cancellationAllowed: true,
    denialReason: null,
    rowVersion: 'quote-row-version',
    ...overrides,
  };
}

function paymentSession(): CustomerPaymentSession {
  return {
    paymentSessionId: 'session-1',
    bookingId: 'booking-1',
    bookingNumber: 'ATS-100001',
    provider: 'RAZORPAY',
    gatewayOrderId: 'order_123',
    amountDue: 2360,
    amountInSubUnits: 236000,
    currencyCode: 'INR',
    providerName: 'Razorpay',
    status: 'Created',
    expiresOnUtc: '2099-06-01T10:15:00Z',
  };
}

function installRazorpayMock() {
  let options!: {
    amount: number;
    order_id: string;
    handler: () => void;
    modal: { ondismiss: () => void };
  };
  let failedHandler: (() => void) | undefined;
  const widget = {
    open: vi.fn(),
    on: vi.fn((eventName: 'payment.failed', handler: () => void) => {
      if (eventName === 'payment.failed') {
        failedHandler = handler;
      }
    }),
  };
  const Razorpay = vi.fn(function (incoming) {
    options = incoming;
    return widget;
  });
  (window as typeof window & { Razorpay?: unknown }).Razorpay = Razorpay;

  return {
    Razorpay,
    widget,
    get options() {
      return options;
    },
    triggerFailed() {
      failedHandler?.();
    },
  };
}

function verifyResponsiveSurface(fixture: ComponentFixture<BookingDetailComponent>, snippets: string[]) {
  for (const width of [1280, 768, 390]) {
    Object.defineProperty(window, 'innerWidth', { configurable: true, value: width });
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    for (const snippet of snippets) {
      expect(host.textContent).toContain(snippet);
    }

    expect(host.querySelector('button, a, input, select, textarea')).toBeTruthy();
    expect(host.querySelector('[class*="grid"], [class*="flex"], [class*="max-w"]')).toBeTruthy();
  }
}
