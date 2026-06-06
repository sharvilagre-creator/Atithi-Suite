import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';
import type { CustomerBookingSummary, CustomerPagedResult } from '../../core/models/customer-api.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { MyBookingsComponent } from './my-bookings.component';

describe('MyBookingsComponent', () => {
  it('shows a loading state and renders the owned booking page returned by the API', async () => {
    const bookings$ = new Subject<CustomerPagedResult<CustomerBookingSummary>>();
    const listBookings = vi.fn(() => bookings$.asObservable());
    const { fixture } = await setup(listBookings);

    expect(fixture.nativeElement.querySelector('.animate-pulse')).toBeTruthy();

    bookings$.next(pageResult([apiSummary()], 1, 5, 1));
    bookings$.complete();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Atithi Grand Pune');
    expect(text).toContain('WEB-1001');
    expect(text).toContain('Confirmed');
    expect(listBookings).toHaveBeenCalledWith({ status: null, page: 1, pageSize: 5 });
  });

  it('applies status filters and pagination to customer API calls', async () => {
    const listBookings = vi.fn(query => of(pageResult([
      apiSummary({
        bookingId: `booking-${query.page ?? 1}`,
        bookingNumber: `WEB-100${query.page ?? 1}`,
        bookingStatus: query.status ?? 'Confirmed',
      }),
    ], query.page ?? 1, 5, 12)));
    const { fixture } = await setup(listBookings);

    clickButton(fixture, 'Pending payment');
    await settle(fixture);

    expect(listBookings).toHaveBeenLastCalledWith({ status: 'PendingPayment', page: 1, pageSize: 5 });
    expect(fixture.nativeElement.textContent).toContain('Pending payment');

    clickButton(fixture, 'Next');
    await settle(fixture);

    expect(listBookings).toHaveBeenLastCalledWith({ status: 'PendingPayment', page: 2, pageSize: 5 });
    expect(fixture.nativeElement.textContent).toContain('Page 2 of 3');
  });

  it('renders empty and unauthorized states without leaking booking rows', async () => {
    const empty = await setup(vi.fn(() => of(pageResult([], 1, 5, 0))));
    expect(empty.fixture.nativeElement.textContent).toContain('No bookings here');

    const denied = await setup(vi.fn(() => throwError(() => ({ status: 403 }))));
    const text = denied.fixture.nativeElement.textContent as string;
    expect(text).toContain('Sign in with your customer account');
    expect(text).not.toContain('WEB-1001');
  });
});

async function setup(listBookings: ReturnType<typeof vi.fn>): Promise<{ fixture: ComponentFixture<MyBookingsComponent> }> {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [MyBookingsComponent],
    providers: [
      provideRouter([]),
      {
        provide: CustomerBookingApiService,
        useValue: { listBookings },
      },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(MyBookingsComponent);
  fixture.detectChanges();
  return { fixture };
}

async function settle(fixture: ComponentFixture<MyBookingsComponent>) {
  await fixture.whenStable();
  fixture.detectChanges();
}

function clickButton(fixture: ComponentFixture<MyBookingsComponent>, label: string) {
  const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
  const button = buttons.find(item => item.textContent?.includes(label));
  expect(button).toBeTruthy();
  button!.click();
  fixture.detectChanges();
}

function pageResult(
  items: CustomerBookingSummary[],
  page: number,
  pageSize: number,
  totalCount: number
): CustomerPagedResult<CustomerBookingSummary> {
  return { items, page, pageSize, totalCount };
}

function apiSummary(overrides: Partial<CustomerBookingSummary> = {}): CustomerBookingSummary {
  return {
    bookingId: 'booking-1',
    bookingNumber: 'WEB-1001',
    hotelId: 'hotel-1',
    hotelName: 'Atithi Grand Pune',
    roomTypeId: 'room-1',
    roomTypeName: 'Deluxe Room',
    checkInDate: '2026-06-10',
    checkoutDate: '2026-06-12',
    nights: 2,
    rooms: 1,
    guests: 2,
    bookingStatus: 'Confirmed',
    paymentStatus: 'Paid',
    currencyCode: 'INR',
    grandTotalAmount: 2360,
    paidAmount: 2360,
    balanceAmount: 0,
    refundDueAmount: 0,
    heroImageUrl: 'hotel.jpg',
    actions: [
      { action: 'Cancel', allowed: true },
      { action: 'Pay', allowed: false, reason: 'No balance is due.' },
    ],
    ...overrides,
  };
}
