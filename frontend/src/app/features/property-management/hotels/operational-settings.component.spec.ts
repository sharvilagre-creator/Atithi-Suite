import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, of, throwError } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { HotelOperationalSettingsService } from '../../../core/services/hotel-operational-settings.service';
import { OperationalSettingsComponent } from './operational-settings.component';
import type { HotelOperationalSettingsRow } from '../../../core/models/hotel-operational-settings.model';

describe('OperationalSettingsComponent', () => {
  let fixture: ComponentFixture<OperationalSettingsComponent>;
  let createResult$: Observable<HotelOperationalSettingsRow>;

  const hotel = {
    hotelId: 'hotel-1',
    hotelCode: 'HTL001',
    hotelName: 'Atithi Grand',
    defaultCurrencyCode: 'INR',
    status: 'Active',
    isDefaultHotel: false,
    createdOnUtc: '2026-05-05T00:00:00Z',
  };

  const row = {
    id: 'setting-1',
    hotelId: 'hotel-1',
    hotelCode: 'HTL001',
    hotelName: 'Atithi Grand',
    defaultCheckInTime: '14:00',
    defaultCheckoutTime: '11:00',
    earlyCheckInAllowed: false,
    lateCheckoutAllowed: false,
    minimumBookingNights: 1,
    maximumBookingNights: 30,
    advanceBookingDays: 365,
    sameDayBookingAllowed: true,
    autoRoomAssignment: true,
    overbookingAllowed: false,
    housekeepingRequiredBeforeCheckIn: true,
    defaultRoomStatusOnCheckout: 'Dirty',
    status: 'Active',
  };

  beforeEach(async () => {
    createResult$ = of(row);

    await TestBed.configureTestingModule({
      imports: [OperationalSettingsComponent],
      providers: [
        {
          provide: HotelOperationalSettingsService,
          useValue: {
            listSettings: () => of({ items: [row], totalCount: 1, page: 1, pageSize: 8, size: 8 }),
            createSetting: () => createResult$,
            updateSetting: () => of(row),
            deleteSetting: () => of(void 0),
          },
        },
        {
          provide: HotelPropertyService,
          useValue: {
            listHotels: () => of({ items: [hotel], totalCount: 1, page: 1, pageSize: 100, size: 100 }),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(OperationalSettingsComponent);
    fixture.detectChanges();
  });

  it('renders required grid columns and row values', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Hotel Name');
    expect(text).toContain('Check-in Time');
    expect(text).toContain('Checkout Time');
    expect(text).toContain('Minimum Nights');
    expect(text).toContain('Maximum Nights');
    expect(text).toContain('Same Day Booking');
    expect(text).toContain('Overbooking Allowed');
    expect(text).toContain('Auto Room Assignment');
    expect(text).toContain('Default Checkout Room Status');
    expect(text).toContain('Atithi Grand');
    expect(text).toContain('Dirty');
  });

  it('opens add dialog with recommended defaults', () => {
    const add = Array.from(fixture.nativeElement.querySelectorAll('button')).find(
      item => (item as HTMLButtonElement).textContent?.trim() === 'Add Setting'
    ) as HTMLButtonElement;

    add.click();
    fixture.detectChanges();

    const checkIn = fixture.nativeElement.querySelector('input[formcontrolname="defaultCheckInTime"]') as HTMLInputElement;
    const checkout = fixture.nativeElement.querySelector('input[formcontrolname="defaultCheckoutTime"]') as HTMLInputElement;
    const minimum = fixture.nativeElement.querySelector('input[formcontrolname="minimumBookingNights"]') as HTMLInputElement;

    expect(checkIn.value).toBe('14:00');
    expect(checkout.value).toBe('11:00');
    expect(minimum.value).toBe('1');
  });

  it('shows save errors without closing dialog', () => {
    createResult$ = throwError(() => ({ error: { message: 'Duplicate hotel setting.' } }));
    fixture.componentInstance.openDialog();
    fixture.detectChanges();

    fixture.componentInstance.saveSetting({
      hotelId: 'hotel-1',
      defaultCheckInTime: '14:00',
      defaultCheckoutTime: '11:00',
      earlyCheckInAllowed: false,
      lateCheckoutAllowed: false,
      minimumBookingNights: 1,
      maximumBookingNights: null,
      advanceBookingDays: null,
      sameDayBookingAllowed: true,
      autoRoomAssignment: true,
      overbookingAllowed: false,
      housekeepingRequiredBeforeCheckIn: true,
      defaultRoomStatusOnCheckout: 'Dirty',
      status: 'Active',
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Duplicate hotel setting.');
    expect(fixture.componentInstance.dialogOpen()).toBe(true);
  });
});
