import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import type { CustomerCancellationQuote, CustomerDocument, CustomerNotification, CustomerPaymentHistory, CustomerPaymentSession, CustomerReview } from '../../core/models/customer-api.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { CustomerDocumentService } from '../../core/services/customer-document.service';
import { CustomerMobileService } from '../../core/services/customer-mobile.service';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import {
  isCustomerAuthError,
  isNotFoundError,
  mapBookingStatus,
  toBookingViewModel,
  type CustomerBookingViewModel,
} from './customer-booking-view-model';

@Component({
  selector: 'app-customer-booking-detail',
  standalone: true,
  imports: [DatePipe, RouterLink, InrCurrencyPipe],
  template: `
    <section class="bg-slate-50 py-8">
      <div class="mx-auto max-w-5xl px-4 sm:px-6 lg:px-8">
        <a routerLink="/bookings/my" class="text-sm font-bold text-teal-700 hover:text-teal-900">Back to my bookings</a>
        @if (loading()) {
          <div class="mt-6 h-96 animate-pulse rounded-3xl bg-slate-200"></div>
        } @else if (!booking()) {
          <div class="mt-6 rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
            <h1 class="text-3xl font-black text-slate-950">{{ detailError() || 'Booking not found' }}</h1>
          </div>
        } @else {
          <div class="mt-6 grid gap-6 lg:grid-cols-[1fr_320px]">
            <article class="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
              <img [src]="booking()!.hotelImageUrl" [alt]="booking()!.hotelName" class="h-72 w-full object-cover" />
              <div class="p-6">
                <p class="text-sm font-bold uppercase tracking-wide text-teal-700">{{ booking()!.bookingReference }}</p>
                <h1 class="mt-1 text-3xl font-black text-slate-950">{{ booking()!.hotelName }}</h1>
                <p class="mt-1 text-sm font-semibold text-slate-500">{{ booking()!.location }}</p>

                <div class="mt-6 grid gap-4 rounded-2xl bg-slate-50 p-5 sm:grid-cols-2">
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Room</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.roomTypeName }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Guest</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.guestName }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Check-in</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.checkIn | date:'dd MMM yyyy' }}</p>
                  </div>
                  <div>
                    <p class="text-xs font-bold uppercase text-slate-500">Check-out</p>
                    <p class="mt-1 font-black text-slate-950">{{ booking()!.checkOut | date:'dd MMM yyyy' }}</p>
                  </div>
                </div>

                <div class="mt-6 rounded-2xl border border-slate-200 p-5">
                  <h2 class="text-lg font-black text-slate-950">Cancellation policy</h2>
                  <p class="mt-2 text-sm leading-6 text-slate-600">{{ booking()!.cancellationPolicy }}</p>
                </div>

                <div class="mt-6 rounded-2xl border border-slate-200 p-5">
                  <h2 class="text-lg font-black text-slate-950">Documents</h2>
                  @if (documentsLoading()) {
                    <p class="mt-2 text-sm font-semibold text-slate-500">Loading documents...</p>
                  } @else {
                    <div class="mt-3 grid gap-3">
                      @for (document of documents(); track document.documentId || document.documentType) {
                        <div class="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-slate-50 p-3 text-sm">
                          <span>
                            <strong class="text-slate-950">{{ document.displayName }}</strong>
                            <span class="ml-2 font-semibold text-slate-500">{{ document.status }}</span>
                          </span>
                          @if (document.downloadUrl) {
                            <a [href]="document.downloadUrl" target="_blank" rel="noopener" class="font-bold text-teal-700 hover:text-teal-900">Download</a>
                          }
                          @if (canDeleteDocument(document)) {
                            <button
                              type="button"
                              (click)="deleteDocument(document)"
                              [disabled]="deletingDocumentId() === document.documentId"
                              class="rounded-lg border border-rose-200 px-3 py-2 text-xs font-bold text-rose-700 transition hover:bg-rose-50 disabled:cursor-wait disabled:opacity-60"
                            >
                              @if (deletingDocumentId() === document.documentId) { Deleting... } @else { Delete }
                            </button>
                          }
                        </div>
                      } @empty {
                        <p class="text-sm font-semibold text-slate-500">No documents are available yet.</p>
                      }
                    </div>
                  }
                  <div class="mt-4 rounded-xl border border-slate-200 p-4">
                    <h3 class="text-sm font-black text-slate-950">ID proof</h3>
                    <label class="mt-3 block text-xs font-bold uppercase text-slate-500" for="id-proof-number">Document number</label>
                    <input
                      id="id-proof-number"
                      [value]="idProofDocumentNumber()"
                      (input)="setIdProofDocumentNumber($event)"
                      class="mt-2 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 focus:border-teal-600 focus:outline-none"
                    />
                    <input
                      id="id-proof-file"
                      type="file"
                      accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png"
                      (change)="setIdProofFile($event)"
                      class="mt-3 w-full text-sm font-semibold text-slate-600 file:mr-3 file:rounded-lg file:border-0 file:bg-slate-100 file:px-3 file:py-2 file:text-sm file:font-bold file:text-slate-700"
                    />
                    <button
                      type="button"
                      (click)="uploadIdProof()"
                      [disabled]="uploadingDocument()"
                      class="mt-3 rounded-lg bg-teal-700 px-4 py-2 text-sm font-bold text-white transition hover:bg-teal-800 disabled:cursor-wait disabled:opacity-60"
                    >
                      @if (uploadingDocument()) { Uploading... } @else { Upload ID proof }
                    </button>
                    @if (documentUploadMessage()) {
                      <p class="mt-3 text-xs font-semibold text-teal-700">{{ documentUploadMessage() }}</p>
                    }
                    @if (documentUploadError()) {
                      <p class="mt-3 text-xs font-semibold text-rose-700">{{ documentUploadError() }}</p>
                    }
                  </div>
                  @if (documentsError()) {
                    <p class="mt-3 text-xs font-semibold text-rose-700">{{ documentsError() }}</p>
                  }
                </div>

                <div class="mt-6 rounded-2xl border border-slate-200 p-5">
                  <h2 class="text-lg font-black text-slate-950">Notifications</h2>
                  <div class="mt-3 grid gap-3">
                    @for (notification of notifications(); track notification.notificationId) {
                      <div class="rounded-xl bg-slate-50 p-3 text-sm">
                        <p class="font-black text-slate-950">{{ notification.title }}</p>
                        <p class="mt-1 text-slate-600">{{ notification.body }}</p>
                      </div>
                    } @empty {
                      <p class="text-sm font-semibold text-slate-500">No booking notifications yet.</p>
                    }
                  </div>
                  @if (notificationsError()) {
                    <p class="mt-3 text-xs font-semibold text-rose-700">{{ notificationsError() }}</p>
                  }
                </div>

                @if (canReview() || review()) {
                  <div class="mt-6 rounded-2xl border border-slate-200 p-5">
                    <h2 class="text-lg font-black text-slate-950">Review</h2>
                    @if (reviewLoading()) {
                      <p class="mt-2 text-sm font-semibold text-slate-500">Loading review...</p>
                    } @else if (review()) {
                      <div class="mt-3 rounded-xl bg-slate-50 p-3 text-sm">
                        <p class="font-black text-slate-950">{{ review()!.title || 'Your review' }}</p>
                        <p class="mt-1 font-semibold text-slate-600">{{ review()!.rating }} / 5</p>
                        @if (review()!.comment) {
                          <p class="mt-2 text-slate-600">{{ review()!.comment }}</p>
                        }
                        <p class="mt-2 text-xs font-bold uppercase text-teal-700">{{ review()!.status }}</p>
                      </div>
                    } @else {
                      <label class="mt-3 block text-xs font-bold uppercase text-slate-500" for="review-rating">Rating</label>
                      <select
                        id="review-rating"
                        [value]="reviewRating()"
                        (change)="setReviewRating($event)"
                        class="mt-2 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 focus:border-teal-600 focus:outline-none"
                      >
                        <option value="5">5</option>
                        <option value="4">4</option>
                        <option value="3">3</option>
                        <option value="2">2</option>
                        <option value="1">1</option>
                      </select>
                      <input
                        [value]="reviewTitle()"
                        (input)="setReviewTitle($event)"
                        class="mt-3 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 focus:border-teal-600 focus:outline-none"
                        placeholder="Title"
                      />
                      <textarea
                        rows="3"
                        [value]="reviewComment()"
                        (input)="setReviewComment($event)"
                        class="mt-3 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 focus:border-teal-600 focus:outline-none"
                        placeholder="Comment"
                      ></textarea>
                      <button
                        type="button"
                        (click)="submitReview()"
                        [disabled]="reviewSubmitting()"
                        class="mt-3 rounded-lg bg-teal-700 px-4 py-2 text-sm font-bold text-white transition hover:bg-teal-800 disabled:cursor-wait disabled:opacity-60"
                      >
                        @if (reviewSubmitting()) { Submitting... } @else { Submit review }
                      </button>
                    }
                    @if (reviewMessage()) {
                      <p class="mt-3 text-xs font-semibold text-teal-700">{{ reviewMessage() }}</p>
                    }
                    @if (reviewError()) {
                      <p class="mt-3 text-xs font-semibold text-rose-700">{{ reviewError() }}</p>
                    }
                  </div>
                }
              </div>
            </article>

            <aside class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm lg:self-start">
              <h2 class="text-xl font-black text-slate-950">Payment summary</h2>
              <div class="mt-4 grid gap-3 text-sm">
                <div class="flex justify-between">
                  <span class="text-slate-500">Base amount</span>
                  <span class="font-bold text-slate-900">{{ booking()!.baseAmount | inrCurrency }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Taxes</span>
                  <span class="font-bold text-slate-900">{{ booking()!.gstAmount | inrCurrency }}</span>
                </div>
                <div class="border-t border-slate-200 pt-3">
                  <div class="flex justify-between text-base font-black text-slate-950">
                    <span>Total</span>
                    <span>{{ booking()!.totalAmount | inrCurrency }}</span>
                  </div>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Booking status</span>
                  <span class="font-bold text-slate-900">{{ booking()!.status }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Payment status</span>
                  <span class="font-bold text-slate-900">{{ booking()!.paymentStatus || 'Pending' }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Paid</span>
                  <span class="font-bold text-slate-900">{{ booking()!.paidAmount | inrCurrency }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Balance due</span>
                  <span class="font-bold text-slate-900">{{ booking()!.balanceAmount | inrCurrency }}</span>
                </div>
              </div>
              <p class="mt-4 rounded-xl bg-slate-50 p-3 text-xs font-semibold text-slate-600">Paid by {{ booking()!.paymentMethod }}</p>
              @if (payments().length) {
                <div class="mt-5 rounded-xl border border-slate-200 p-4">
                  <h3 class="text-sm font-black text-slate-950">Payment history</h3>
                  <div class="mt-3 grid gap-2">
                    @for (payment of payments(); track payment.paymentId) {
                      <div class="text-xs font-semibold text-slate-600">
                        <span class="font-black text-slate-900">{{ payment.paymentStatus }}</span>
                        <span> - {{ payment.amount | inrCurrency }}</span>
                        @if (payment.maskedTransactionReference) {
                          <span> - {{ payment.maskedTransactionReference }}</span>
                        }
                      </div>
                    }
                  </div>
                </div>
              }
              <button
                type="button"
                (click)="refreshPaymentStatus()"
                [disabled]="refreshingStatus()"
                class="mt-4 w-full rounded-lg border border-slate-200 px-5 py-3 text-sm font-bold text-slate-700 transition hover:bg-slate-50 disabled:cursor-wait disabled:opacity-60"
              >
                @if (refreshingStatus()) { Refreshing status... } @else { Refresh status }
              </button>
              @if (refreshError()) {
                <p class="mt-3 text-xs font-semibold text-rose-700">{{ refreshError() }}</p>
              }
              @if (isHoldExpired()) {
                <div class="mt-5 rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm font-semibold text-rose-800">
                  This payment hold has expired. The room inventory was released, so please start a new booking.
                </div>
              } @else if (canRetryPayment()) {
                <div class="mt-5 rounded-xl border border-amber-200 bg-amber-50 p-4">
                  <p class="text-sm font-black text-amber-950">Payment is pending</p>
                  @if (booking()!.holdExpiresOnUtc) {
                    <p class="mt-1 text-xs font-semibold text-amber-800">
                      Hold expires {{ booking()!.holdExpiresOnUtc | date:'dd MMM yyyy, h:mm a' }}.
                    </p>
                  }
                  <button
                    type="button"
                    (click)="retryPayment()"
                    [disabled]="retrying()"
                    class="mt-4 w-full rounded-lg bg-teal-700 px-5 py-3 text-sm font-bold text-white transition hover:bg-teal-800 disabled:cursor-wait disabled:opacity-60"
                  >
                    @if (retrying()) { Creating secure session... } @else { Retry payment }
                  </button>
                  @if (retryMessage()) {
                    <p class="mt-3 text-xs font-semibold text-amber-800">{{ retryMessage() }}</p>
                  }
                  @if (retryError()) {
                    <p class="mt-3 text-xs font-semibold text-rose-700">{{ retryError() }}</p>
                  }
                </div>
              }
              @if (cancellationSuccess()) {
                <p class="mt-5 rounded-xl border border-teal-200 bg-teal-50 p-3 text-sm font-bold text-teal-800">{{ cancellationSuccess() }}</p>
              }
              @if (booking()!.status === 'Confirmed') {
                <div class="mt-5 rounded-xl border border-rose-200 p-4">
                  @if (!cancellationOpen()) {
                    <button type="button" (click)="openCancellation()" class="w-full rounded-lg border border-rose-200 px-5 py-3 text-sm font-bold text-rose-700 transition hover:bg-rose-50">
                      Cancel booking
                    </button>
                  } @else {
                    <h3 class="text-sm font-black text-slate-950">Cancellation quote</h3>
                    <label class="mt-4 block text-xs font-bold uppercase text-slate-500" for="cancellation-reason">Reason</label>
                    <textarea
                      id="cancellation-reason"
                      rows="3"
                      [value]="cancellationReason()"
                      (input)="setCancellationReason($event)"
                      class="mt-2 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 focus:border-teal-600 focus:outline-none"
                    ></textarea>
                    <label class="mt-3 block text-xs font-bold uppercase text-slate-500" for="cancellation-remarks">Remarks</label>
                    <textarea
                      id="cancellation-remarks"
                      rows="2"
                      [value]="cancellationRemarks()"
                      (input)="setCancellationRemarks($event)"
                      class="mt-2 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 focus:border-teal-600 focus:outline-none"
                    ></textarea>
                    @if (cancellationQuote()) {
                      @if (cancellationQuote()!.cancellationAllowed) {
                        <div class="mt-4 grid gap-2 rounded-lg bg-slate-50 p-3 text-sm">
                          <div class="flex justify-between">
                            <span class="text-slate-500">Cancellation charge</span>
                            <span class="font-bold text-slate-900">{{ cancellationQuote()!.cancellationCharge | inrCurrency }}</span>
                          </div>
                          <div class="flex justify-between">
                            <span class="text-slate-500">Refund due</span>
                            <span class="font-bold text-slate-900">{{ cancellationQuote()!.refundDueAmount | inrCurrency }}</span>
                          </div>
                          <div class="flex justify-between">
                            <span class="text-slate-500">Balance to collect</span>
                            <span class="font-bold text-slate-900">{{ cancellationQuote()!.balanceToCollect | inrCurrency }}</span>
                          </div>
                        </div>
                        <button
                          type="button"
                          (click)="confirmCancellation()"
                          [disabled]="confirmingCancellation()"
                          class="mt-4 w-full rounded-lg bg-rose-700 px-5 py-3 text-sm font-bold text-white transition hover:bg-rose-800 disabled:cursor-wait disabled:opacity-60"
                        >
                          @if (confirmingCancellation()) { Cancelling... } @else { Confirm cancellation }
                        </button>
                      } @else {
                        <p class="mt-4 rounded-lg bg-amber-50 p-3 text-sm font-semibold text-amber-900">{{ cancellationQuote()!.denialReason || 'This booking cannot be cancelled.' }}</p>
                      }
                    } @else {
                      <button
                        type="button"
                        (click)="requestCancellationQuote()"
                        [disabled]="quotingCancellation()"
                        class="mt-4 w-full rounded-lg bg-teal-700 px-5 py-3 text-sm font-bold text-white transition hover:bg-teal-800 disabled:cursor-wait disabled:opacity-60"
                      >
                        @if (quotingCancellation()) { Getting quote... } @else { Get cancellation quote }
                      </button>
                    }
                    @if (cancellationError()) {
                      <p class="mt-3 text-xs font-semibold text-rose-700">{{ cancellationError() }}</p>
                    }
                  }
                </div>
              }
            </aside>
          </div>
        }
      </div>
    </section>
  `,
})
export class BookingDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly customerApi = inject(CustomerBookingApiService);
  private readonly customerDocuments = inject(CustomerDocumentService);
  private readonly customerMobile = inject(CustomerMobileService);

  readonly booking = signal<CustomerBookingViewModel | null>(null);
  readonly loading = signal(true);
  readonly detailError = signal<string | null>(null);
  readonly documents = signal<CustomerDocument[]>([]);
  readonly payments = signal<CustomerPaymentHistory[]>([]);
  readonly notifications = signal<CustomerNotification[]>([]);
  readonly documentsLoading = signal(false);
  readonly documentsError = signal<string | null>(null);
  readonly notificationsError = signal<string | null>(null);
  readonly idProofDocumentNumber = signal('');
  readonly idProofFile = signal<File | null>(null);
  readonly uploadingDocument = signal(false);
  readonly documentUploadMessage = signal<string | null>(null);
  readonly documentUploadError = signal<string | null>(null);
  readonly deletingDocumentId = signal<string | null>(null);
  readonly review = signal<CustomerReview | null>(null);
  readonly reviewLoading = signal(false);
  readonly reviewRating = signal(5);
  readonly reviewTitle = signal('');
  readonly reviewComment = signal('');
  readonly reviewSubmitting = signal(false);
  readonly reviewMessage = signal<string | null>(null);
  readonly reviewError = signal<string | null>(null);
  readonly retrying = signal(false);
  readonly retryMessage = signal<string | null>(null);
  readonly retryError = signal<string | null>(null);
  readonly refreshingStatus = signal(false);
  readonly refreshError = signal<string | null>(null);
  readonly rowVersion = signal('');
  readonly cancellationOpen = signal(false);
  readonly cancellationReason = signal('');
  readonly cancellationRemarks = signal('');
  readonly cancellationQuote = signal<CustomerCancellationQuote | null>(null);
  readonly quotingCancellation = signal(false);
  readonly confirmingCancellation = signal(false);
  readonly cancellationError = signal<string | null>(null);
  readonly cancellationSuccess = signal<string | null>(null);

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('bookingId');
    if (!id) {
      this.loading.set(false);
      return;
    }
    this.customerApi.getBooking(id).subscribe({
      next: booking => {
        this.booking.set(toBookingViewModel(booking));
        this.documents.set(booking.documents ?? []);
        this.payments.set(booking.payments ?? []);
        this.rowVersion.set(booking.rowVersion);
        this.resetCancellationState();
        this.loading.set(false);
        this.loadDocumentActions(booking.bookingId);
        this.loadNotifications(booking.bookingId);
        this.loadReview(booking.bookingId);
      },
      error: error => {
        this.booking.set(null);
        this.loading.set(false);
        this.detailError.set(isCustomerAuthError(error)
          ? 'Sign in with your customer account to view this booking.'
          : isNotFoundError(error)
            ? 'Booking not found'
            : 'We could not load this booking. Please try again.');
      },
    });
  }

  openCancellation() {
    this.cancellationOpen.set(true);
    this.cancellationError.set(null);
    this.cancellationSuccess.set(null);
  }

  setCancellationReason(event: Event) {
    this.cancellationReason.set(this.inputValue(event));
    this.cancellationQuote.set(null);
    this.cancellationError.set(null);
  }

  setCancellationRemarks(event: Event) {
    this.cancellationRemarks.set(this.inputValue(event));
  }

  requestCancellationQuote() {
    const booking = this.booking();
    if (!booking) return;
    const reason = this.cancellationReason().trim();
    if (!reason) {
      this.cancellationError.set('Cancellation reason is required.');
      return;
    }

    this.quotingCancellation.set(true);
    this.cancellationError.set(null);
    this.customerApi.quoteCancellation(booking.bookingId, {
      cancellationReason: reason,
    }).subscribe({
      next: quote => {
        this.cancellationQuote.set(quote);
        this.quotingCancellation.set(false);
        this.rowVersion.set(quote.rowVersion || this.rowVersion());
        if (!quote.cancellationAllowed) {
          this.cancellationError.set(quote.denialReason ?? 'This booking cannot be cancelled.');
        }
      },
      error: error => {
        this.quotingCancellation.set(false);
        this.cancellationError.set(this.cancellationMessage(error, 'We could not get a cancellation quote. Please try again.'));
      },
    });
  }

  confirmCancellation() {
    const booking = this.booking();
    const quote = this.cancellationQuote();
    if (!booking || !quote || !quote.cancellationAllowed) return;
    const reason = this.cancellationReason().trim();
    if (!reason) {
      this.cancellationError.set('Cancellation reason is required.');
      return;
    }

    this.confirmingCancellation.set(true);
    this.cancellationError.set(null);
    this.customerApi.cancelBooking(booking.bookingId, {
      rowVersion: quote.rowVersion || this.rowVersion(),
      cancellationReason: reason,
      cancellationRemarks: this.cancellationRemarks().trim() || null,
      idempotencyKey: `cancel-${booking.bookingId}-${Date.now()}`,
    }).subscribe({
      next: updated => {
        this.booking.set(toBookingViewModel(updated));
        this.documents.set(updated.documents ?? this.documents());
        this.payments.set(updated.payments ?? this.payments());
        this.rowVersion.set(updated.rowVersion);
        this.confirmingCancellation.set(false);
        this.cancellationSuccess.set('Booking cancelled.');
        this.resetCancellationState(false);
      },
      error: error => {
        this.confirmingCancellation.set(false);
        this.cancellationError.set(this.cancellationMessage(error, 'We could not cancel this booking. Please try again.'));
      },
    });
  }

  setIdProofDocumentNumber(event: Event) {
    this.idProofDocumentNumber.set(this.inputValue(event));
    this.documentUploadError.set(null);
  }

  setIdProofFile(event: Event) {
    const input = event.target as HTMLInputElement | null;
    this.idProofFile.set(input?.files?.[0] ?? null);
    this.documentUploadError.set(null);
  }

  uploadIdProof() {
    const booking = this.booking();
    const file = this.idProofFile();
    const documentNumber = this.idProofDocumentNumber().trim();
    if (!booking) return;
    if (!documentNumber) {
      this.documentUploadError.set('Document number is required.');
      return;
    }
    if (!file) {
      this.documentUploadError.set('File is required.');
      return;
    }
    if (!['application/pdf', 'image/jpeg', 'image/png'].includes(file.type) || !/\.(pdf|jpe?g|png)$/i.test(file.name)) {
      this.documentUploadError.set('Only PDF, JPEG, and PNG files are supported.');
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      this.documentUploadError.set('File size must be 5 MB or less.');
      return;
    }

    this.uploadingDocument.set(true);
    this.documentUploadError.set(null);
    this.documentUploadMessage.set(null);
    this.customerDocuments.uploadIdProof(booking.bookingId, {
      documentTypeId: 1,
      documentNumber,
      file,
    }).subscribe({
      next: response => {
        this.uploadingDocument.set(false);
        this.documentUploadMessage.set('ID proof uploaded for pending verification.');
        this.documents.set([
          ...this.documents().filter(document => document.documentId !== response.documentId),
          {
            documentId: response.documentId,
            bookingId: response.bookingId,
            documentType: response.documentType,
            displayName: response.displayName,
            status: response.status,
            downloadUrl: null,
            uploadedOnUtc: response.uploadedOnUtc,
          },
        ]);
        this.idProofDocumentNumber.set('');
        this.idProofFile.set(null);
      },
      error: error => {
        this.uploadingDocument.set(false);
        this.documentUploadError.set(this.documentMessage(error, 'We could not upload this document. Please try again.'));
      },
    });
  }

  canDeleteDocument(document: CustomerDocument) {
    const type = document.documentType.toLowerCase();
    return !!document.documentId &&
      (type.includes('id') || type.includes('proof') || type.includes('passport')) &&
      document.status.toLowerCase() !== 'verified';
  }

  deleteDocument(document: CustomerDocument) {
    const booking = this.booking();
    if (!booking || !document.documentId) return;

    this.deletingDocumentId.set(document.documentId);
    this.documentsError.set(null);
    this.customerDocuments.deleteDocument(booking.bookingId, document.documentId).subscribe({
      next: () => {
        this.documents.set(this.documents().filter(item => item.documentId !== document.documentId));
        this.deletingDocumentId.set(null);
      },
      error: error => {
        this.deletingDocumentId.set(null);
        this.documentsError.set(this.documentMessage(error, 'Document could not be deleted.'));
      },
    });
  }

  canReview() {
    const booking = this.booking();
    if (!booking) return false;
    return new Date(booking.checkOut).getTime() < Date.now();
  }

  setReviewRating(event: Event) {
    this.reviewRating.set(Number(this.inputValue(event)) || 5);
  }

  setReviewTitle(event: Event) {
    this.reviewTitle.set(this.inputValue(event));
  }

  setReviewComment(event: Event) {
    this.reviewComment.set(this.inputValue(event));
  }

  submitReview() {
    const booking = this.booking();
    if (!booking || !this.canReview()) return;

    this.reviewSubmitting.set(true);
    this.reviewError.set(null);
    this.reviewMessage.set(null);
    this.customerApi.submitReview(booking.bookingId, {
      rating: this.reviewRating(),
      title: this.reviewTitle().trim() || null,
      comment: this.reviewComment().trim() || null,
      idempotencyKey: `review-${booking.bookingId}-${Date.now()}`,
    }).subscribe({
      next: review => {
        this.review.set(review);
        this.reviewSubmitting.set(false);
        this.reviewMessage.set('Review submitted for moderation.');
      },
      error: error => {
        this.reviewSubmitting.set(false);
        this.reviewError.set(this.documentMessage(error, 'We could not submit this review. Please try again.'));
      },
    });
  }

  canRetryPayment() {
    const booking = this.booking();
    if (!booking || this.isHoldExpired()) return false;

    const status = booking.status;
    const paymentStatus = booking.paymentStatus;
    const method = booking.paymentMethod?.toLowerCase() ?? '';
    if (status === 'Confirmed' || paymentStatus === 'Paid' || status === 'Cancelled') {
      return false;
    }

    return (
      method.includes('online') ||
      method.includes('gateway') ||
      status === 'Hold' ||
      status === 'PendingPayment' ||
      status === 'Failed' ||
      paymentStatus === 'Pending' ||
      paymentStatus === 'Failed' ||
      paymentStatus === 'Unpaid'
    );
  }

  refreshPaymentStatus() {
    const booking = this.booking();
    if (!booking) return;

    this.refreshingStatus.set(true);
    this.refreshError.set(null);
    this.customerApi.getPaymentStatus(booking.bookingId).subscribe({
      next: status => {
        this.booking.set({
          ...booking,
          status: mapBookingStatus(status.bookingStatus),
          paymentStatus: status.paymentStatus,
          paymentSessionStatus: status.paymentSessionStatus ?? booking.paymentSessionStatus,
          holdExpiresOnUtc: status.holdExpiresOnUtc ?? booking.holdExpiresOnUtc,
        });
        if (mapBookingStatus(status.bookingStatus) !== 'Confirmed') {
          this.resetCancellationState(false);
        }
        this.refreshingStatus.set(false);
      },
      error: () => {
        this.refreshingStatus.set(false);
        this.refreshError.set('We could not refresh the payment status. Please try again.');
      },
    });
  }

  isHoldExpired() {
    const booking = this.booking();
    if (!booking) return false;
    if (booking.status === 'Expired' || booking.paymentSessionStatus === 'Expired') return true;
    if (!booking.holdExpiresOnUtc) return false;
    return new Date(booking.holdExpiresOnUtc).getTime() <= Date.now();
  }

  retryPayment() {
    const booking = this.booking();
    if (!booking || !this.canRetryPayment()) return;

    this.retrying.set(true);
    this.retryError.set(null);
    this.retryMessage.set(null);
    this.customerApi.createPaymentSession(booking.bookingId, {
      paymentPurpose: 'BookingPayment',
      gatewayProviderCode: 'RAZORPAY',
      returnUrl: `${window.location.origin}/bookings/confirmation/${booking.bookingId}`,
      cancelUrl: `${window.location.origin}/bookings/${booking.bookingId}`,
      idempotencyKey: `retry-${booking.bookingId}-${Date.now()}`,
    }).subscribe({
      next: session => void this.handleRetrySession(booking, session),
      error: () => {
        this.retrying.set(false);
        this.retryError.set('We could not create a new payment session. Please try again before the hold expires.');
      },
    });
  }

  private async handleRetrySession(booking: CustomerBookingViewModel, session: CustomerPaymentSession) {
    this.retryMessage.set('Secure checkout is opening. Confirmation still depends on gateway verification.');
    const opened = await this.openGatewayCheckout(booking, session);
    this.retrying.set(false);
    if (!opened) {
      await this.navigateToConfirmation(booking.bookingId, session, 'pending');
    }
  }

  private async openGatewayCheckout(booking: CustomerBookingViewModel, session: CustomerPaymentSession) {
    const checkout = session.checkoutOptions;
    if (!checkout || !(await this.loadRazorpayScript()) || !window.Razorpay) {
      return false;
    }

    const widget = new window.Razorpay({
      key: checkout.key,
      amount: checkout.amountInSubUnits ?? session.amountInSubUnits,
      currency: checkout.currencyCode ?? session.currencyCode,
      name: checkout.name,
      description: checkout.description,
      order_id: checkout.orderId,
      prefill: checkout.prefill,
      handler: () => {
        void this.navigateToConfirmation(booking.bookingId, session, 'verifying');
      },
      modal: {
        ondismiss: () => {
          void this.navigateToConfirmation(booking.bookingId, session, 'pending');
        },
      },
    });
    widget.on?.('payment.failed', () => {
      void this.navigateToConfirmation(booking.bookingId, session, 'failed');
    });
    widget.open();
    return true;
  }

  private navigateToConfirmation(bookingId: string, session: CustomerPaymentSession, payment: string) {
    return this.router.navigate(['/bookings/confirmation', bookingId], {
      queryParams: {
        paymentSessionId: session.paymentSessionId,
        payment,
      },
    });
  }

  private loadDocumentActions(bookingId: string) {
    this.documentsLoading.set(true);
    this.documentsError.set(null);
    this.customerDocuments.documents(bookingId).subscribe({
      next: documents => {
        this.documents.set(documents);
        this.documentsLoading.set(false);
      },
      error: () => {
        this.documentsLoading.set(false);
        this.documentsError.set('Documents could not be loaded.');
      },
    });
  }

  private loadNotifications(bookingId: string) {
    this.notificationsError.set(null);
    this.customerMobile.notifications({ page: 1, pageSize: 5 }).subscribe({
      next: page => {
        this.notifications.set(page.items.filter(item => !item.relatedEntityId || item.relatedEntityId === bookingId));
      },
      error: () => {
        this.notifications.set([]);
        this.notificationsError.set('Notifications could not be loaded.');
      },
    });
  }

  private loadReview(bookingId: string) {
    this.reviewLoading.set(true);
    this.reviewError.set(null);
    this.customerApi.getReview(bookingId).subscribe({
      next: review => {
        this.review.set(review);
        this.reviewLoading.set(false);
      },
      error: error => {
        this.review.set(null);
        this.reviewLoading.set(false);
        if (!isNotFoundError(error)) {
          this.reviewError.set(this.documentMessage(error, 'Review could not be loaded.'));
        }
      },
    });
  }

  private resetCancellationState(clearSuccess = true) {
    this.cancellationOpen.set(false);
    this.cancellationReason.set('');
    this.cancellationRemarks.set('');
    this.cancellationQuote.set(null);
    this.quotingCancellation.set(false);
    this.confirmingCancellation.set(false);
    this.cancellationError.set(null);
    if (clearSuccess) {
      this.cancellationSuccess.set(null);
    }
  }

  private cancellationMessage(error: unknown, fallback: string) {
    if (isCustomerAuthError(error)) {
      return 'Sign in with your customer account to manage this booking.';
    }

    if (isNotFoundError(error)) {
      return 'Booking not found.';
    }

    if (error && typeof error === 'object' && 'error' in error) {
      const apiError = (error as { error?: { message?: string } }).error;
      if (apiError?.message) {
        return apiError.message;
      }
    }

    return fallback;
  }

  private documentMessage(error: unknown, fallback: string) {
    if (isCustomerAuthError(error)) {
      return 'Sign in with your customer account to continue.';
    }

    if (isNotFoundError(error)) {
      return 'Booking not found.';
    }

    if (error && typeof error === 'object' && 'error' in error) {
      const apiError = (error as { error?: { message?: string } }).error;
      if (apiError?.message) {
        return apiError.message;
      }
    }

    return fallback;
  }

  private inputValue(event: Event) {
    return (event.target as HTMLTextAreaElement | HTMLInputElement | null)?.value ?? '';
  }

  private loadRazorpayScript() {
    if (window.Razorpay) return Promise.resolve(true);

    const existing = document.querySelector<HTMLScriptElement>('script[data-razorpay-checkout="true"]');
    if (existing) {
      return new Promise<boolean>(resolve => {
        existing.addEventListener('load', () => resolve(true), { once: true });
        existing.addEventListener('error', () => resolve(false), { once: true });
      });
    }

    return new Promise<boolean>(resolve => {
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.async = true;
      script.dataset['razorpayCheckout'] = 'true';
      script.addEventListener('load', () => resolve(true), { once: true });
      script.addEventListener('error', () => resolve(false), { once: true });
      document.head.appendChild(script);
    });
  }
}
