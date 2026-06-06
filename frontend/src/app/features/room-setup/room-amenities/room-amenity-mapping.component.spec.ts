import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { of } from 'rxjs';
import { AmenityMasterService } from '../../../core/services/amenity-master.service';
import { RoomAmenityMappingComponent } from './room-amenity-mapping.component';

describe('RoomAmenityMappingComponent', () => {
  let fixture: ComponentFixture<RoomAmenityMappingComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RoomAmenityMappingComponent],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { queryParamMap: of(convertToParamMap({})) },
        },
        {
          provide: Router,
          useValue: { navigate: spy(() => Promise.resolve(true)) },
        },
        {
          provide: AmenityMasterService,
          useValue: {
            getRoomTargets: spy(() => of([])),
            listAmenities: spy(() => of(page([]))),
            listRoomAmenities: spy(() => of(page([]))),
            saveRoomAmenities: spy(() => of(null)),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomAmenityMappingComponent);
    fixture.detectChanges();
  });

  it('reuses the room-mode amenity assignment screen', () => {
    const assignment = fixture.nativeElement.querySelector('app-amenity-assignment-screen');

    expect(assignment).not.toBeNull();
    expect(assignment.getAttribute('mode')).toBe('room');
  });
});

function page<T>(items: T[]) {
  return { items, totalCount: items.length, page: 1, size: 100, pageSize: 100 };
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
