import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, forkJoin, map, of } from 'rxjs';
import type { BookingOperationsListQuery, BookingOperationsListRow, BookingOperationsPagedResponse } from '../../core/models/booking-operations.model';
import type { CustomerType } from '../../core/models/guest-customer.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type { BookingSource } from '../../core/models/source-channel.model';
import { BookingOperationsService } from '../../core/services/booking-operations.service';
import { GuestCustomerService } from '../../core/services/guest-customer.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

type QuickFilter =
  | 'today'
  | 'tomorrow'
  | 'thisWeek'
  | 'thisMonth'
  | 'arrivalsToday'
  | 'departuresToday'
  | 'inHouseToday'
  | 'unpaid'
  | 'hold'
  | 'pendingPayment'
  | 'cancelled'
  | 'noShow';

@Component({
  selector: 'app-booking-list-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent],
  template: `
    <section class="ops-page">
      <header class="ops-header">
        <div>
          <h1>{{ pageTitle() }}</h1>
          <p>{{ t('frontOffice.bookingList.subtitle', 'Search reservations, arrivals, departures, in-house stays, and unpaid bookings.') }}</p>
        </div>
        <div class="header-actions">
          <button type="button" class="secondary-btn" (click)="goNewReservation()">{{ t('frontOffice.common.newReservation', 'New Reservation') }}</button>
          <button type="button" class="secondary-btn" (click)="goWalkIn()">{{ t('frontOffice.common.walkInBooking', 'Walk-in Booking') }}</button>
          <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.common.export', 'Export') }}</button>
          <button type="button" class="primary-btn" (click)="load()" [disabled]="loading || !hotelId">{{ t('frontOffice.common.refresh', 'Refresh') }}</button>
        </div>
      </header>

      <section class="filters">
        <label>
          <span>{{ t('master.hotel', 'Hotel') }}</span>
          <select [(ngModel)]="hotelId" name="hotelId" (ngModelChange)="hotelChanged($event)" [disabled]="loadingLookups">
            <option value="">{{ t('master.selectHotel', 'Select hotel') }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('frontOffice.bookingList.dateType', 'Date Type') }}</span>
          <select [(ngModel)]="filters.dateType" name="dateType">
            <option value="CheckIn">{{ t('frontOffice.dateType.checkIn', 'Check-in Date') }}</option>
            <option value="Checkout">{{ t('frontOffice.dateType.checkout', 'Checkout Date') }}</option>
            <option value="Created">{{ t('frontOffice.dateType.created', 'Created Date') }}</option>
            <option value="Stay">{{ t('frontOffice.dateType.stay', 'Stay Date') }}</option>
            <option value="Cancelled">{{ t('frontOffice.dateType.cancelled', 'Cancelled Date') }}</option>
            <option value="NoShow">{{ t('frontOffice.dateType.noShow', 'No-show Date') }}</option>
          </select>
        </label>
        <label>
          <span>{{ t('common.fromDate', 'From Date') }}</span>
          <input type="date" [(ngModel)]="filters.fromDate" name="fromDate" />
        </label>
        <label>
          <span>{{ t('common.toDate', 'To Date') }}</span>
          <input type="date" [(ngModel)]="filters.toDate" name="toDate" />
        </label>
        <label>
          <span>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</span>
          <select [(ngModel)]="filters.bookingStatus" name="bookingStatus">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (status of bookingStatuses; track status) {
              <option [value]="status">{{ label(status) }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('payment.status', 'Payment Status') }}</span>
          <select [(ngModel)]="filters.paymentStatus" name="paymentStatus">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (status of paymentStatuses; track status) {
              <option [value]="status">{{ label(status) }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('frontOffice.common.bookingSource', 'Booking Source') }}</span>
          <select [(ngModel)]="filters.bookingSourceId" name="bookingSourceId">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (source of bookingSources; track source.id) {
              <option [ngValue]="source.id">{{ source.bookingSourceName }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('master.roomType', 'Room Type') }}</span>
          <select [(ngModel)]="filters.roomTypeId" name="roomTypeId" [disabled]="loadingRoomTypes">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (roomType of roomTypes; track roomType.id) {
              <option [ngValue]="roomType.id">{{ roomType.name }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('frontOffice.common.customerType', 'Customer Type') }}</span>
          <select [(ngModel)]="filters.customerTypeId" name="customerTypeId">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            @for (type of customerTypes; track type.id) {
              <option [ngValue]="type.id">{{ type.customerTypeName }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ t('frontOffice.common.bookingType', 'Booking Type') }}</span>
          <select [(ngModel)]="filters.bookingType" name="bookingType">
            <option [ngValue]="null">{{ t('common.all', 'All') }}</option>
            <option value="Online">{{ t('frontOffice.bookingType.online', 'Online') }}</option>
            <option value="WalkIn">{{ t('frontOffice.bookingType.walkIn', 'Walk-in') }}</option>
            <option value="Phone">{{ t('frontOffice.bookingType.phone', 'Phone') }}</option>
            <option value="Corporate">{{ t('frontOffice.bookingType.corporate', 'Corporate') }}</option>
            <option value="TravelAgent">{{ t('frontOffice.bookingType.travelAgent', 'Travel Agent') }}</option>
            <option value="OTA">{{ t('frontOffice.bookingType.ota', 'OTA') }}</option>
            <option value="StaffBooking">{{ t('frontOffice.bookingType.staffBooking', 'Staff Booking') }}</option>
          </select>
        </label>
        <label class="search-field">
          <span>{{ t('common.search', 'Search') }}</span>
          <input
            type="search"
            [(ngModel)]="filters.search"
            name="search"
            [placeholder]="t('frontOffice.bookingList.searchPlaceholder', 'Booking No / Guest / Mobile / Email')"
            (keyup.enter)="search()"
          />
        </label>
        <div class="filter-actions">
          <button type="button" class="primary-btn" (click)="search()" [disabled]="loading || !hotelId">{{ t('common.search', 'Search') }}</button>
          <button type="button" class="secondary-btn" (click)="reset()">{{ t('frontOffice.common.reset', 'Reset') }}</button>
        </div>
      </section>

      <section class="quick-filters" [attr.aria-label]="t('frontOffice.bookingList.quickFilters', 'Quick filters')">
        @for (quick of quickFilters; track quick.key) {
          <button type="button" class="quick-btn" (click)="applyQuickFilter(quick.key)">{{ t('frontOffice.quick.' + quick.key, quick.label) }}</button>
        }
      </section>

      @if (errorMessage) {
        <section class="alert error">{{ errorMessage }}</section>
      }

      <section class="summary-grid">
        <div><span>{{ t('frontOffice.bookingList.totalBookings', 'Total Bookings') }}</span><strong>{{ response.summary.totalBookings }}</strong></div>
        <div><span>{{ t('status.booking.confirmed', 'Confirmed') }}</span><strong>{{ response.summary.confirmed }}</strong></div>
        <div><span>{{ t('status.booking.checkedIn', 'Checked-in') }}</span><strong>{{ response.summary.checkedIn }}</strong></div>
        <div><span>{{ t('status.booking.cancelled', 'Cancelled') }}</span><strong>{{ response.summary.cancelled }}</strong></div>
        <div><span>{{ t('status.booking.noShow', 'No-show') }}</span><strong>{{ response.summary.noShow }}</strong></div>
        <div><span>{{ t('status.payment.unpaid', 'Unpaid') }}</span><strong>{{ response.summary.unpaid }}</strong></div>
        <div><span>{{ t('status.payment.partiallyPaid', 'Partially Paid') }}</span><strong>{{ response.summary.partiallyPaid }}</strong></div>
        <div><span>{{ t('frontOffice.common.revenue', 'Revenue') }}</span><strong>{{ money(response.summary.totalRevenue) }}</strong></div>
        <div><span>{{ t('status.payment.paid', 'Paid') }}</span><strong>{{ money(response.summary.totalPaid) }}</strong></div>
        <div><span>{{ t('frontOffice.common.balance', 'Balance') }}</span><strong>{{ money(response.summary.totalBalance) }}</strong></div>
      </section>

      <section class="grid-panel">
        @if (loading) {
          <div class="loading-row"><span></span></div>
        } @else if (!response.items.length) {
          <div class="empty-state">
            <h2>{{ t('frontOffice.bookingList.emptyTitle', 'No bookings found') }}</h2>
            <p>{{ t('frontOffice.bookingList.emptyMessage', 'Adjust the hotel, date range, status, or search value.') }}</p>
          </div>
        } @else {
          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th><button type="button" (click)="sort('BookingNumber')">{{ t('frontOffice.common.bookingNo', 'Booking No') }}</button></th>
                  <th><button type="button" (click)="sort('PrimaryGuestName')">{{ t('frontOffice.common.guest', 'Guest') }}</button></th>
                  <th>{{ t('frontOffice.common.mobile', 'Mobile') }}</th>
                  <th>{{ t('master.hotel', 'Hotel') }}</th>
                  <th><button type="button" (click)="sort('CheckInDate')">{{ t('frontOffice.common.checkIn', 'Check-in') }}</button></th>
                  <th><button type="button" (click)="sort('CheckoutDate')">{{ t('frontOffice.common.checkout', 'Checkout') }}</button></th>
                  <th>{{ t('frontOffice.common.nights', 'Nights') }}</th>
                  <th>{{ t('master.roomType', 'Room Type') }}</th>
                  <th>{{ t('frontOffice.common.rooms', 'Rooms') }}</th>
                  <th>{{ t('frontOffice.common.adultsChildren', 'Adults / Children') }}</th>
                  <th><button type="button" (click)="sort('GrandTotalAmount')">{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</button></th>
                  <th>{{ t('status.payment.paid', 'Paid') }}</th>
                  <th><button type="button" (click)="sort('BalanceAmount')">{{ t('frontOffice.common.balance', 'Balance') }}</button></th>
                  <th>{{ t('frontOffice.common.source', 'Source') }}</th>
                  <th>{{ t('frontOffice.common.type', 'Type') }}</th>
                  <th><button type="button" (click)="sort('BookingStatus')">{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</button></th>
                  <th><button type="button" (click)="sort('PaymentStatus')">{{ t('payment.status', 'Payment Status') }}</button></th>
                  <th><button type="button" (click)="sort('CreatedOnUtc')">{{ t('frontOffice.common.created', 'Created') }}</button></th>
                  <th>{{ t('common.actions', 'Actions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (booking of response.items; track booking.bookingId) {
                  <tr
                    (click)="openQuickView(booking)"
                    [class.selected]="quickView?.bookingId === booking.bookingId"
                    [class.highlight-created]="isHighlightedBooking(booking)"
                  >
                    <td [attr.data-label]="t('frontOffice.common.bookingNo', 'Booking No')"><button type="button" class="link-btn" (click)="view(booking); $event.stopPropagation()">{{ booking.bookingNumber }}</button></td>
                    <td [attr.data-label]="t('frontOffice.common.guest', 'Guest')">{{ booking.primaryGuestName || '--' }}</td>
                    <td [attr.data-label]="t('frontOffice.common.mobile', 'Mobile')">{{ booking.mobileNumber || '--' }}</td>
                    <td [attr.data-label]="t('master.hotel', 'Hotel')">{{ booking.hotelName }}</td>
                    <td [attr.data-label]="t('frontOffice.common.checkIn', 'Check-in')">{{ booking.checkInDate }}</td>
                    <td [attr.data-label]="t('frontOffice.common.checkout', 'Checkout')">{{ booking.checkoutDate }}</td>
                    <td [attr.data-label]="t('frontOffice.common.nights', 'Nights')">{{ booking.totalNights }}</td>
                    <td [attr.data-label]="t('master.roomType', 'Room Type')">{{ booking.roomTypeSummary || booking.roomSummary }}</td>
                    <td [attr.data-label]="t('frontOffice.common.rooms', 'Rooms')">{{ booking.rooms }}</td>
                    <td [attr.data-label]="t('frontOffice.common.adultsChildren', 'Adults / Children')">{{ booking.adults }}/{{ booking.children }}</td>
                    <td [attr.data-label]="t('frontOffice.common.grandTotal', 'Grand Total')">{{ money(booking.grandTotalAmount) }}</td>
                    <td [attr.data-label]="t('status.payment.paid', 'Paid')">{{ money(booking.paidAmount) }}</td>
                    <td [attr.data-label]="t('frontOffice.common.balance', 'Balance')">{{ money(booking.balanceAmount) }}</td>
                    <td [attr.data-label]="t('frontOffice.common.source', 'Source')">{{ booking.bookingSourceName || '--' }}</td>
                    <td [attr.data-label]="t('frontOffice.common.type', 'Type')">{{ label(booking.bookingType) }}</td>
                    <td [attr.data-label]="t('frontOffice.common.bookingStatus', 'Booking Status')"><span class="badge booking">{{ label(booking.bookingStatus) }}</span></td>
                    <td [attr.data-label]="t('payment.status', 'Payment Status')"><span class="badge payment">{{ label(booking.paymentStatus) }}</span></td>
                    <td [attr.data-label]="t('frontOffice.common.created', 'Created')">{{ booking.createdOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td>
                    <td [attr.data-label]="t('common.actions', 'Actions')" class="actions">
                      <button type="button" class="secondary-btn small" (click)="view(booking); $event.stopPropagation()">{{ t('common.view', 'View') }}</button>
                      <button type="button" class="secondary-btn small" (click)="audit(booking); $event.stopPropagation()">{{ t('frontOffice.bookingDetail.tab.audit', 'Audit') }}</button>
                      <button type="button" class="secondary-btn small" (click)="edit(booking); $event.stopPropagation()">{{ t('common.edit', 'Edit') }}</button>
                      @if (canCancel(booking)) {
                        <button type="button" class="secondary-btn small" (click)="view(booking); $event.stopPropagation()">{{ t('common.cancel', 'Cancel') }}</button>
                      }
                      @if (canMarkNoShow(booking)) {
                        <button type="button" class="secondary-btn small" (click)="view(booking); $event.stopPropagation()">{{ t('status.booking.noShow', 'No-show') }}</button>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
        <app-amenity-pager
          [length]="response.totalRecords"
          [pageIndex]="currentPage() - 1"
          [pageSize]="response.pageSize || filters.pageSize || 20"
          [pageSizeOptions]="[20, 50, 100]"
          [enableExport]="false"
          [enableDomSorting]="false"
          (page)="changePage($event)"
        />
      </section>

      @if (quickView) {
        <aside class="drawer" [attr.aria-label]="t('frontOffice.bookingList.quickView', 'Booking quick view')">
          <div class="drawer-panel">
            <header>
              <div>
                <h2>{{ quickView.bookingNumber }}</h2>
                <p>{{ quickView.primaryGuestName || '--' }}</p>
              </div>
              <button type="button" class="icon-btn" (click)="quickView = null">{{ t('frontOffice.common.close', 'x') }}</button>
            </header>
            <dl>
              <div><dt>{{ t('frontOffice.common.mobile', 'Mobile') }}</dt><dd>{{ quickView.mobileNumber || '--' }}</dd></div>
              <div><dt>{{ t('frontOffice.common.stay', 'Stay') }}</dt><dd>{{ quickView.checkInDate }} {{ t('common.to', 'to') }} {{ quickView.checkoutDate }}</dd></div>
              <div><dt>{{ t('frontOffice.common.room', 'Room') }}</dt><dd>{{ quickView.roomSummary }}</dd></div>
              <div><dt>{{ t('frontOffice.common.bookingStatus', 'Booking Status') }}</dt><dd>{{ label(quickView.bookingStatus) }}</dd></div>
              <div><dt>{{ t('payment.status', 'Payment Status') }}</dt><dd>{{ label(quickView.paymentStatus) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.grandTotal', 'Grand Total') }}</dt><dd>{{ money(quickView.grandTotalAmount) }}</dd></div>
              <div><dt>{{ t('status.payment.paid', 'Paid') }}</dt><dd>{{ money(quickView.paidAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.balance', 'Balance') }}</dt><dd>{{ money(quickView.balanceAmount) }}</dd></div>
              <div><dt>{{ t('frontOffice.common.request', 'Request') }}</dt><dd>{{ quickView.specialRequest || '--' }}</dd></div>
            </dl>
            <div class="drawer-actions">
              <button type="button" class="primary-btn" (click)="view(quickView)">{{ t('frontOffice.bookingList.viewFullBooking', 'View Full Booking') }}</button>
              <button type="button" class="secondary-btn" (click)="audit(quickView)">{{ t('frontOffice.bookingDetail.viewAuditTrail', 'View Audit Trail') }}</button>
              <button type="button" class="secondary-btn" (click)="edit(quickView)">{{ t('frontOffice.bookingList.editBooking', 'Edit Booking') }}</button>
              <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.bookingList.printVoucher', 'Print Voucher') }}</button>
              <button type="button" class="secondary-btn" disabled>{{ t('frontOffice.bookingList.sendConfirmation', 'Send Confirmation') }}</button>
            </div>
          </div>
        </aside>
      }
    </section>
  `,
  styles: [`
    :host { display: table-cell; width: auto; height: calc(100vh - 60px); min-width: 0; min-height: 0; vertical-align: top; background: #e9eaec; }
    .ops-page { display: grid; align-content: start; gap: 14px; width: 100%; height: calc(100vh - 60px); min-width: 0; min-height: 0; box-sizing: border-box; padding: clamp(12px, 1.5vw, 22px) clamp(10px, 1.3vw, 18px); padding-bottom: clamp(110px, 12vh, 150px); overflow-x: auto; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #91a5b9 #e6edf4; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #e9eaec; color: #0f1f33; }
    .ops-page > * { min-width: 0; }
    .ops-page::-webkit-scrollbar { width: 11px; height: 11px; }
    .ops-page::-webkit-scrollbar-track { background: #e6edf4; }
    .ops-page::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .ops-page::-webkit-scrollbar-thumb:hover { background: #6f849a; }
    .ops-header { display: flex; justify-content: space-between; gap: 16px; align-items: flex-start; }
    h1 { margin: 0; font-size: 22px; color: #031c38; text-transform: uppercase; }
    .ops-header p { margin: 6px 0 0; color: #5f6b7a; font-size: 13px; }
    .header-actions, .filter-actions, .quick-filters, .actions, .drawer-actions { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; }
    .filters { display: grid; grid-template-columns: repeat(6, minmax(150px, 1fr)); gap: 10px; border: 1px solid #cbd5e1; background: #f8fafc; padding: 12px; min-width: 0; }
    .search-field { grid-column: span 2; }
    label { display: grid; gap: 5px; color: #475569; font-size: 12px; font-weight: 700; }
    input, select { width: 100%; min-width: 0; border: 1px solid #b7c2d0; background: #fff; padding: 9px 10px; font: inherit; font-size: 13px; }
    button { font: inherit; }
    .primary-btn, .secondary-btn, .quick-btn { min-height: 34px; border: 0; border-bottom: 3px solid #d9a441; padding: 0 12px; font-weight: 800; cursor: pointer; white-space: nowrap; }
    .primary-btn { background: #062c55; color: #fff; }
    .secondary-btn, .quick-btn { background: #e8eef5; color: #23364d; border-bottom-color: #8fa1b5; }
    .small { min-height: 30px; padding: 0 9px; font-size: 12px; }
    button:disabled { cursor: not-allowed; opacity: .55; }
    .alert { border: 1px solid #fecaca; background: #fef2f2; color: #991b1b; padding: 11px 13px; font-weight: 800; }
    .summary-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(126px, 1fr)); gap: 8px; min-width: 0; }
    .summary-grid div { border: 1px solid #cbd5e1; background: #fff; padding: 10px; }
    .summary-grid span { display: block; color: #64748b; font-size: 12px; font-weight: 700; }
    .summary-grid strong { display: block; margin-top: 4px; color: #0f172a; font-size: 16px; }
    .grid-panel { display: block; border: 1px solid var(--atithi-list-table-border-color, #b9cfdf); border-top: 2px solid var(--atithi-list-table-accent-color, #0b6fa4); background: var(--atithi-list-table-row-background-color, #fff); min-width: 0; min-height: 0; }
    .table-wrap { width: 100%; max-width: 100%; max-height: min(60vh, 660px); overflow: auto; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .table-wrap::-webkit-scrollbar { width: 10px; height: 10px; }
    .table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    table { width: 100%; min-width: max(1540px, 100%); border-collapse: collapse; background: var(--atithi-list-table-row-background-color, #fff); color: var(--atithi-list-table-cell-text-color, #0f172a); font-size: 13px; }
    th { position: sticky; top: 0; z-index: 1; border-bottom: 1px solid var(--atithi-list-table-border-color, #b9cfdf); background: var(--atithi-list-table-header-background-color, #edf5fb); color: var(--atithi-list-table-header-text-color, #0b3d63); text-align: left; white-space: nowrap; }
    th, td { padding: 10px; vertical-align: top; }
    td { border-bottom: 1px solid var(--atithi-list-table-cell-border-color, #dfeaf3); color: var(--atithi-list-table-cell-text-color, #0f172a); overflow-wrap: anywhere; }
    tbody tr:nth-child(even) { background: var(--atithi-list-table-row-alt-background-color, #f8fbfe); }
    th button, .link-btn { border: 0; background: transparent; color: var(--atithi-list-table-header-text-color, #0b3d63); font-weight: 800; cursor: pointer; padding: 0; }
    tbody tr { cursor: pointer; }
    tbody tr:hover, tbody tr.selected { background: var(--atithi-list-table-row-hover-background-color, #edf7fc); }
    tbody tr.highlight-created {
      background: #fff7d6;
      box-shadow: inset 4px 0 0 #f59e0b, 0 0 0 2px rgba(245, 158, 11, 0.24);
      animation: bookingListHighlightPulse 1.4s ease-in-out 2;
    }
    tbody tr.highlight-created td:first-child .link-btn {
      color: #92400e;
      font-weight: 950;
      text-decoration: underline;
      text-underline-offset: 3px;
    }
    .badge { display: inline-flex; border: 1px solid #cbd5e1; background: #eef2f7; padding: 4px 7px; font-size: 12px; font-weight: 800; white-space: nowrap; }
    .badge.booking { border-color: #bfdbfe; background: #eff6ff; color: #1e3a8a; }
    .badge.payment { border-color: #bbf7d0; background: #f0fdf4; color: #166534; }
    .loading-row, .empty-state { min-height: 220px; display: grid; place-items: center; text-align: center; }
    .loading-row span { width: 28px; height: 28px; border: 3px solid #cbd5e1; border-top-color: #062c55; border-radius: 50%; animation: spin .8s linear infinite; }
    .empty-state h2 { margin: 0; font-size: 16px; }
    .empty-state p { margin: 6px 0 0; color: #64748b; }
    .drawer { position: fixed; inset: 0; z-index: 20; display: flex; justify-content: flex-end; background: rgba(15, 23, 42, .35); }
    .drawer-panel { width: min(440px, 100%); height: 100%; overflow: auto; background: #fff; border-left: 1px solid #cbd5e1; padding: 16px; }
    .drawer header { display: flex; justify-content: space-between; gap: 12px; border-bottom: 1px solid #e2e8f0; padding-bottom: 12px; }
    .drawer h2 { margin: 0; font-size: 18px; color: #031c38; }
    .drawer p { margin: 4px 0 0; color: #64748b; }
    .icon-btn { width: 34px; height: 34px; border: 1px solid #cbd5e1; background: #fff; font-weight: 900; cursor: pointer; }
    dl { display: grid; margin: 12px 0; }
    dl div { display: grid; grid-template-columns: 130px 1fr; gap: 10px; border-bottom: 1px solid #edf2f7; padding: 9px 0; }
    dt { color: #64748b; font-weight: 800; }
    dd { margin: 0; color: #0f172a; font-weight: 700; }
    .drawer-actions { align-items: stretch; flex-direction: column; }
    @keyframes bookingListHighlightPulse {
      0%, 100% { box-shadow: inset 4px 0 0 #f59e0b, 0 0 0 2px rgba(245, 158, 11, 0.2); }
      50% { box-shadow: inset 4px 0 0 #f59e0b, 0 0 0 6px rgba(245, 158, 11, 0.28); }
    }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 1100px) { .filters { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
    @media (max-width: 820px) {
      :host { display: block; height: auto; }
      .ops-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
      .ops-page { padding: 14px 10px 72px; }
      .ops-header { display: grid; }
      .header-actions, .filter-actions, .quick-filters { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); align-items: stretch; }
      .header-actions button, .filter-actions button, .quick-filters button { width: 100%; white-space: normal; }
      .filters { grid-template-columns: repeat(2, minmax(0, 1fr)); }
      .search-field { grid-column: 1 / -1; }
      .summary-grid { display: flex; overflow-x: auto; padding-bottom: 2px; }
      .summary-grid div { flex: 0 0 132px; }
      .grid-panel { display: block; }
      .table-wrap { max-height: none; overflow: visible; }
      table, thead, tbody, tr, td { display: block; }
      table { border-collapse: separate; border-spacing: 0; }
      thead { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); }
      tbody { display: grid; gap: 10px; padding: 10px; background: #f8fafc; }
      tbody tr { border: 1px solid #cbd5e1; background: #fff; padding: 8px 10px; }
      tbody tr:hover, tbody tr.selected { background: #fff; }
      td { display: grid; grid-template-columns: minmax(112px, 38%) minmax(0, 1fr); gap: 10px; border-top: 1px solid #edf2f7; padding: 8px 0; align-items: start; }
      td:first-child { border-top: 0; }
      td::before { content: attr(data-label); color: #64748b; font-size: 12px; font-weight: 800; }
      td.actions { display: flex; align-items: stretch; }
      td.actions::before { flex: 0 0 112px; padding-top: 7px; }
      .actions .secondary-btn { flex: 1 1 88px; min-width: 0; white-space: normal; }
    }
    @media (max-width: 520px) {
      .ops-page { padding: 8px; padding-bottom: 70px; }
      h1 { font-size: 19px; }
      .header-actions, .filter-actions, .quick-filters, .filters { grid-template-columns: 1fr; }
      .summary-grid div { flex-basis: 122px; }
      td { grid-template-columns: 1fr; gap: 4px; }
      td.actions { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); }
      td.actions::before { grid-column: 1 / -1; padding-top: 0; }
      dl div { grid-template-columns: 1fr; gap: 4px; }
    }
  `],
})
export class BookingListPageComponent implements OnInit {
  private readonly bookingApi = inject(BookingOperationsService);
  private readonly guestCustomerApi = inject(GuestCustomerService);
  private readonly rateInventoryApi = inject(RateInventoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly sourceChannelApi = inject(SourceChannelService);
  private readonly translations = inject(TranslationService);

  readonly bookingStatuses = ['Draft', 'PendingPayment', 'Hold', 'Confirmed', 'Cancelled', 'CheckedIn', 'CheckedOut', 'NoShow', 'Failed', 'Expired'];
  readonly paymentStatuses = ['Unpaid', 'PartiallyPaid', 'Paid', 'RefundDue', 'Refunded', 'Failed'];
  readonly quickFilters: { key: QuickFilter; label: string }[] = [
    { key: 'today', label: 'Today' },
    { key: 'tomorrow', label: 'Tomorrow' },
    { key: 'thisWeek', label: 'This Week' },
    { key: 'thisMonth', label: 'This Month' },
    { key: 'arrivalsToday', label: 'Arrivals Today' },
    { key: 'departuresToday', label: 'Departures Today' },
    { key: 'inHouseToday', label: 'In-house Today' },
    { key: 'unpaid', label: 'Unpaid' },
    { key: 'hold', label: 'Hold Bookings' },
    { key: 'pendingPayment', label: 'Pending Payment' },
    { key: 'cancelled', label: 'Cancelled' },
    { key: 'noShow', label: 'No-show' },
  ];

  hotelId = '';
  filters: BookingOperationsListQuery = defaultFilters();
  response: BookingOperationsPagedResponse = emptyResponse();
  quickView: BookingOperationsListRow | null = null;
  hotels: RateInventoryLookup[] = [];
  bookingSources: BookingSource[] = [];
  roomTypes: RateInventoryLookup[] = [];
  customerTypes: CustomerType[] = [];
  loading = false;
  loadingLookups = false;
  loadingRoomTypes = false;
  errorMessage = '';
  highlightedBookingId = '';

  ngOnInit() {
    const params = this.route.snapshot.queryParamMap;
    this.hotelId = params.get('hotelId') || '';
    this.highlightedBookingId = params.get('highlightBookingId') || '';
    const highlightBookingNumber = params.get('highlightBookingNumber') || params.get('search');
    const highlightCheckInDate = params.get('checkInDate');
    if (highlightBookingNumber) {
      this.filters.search = highlightBookingNumber;
    }
    if (highlightCheckInDate) {
      this.filters.dateType = 'CheckIn';
      this.filters.fromDate = highlightCheckInDate;
      this.filters.toDate = highlightCheckInDate;
    }
    if (this.router.url.includes('/front-office/cancelled-bookings')) {
      this.filters.dateType = 'Cancelled';
      this.filters.bookingStatus = 'Cancelled';
    } else if (this.router.url.includes('/front-office/no-show-bookings')) {
      this.filters.dateType = 'NoShow';
      this.filters.bookingStatus = 'NoShow';
    }
    this.loadLookups();
  }

  search() {
    this.filters.pageNumber = 1;
    this.load();
  }

  load() {
    if (!this.hotelId) {
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
      return;
    }
    this.errorMessage = '';
    this.loading = true;
    this.bookingApi.list(this.hotelId, this.filters).subscribe({
      next: response => {
        this.response = response;
        this.filters.pageNumber = response.pageNumber;
        this.filters.pageSize = response.pageSize;
        const highlighted = response.items.find(booking => this.isHighlightedBooking(booking));
        if (highlighted) {
          this.quickView = highlighted;
        }
        this.loading = false;
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('frontOffice.bookingList.loadFailed', 'Unable to load bookings.'));
        this.loading = false;
      },
    });
  }

  reset() {
    this.filters = defaultFilters();
    this.quickView = null;
    this.load();
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.filters.roomTypeId = null;
    this.quickView = null;
    this.loadRoomTypes(this.hotelId);
    if (this.hotelId) {
      this.search();
    } else {
      this.response = emptyResponse();
      this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
    }
  }

  applyQuickFilter(key: QuickFilter) {
    const today = new Date();
    const tomorrow = addDays(today, 1);
    const weekStart = addDays(today, -today.getDay());
    const weekEnd = addDays(weekStart, 6);
    const monthStart = new Date(today.getFullYear(), today.getMonth(), 1);
    const monthEnd = new Date(today.getFullYear(), today.getMonth() + 1, 0);

    this.filters.bookingStatus = null;
    this.filters.paymentStatus = null;

    if (key === 'tomorrow') this.setDate('CheckIn', tomorrow, tomorrow);
    else if (key === 'thisWeek') this.setDate('CheckIn', weekStart, weekEnd);
    else if (key === 'thisMonth') this.setDate('CheckIn', monthStart, monthEnd);
    else if (key === 'arrivalsToday') this.setDate('CheckIn', today, today);
    else if (key === 'departuresToday') this.setDate('Checkout', today, today);
    else if (key === 'inHouseToday') this.setDate('Stay', today, today);
    else if (key === 'unpaid') { this.setDate('CheckIn', today, monthEnd); this.filters.paymentStatus = 'Unpaid'; }
    else if (key === 'hold') { this.setDate('CheckIn', today, monthEnd); this.filters.bookingStatus = 'Hold'; }
    else if (key === 'pendingPayment') { this.setDate('CheckIn', today, monthEnd); this.filters.bookingStatus = 'PendingPayment'; }
    else if (key === 'cancelled') { this.setDate('Cancelled', today, today); this.filters.bookingStatus = 'Cancelled'; }
    else if (key === 'noShow') { this.setDate('NoShow', today, today); this.filters.bookingStatus = 'NoShow'; }
    else this.setDate('CheckIn', today, today);

    this.search();
  }

  sort(field: string) {
    if (this.filters.sortBy === field) {
      this.filters.sortDirection = this.filters.sortDirection === 'asc' ? 'desc' : 'asc';
    } else {
      this.filters.sortBy = field;
      this.filters.sortDirection = 'asc';
    }
    this.load();
  }

  page(delta: number) {
    this.filters.pageNumber = Math.max(1, (this.filters.pageNumber || 1) + delta);
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.filters.pageNumber = event.pageIndex + 1;
    this.filters.pageSize = event.pageSize;
    this.load();
  }

  totalPages() {
    return Math.max(1, Math.ceil(this.response.totalRecords / (this.response.pageSize || this.filters.pageSize || 20)));
  }

  currentPage() {
    return this.filters.pageNumber || 1;
  }

  openQuickView(booking: BookingOperationsListRow) {
    this.quickView = booking;
  }

  isHighlightedBooking(booking: BookingOperationsListRow) {
    return !!this.highlightedBookingId && booking.bookingId === this.highlightedBookingId;
  }

  view(booking: BookingOperationsListRow) {
    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view']);
  }

  audit(booking: BookingOperationsListRow) {
    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'view'], { queryParams: { tab: 'audit' } });
  }

  edit(booking: BookingOperationsListRow) {
    this.router.navigate(['/admin/front-office/bookings', booking.bookingId, 'edit']);
  }

  canCancel(booking: BookingOperationsListRow) {
    return ['Draft', 'Hold', 'PendingPayment', 'Confirmed'].includes(booking.bookingStatus);
  }

  canMarkNoShow(booking: BookingOperationsListRow) {
    return booking.bookingStatus === 'Confirmed' && booking.checkInDate <= todayInput();
  }

  goNewReservation() {
    this.router.navigate(['/admin/front-office-new-reservation'], { queryParams: this.hotelId ? { hotelId: this.hotelId } : undefined });
  }

  goWalkIn() {
    this.router.navigate(['/admin/front-office/walk-in']);
  }

  money(value: number) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value ?? 0);
  }

  label(value?: string | null) {
    if (!value) {
      return '--';
    }

    const key = enumKey(value);
    const booking = this.translations.translateOrDefault(`status.booking.${key}`, '');
    if (booking) {
      return booking;
    }

    const payment = this.translations.translateOrDefault(`status.payment.${key}`, '');
    if (payment) {
      return payment;
    }

    return this.translations.translateOrDefault(`frontOffice.bookingType.${key}`, value.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  pageTitle() {
    if (this.router.url.includes('/front-office/cancelled-bookings')) {
      return this.t('frontOffice.bookingList.cancelledTitle', 'Cancelled Bookings');
    }

    if (this.router.url.includes('/front-office/no-show-bookings')) {
      return this.t('frontOffice.bookingList.noShowTitle', 'No-show Bookings');
    }

    return this.t('frontOffice.bookingList.title', 'Booking List');
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }

  private setDate(dateType: BookingOperationsListQuery['dateType'], from: Date, to: Date) {
    this.filters.dateType = dateType;
    this.filters.fromDate = toDateInput(from);
    this.filters.toDate = toDateInput(to);
  }

  private loadLookups() {
    this.loadingLookups = true;
    forkJoin({
      hotels: this.rateInventoryApi.listHotels().pipe(catchError(() => of([] as RateInventoryLookup[]))),
      bookingSources: this.sourceChannelApi
        .listBookingSources({ page: 1, size: 100, status: 'Active', sort: 'displayOrder:asc' })
        .pipe(map(page => page.items), catchError(() => of([] as BookingSource[]))),
      customerTypes: this.guestCustomerApi
        .listCustomerTypes({ page: 1, size: 100, status: 'Active' })
        .pipe(map(page => page.items), catchError(() => of([] as CustomerType[]))),
    }).subscribe({
      next: lookups => {
        this.hotels = lookups.hotels;
        this.bookingSources = lookups.bookingSources;
        this.customerTypes = lookups.customerTypes;

        if (!this.hotelId && this.hotels.length) {
          this.hotelId = this.hotels[0].id;
        }

        this.loadRoomTypes(this.hotelId);
        if (this.hotelId) {
          this.load();
        } else {
          this.errorMessage = this.t('validation.hotelRequired', 'Hotel is required.');
        }
      },
      error: () => {
        this.errorMessage = this.t('frontOffice.bookingList.filterLoadFailed', 'Unable to load booking filters.');
      },
      complete: () => {
        this.loadingLookups = false;
      },
    });
  }

  private loadRoomTypes(hotelId: string) {
    this.loadingRoomTypes = true;
    this.rateInventoryApi.listRoomTypeLookups(hotelId || undefined).pipe(catchError(() => of([] as RateInventoryLookup[]))).subscribe({
      next: roomTypes => {
        this.roomTypes = roomTypes;
        this.loadingRoomTypes = false;
      },
      error: () => {
        this.roomTypes = [];
        this.loadingRoomTypes = false;
      },
    });
  }
}

function emptyResponse(): BookingOperationsPagedResponse {
  return {
    items: [],
    summary: {
      totalBookings: 0,
      confirmed: 0,
      checkedIn: 0,
      cancelled: 0,
      noShow: 0,
      unpaid: 0,
      partiallyPaid: 0,
      totalRevenue: 0,
      totalPaid: 0,
      totalBalance: 0,
    },
    pageNumber: 1,
    pageSize: 20,
    totalRecords: 0,
  };
}

function todayInput() {
  return toDateInput(new Date());
}

function defaultFilters(): BookingOperationsListQuery {
  const today = new Date();
  return {
    dateType: 'CheckIn',
    fromDate: toDateInput(new Date(today.getFullYear(), today.getMonth(), 1)),
    toDate: toDateInput(new Date(today.getFullYear(), today.getMonth() + 1, 0)),
    bookingStatus: null,
    paymentStatus: null,
    bookingSourceId: null,
    bookingType: null,
    roomTypeId: null,
    customerTypeId: null,
    search: null,
    pageNumber: 1,
    pageSize: 20,
    sortBy: 'CreatedOnUtc',
    sortDirection: 'desc',
  };
}

function toDateInput(date: Date) {
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

function enumKey(value: string) {
  const normalized = value.charAt(0).toLowerCase() + value.slice(1);
  return normalized.replace(/[^a-zA-Z0-9]+(.)/g, (_, char: string) => char.toUpperCase());
}

function addDays(date: Date, days: number) {
  const next = new Date(date);
  next.setDate(next.getDate() + days);
  return next;
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string; errors?: Record<string, string[] | string> } };
  const body = response.error;
  const errors = body?.errors ? Object.values(body.errors).flat().filter(Boolean) : [];
  return errors[0]?.toString() || body?.message || body?.detail || body?.title || fallback;
}
