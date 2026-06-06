import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { RoomStatusService } from '../../../core/services/room-status.service';
import { TranslationService } from '../../../core/services/translation.service';
import { RoomStatusDialogComponent } from './room-status-dialog.component';

describe('RoomStatusDialogComponent', () => {
  let fixture: ComponentFixture<RoomStatusDialogComponent>;
  let component: RoomStatusDialogComponent;
  let service: Record<string, SpyFn>;

  beforeEach(async () => {
    service = {
      updateRoomStatus: spy(() => of({
        roomId: 'room-1',
        hotelId: 'hotel-1',
        roomNumber: '101',
        occupancyStatus: 'Vacant',
        housekeepingStatus: 'Dirty',
        maintenanceStatus: 'None',
        operationalStatus: 'Active',
        isAvailableForBooking: true,
        isAssignmentEligible: false,
        assignmentEligibilityReason: 'Dirty rooms require manager override.',
      })),
    };

    await TestBed.configureTestingModule({
      imports: [RoomStatusDialogComponent],
      providers: [
        { provide: RoomStatusService, useValue: service },
        { provide: TranslationService, useValue: translationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomStatusDialogComponent);
    component = fixture.componentInstance;
    component.room = room();
    fixture.detectChanges();
  });

  it('requires at least one status change before saving', () => {
    component.save();

    expect(service['updateRoomStatus'].calls.length).toBe(0);
    expect(component.toast?.type).toBe('error');
  });

  it('rejects an invalid effective date range', () => {
    component.draft.housekeepingStatus = 'Dirty';
    component.draft.effectiveFrom = '2026-06-02';
    component.draft.effectiveTo = '2026-06-01';

    expect(component.validateDraft()).toBe('Effective to must be on or after effective from.');
  });

  it('posts a normalized status change request', () => {
    const saved: string[] = [];
    component.saved.subscribe(result => saved.push(result.housekeepingStatus));
    component.draft.housekeepingStatus = 'Dirty';
    component.draft.reason = ' Checkout cleaning ';

    component.save();

    expect(service['updateRoomStatus'].calls.length).toBe(1);
    expect(service['updateRoomStatus'].calls[0][0]).toBe('room-1');
    expect(service['updateRoomStatus'].calls[0][1]).toEqual({
      occupancyStatus: null,
      housekeepingStatus: 'Dirty',
      maintenanceStatus: null,
      operationalStatus: null,
      isAvailableForBooking: null,
      effectiveFrom: null,
      effectiveTo: null,
      reason: 'Checkout cleaning',
      allowDirtyOverride: false,
    });
    expect(saved).toEqual(['Dirty']);
  });
});

const translationService = {
  translate: (key: string) => key,
  translateOrDefault: (_key: string, fallback: string) => fallback,
};

function room() {
  return {
    roomId: 'room-1',
    hotelId: 'hotel-1',
    hotelName: 'Atithi Test Hotel',
    buildingId: 30,
    buildingName: 'Main Building',
    floorId: 40,
    floorName: 'First Floor',
    roomTypeId: 'type-1',
    roomTypeName: 'Deluxe',
    roomNumber: '101',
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
  };
}

type SpyFn = ((...args: unknown[]) => unknown) & { calls: unknown[][] };

function spy(implementation: (...args: unknown[]) => unknown): SpyFn {
  const fn = ((...args: unknown[]) => {
    fn.calls.push(args);
    return implementation(...args);
  }) as SpyFn;
  fn.calls = [];
  return fn;
}
