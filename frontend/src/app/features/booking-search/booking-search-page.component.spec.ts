import { convertToParamMap, ActivatedRoute, Router } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { of, Subject } from 'rxjs';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Room } from '../../core/models/customer-hotel.model';
import { BookingSearchComponent } from '../../shared/components/booking-search/booking-search.component';
import { BookingSearchPageComponent } from './booking-search-page.component';

describe('BookingSearchPageComponent', () => {
  it('hydrates query params and renders matching rooms', async () => {
    const { fixture } = await setup([roomMock()], {
      destination: 'Mumbai',
      checkIn: '2026-06-01',
      checkOut: '2026-06-04',
      guests: '3',
      rooms: '2',
    });

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Mumbai stays');
    expect(text).toContain('3 guests - 2 rooms');
    expect(text).toContain('Deluxe Room');
  });

  it('renders the empty state when no rooms match', async () => {
    const { fixture } = await setup([], { destination: 'Delhi' });

    expect(fixture.nativeElement.textContent).toContain('No rooms found');
  });

  it('renders loading state while public search is pending', async () => {
    const pending = new Subject<Room[]>();
    const { fixture } = await setup(pending, { destination: 'Mumbai' });

    expect(fixture.nativeElement.querySelectorAll('.animate-pulse').length).toBeGreaterThan(0);

    pending.next([roomMock()]);
    pending.complete();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Deluxe Room');
  });

  it('shows validation messaging before navigating a bad search', async () => {
    const { fixture, router } = await setup([roomMock()], {});
    const search = fixture.debugElement.query(By.directive(BookingSearchComponent)).componentInstance as BookingSearchComponent;

    search.form.patchValue({ checkIn: '2026-06-04', checkOut: '2026-06-01' });
    search.submit();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Check-out must be after check-in');
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('stores a booking draft when Book Now is selected', async () => {
    const { fixture, draftService, hotelService } = await setup([roomMock()], { guests: '3', rooms: '2' });

    fixture.componentInstance.bookRoom(roomMock());

    expect(hotelService.createDraft).toHaveBeenCalledWith(roomMock(), expect.objectContaining({ guests: 3, rooms: 2 }));
    expect(draftService.addRoomLine).toHaveBeenCalled();
  });

  it('does not create a draft from stale catalog room results', async () => {
    const { fixture, draftService, hotelService, router } = await setup([roomMock()], { guests: '3', rooms: '2' });

    fixture.componentInstance.bookRoom(catalogRoomMock());

    expect(hotelService.createDraft).not.toHaveBeenCalled();
    expect(draftService.addRoomLine).not.toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/booking-search'], {
      queryParams: expect.objectContaining({ guests: 3, rooms: 2 }),
    });
  });

  it('keeps search results present across desktop, tablet, and mobile widths', async () => {
    const { fixture } = await setup([roomMock()], { destination: 'Mumbai' });

    verifyResponsiveSurface(fixture, ['Mumbai stays', 'Deluxe Room']);
  });
});

async function setup(rooms: Room[] | Subject<Room[]>, queryParams: Record<string, string>) {
  TestBed.resetTestingModule();
  const draftService = { addRoomLine: vi.fn() };
  const rooms$ = Array.isArray(rooms) ? of(rooms) : rooms.asObservable();
  const hotelService = {
    getDefaultSearch: () => ({ destination: 'Mumbai', checkIn: '2026-06-01', checkOut: '2026-06-03', guests: 2, rooms: 1, promoCode: '' }),
    searchRooms: vi.fn(() => rooms$),
    createDraft: vi.fn(() => ({ hotelId: 'hotel-1', hotelName: 'Sai Dwarka Ashirwad', roomTypeId: 'deluxe-room', roomTypeName: 'Deluxe Room', checkIn: '2026-06-01', checkOut: '2026-06-03', guestCount: 2, basePricePerNight: 9800 })),
  };
  const router = { navigate: vi.fn() };

  await TestBed.configureTestingModule({
    imports: [BookingSearchPageComponent],
    providers: [
      { provide: ActivatedRoute, useValue: { queryParamMap: of(convertToParamMap(queryParams)) } },
      { provide: Router, useValue: router },
      { provide: LuxuryHotelService, useValue: hotelService },
      { provide: BookingDraftService, useValue: draftService },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(BookingSearchPageComponent);
  fixture.detectChanges();
  return { fixture, draftService, router, hotelService };
}

function roomMock(): Room {
  return {
    roomTypeId: 'deluxe-room',
    hotelId: 'hotel-1',
    slug: 'deluxe-room',
    name: 'Deluxe Room',
    description: 'Room',
    maxGuests: 2,
    basePricePerNight: 9800,
    imageUrls: ['room.jpg'],
    isActive: true,
    sizeSqFt: 260,
    bedType: 'King',
    availableRooms: 2,
    ratePlanId: 'rate-flex',
    ratePlanName: 'Flexible Web Rate',
    availabilityOptionId: 'option-deluxe',
    quoteId: 'quote-deluxe',
    features: ['Rain shower'],
    refundable: true,
    breakfastIncluded: false,
    longDescription: 'Long room',
    capacityLabel: 'Up to 2 guests',
    policies: ['Policy'],
    gallery: ['room.jpg'],
  };
}

function catalogRoomMock(): Room {
  return {
    ...roomMock(),
    ratePlanId: undefined,
    ratePlanName: undefined,
    availabilityOptionId: undefined,
    quoteId: undefined,
  };
}

function verifyResponsiveSurface(fixture: ComponentFixture<BookingSearchPageComponent>, snippets: string[]) {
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
