import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { DeparturesPageComponent } from './departures-page.component';
import { BookingPaymentService } from '../../core/services/booking-payment.service';
import { CheckoutInvoiceService } from '../../core/services/checkout-invoice.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { RoomApiService } from '../../core/services/room-api.service';

describe('DeparturesPageComponent', () => {
  let fixture: ComponentFixture<DeparturesPageComponent>;
  let component: DeparturesPageComponent;
  let checkoutApi: { departures: ReturnType<typeof vi.fn> };
  let roomApi: { listRooms: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    checkoutApi = { departures: vi.fn() };
    roomApi = { listRooms: vi.fn() };
    checkoutApi.departures.mockReturnValue(of({
      hotelId: 'hotel-1',
      departureDate: '2026-06-04',
      totalCount: 1,
      pageNumber: 1,
      pageSize: 100,
      items: [{
        bookingId: 'booking-1',
        bookingNumber: 'BK-000777',
        guestName: 'Asha Patel',
        roomNumber: '101',
        roomTypeName: 'Deluxe',
        bedTypeName: '',
        checkInDate: '2026-06-01',
        checkoutDate: '2026-06-04',
        nights: 3,
        folioTotal: 12000,
        paidAmount: 9000,
        balanceAmount: 3000,
        paymentStatus: 'PartiallyPaid',
        folioStatus: 'Open',
        bookingStatus: 'CheckedIn',
        currencyCode: 'INR',
        canCheckout: false,
        bookingRowVersion: 'rv-booking',
        folioRowVersion: 'rv-folio',
      }],
    }));
    roomApi.listRooms.mockReturnValue(of({
      items: [{
        roomId: 'room-1',
        hotelId: 'hotel-1',
        hotelName: 'Sunshine Grand',
        buildingId: 1,
        buildingName: 'Main',
        floorId: 1,
        floorName: 'First',
        roomTypeId: 'type-1',
        roomTypeName: 'Deluxe',
        roomNumber: '101',
        bedTypeName: 'Queen Bed',
        smokingAllowed: false,
        extraBedAllowed: false,
        maxExtraBeds: 0,
        occupancyStatus: 'Vacant',
        housekeepingStatus: 'Clean',
        maintenanceStatus: 'None',
        operationalStatus: 'Active',
        isAvailableForBooking: true,
        isFeatured: false,
        displayOrder: 1,
      }],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 500,
    }));

    await TestBed.configureTestingModule({
      imports: [DeparturesPageComponent],
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: { get: () => null } } } },
        { provide: CheckoutInvoiceService, useValue: checkoutApi },
        { provide: RateInventoryService, useValue: { listHotels: () => of([{ id: 'hotel-1', name: 'Sunshine Grand' }]) } },
        { provide: RoomApiService, useValue: roomApi },
        { provide: BookingPaymentService, useValue: { summary: () => of({ bookingId: 'booking-1' }), receipt: () => of({}) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DeparturesPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads departures for the first hotel and selected date', () => {
    expect(component.rows).toHaveLength(1);
    expect(component.totalCount).toBe(1);
    expect(fixture.nativeElement.textContent).toContain('Deluxe | Queen Bed');
    expect(checkoutApi.departures).toHaveBeenCalledWith('hotel-1', expect.objectContaining({
      departureDate: component.departureDate,
      bookingStatus: 'CheckedIn',
      paymentStatus: '',
      folioStatus: '',
      balanceStatus: '',
      search: '',
      pageNumber: 1,
      pageSize: 20,
    }));
  });

  it('applies ready and checked-out quick filters', () => {
    component.setBalance('Ready');
    expect(checkoutApi.departures).toHaveBeenCalledWith('hotel-1', expect.objectContaining({ balanceStatus: 'Ready' }));

    component.showCheckedOut();
    expect(component.bookingStatus).toBe('CheckedOut');
    expect(component.balanceStatus).toBe('');
  });

  it('shows API errors without keeping stale loading state', () => {
    checkoutApi.departures.mockReturnValue(throwError(() => ({ error: { message: 'No departures' } })));

    component.load();

    expect(component.loading).toBe(false);
    expect(component.errorMessage).toBe('No departures');
  });
});
