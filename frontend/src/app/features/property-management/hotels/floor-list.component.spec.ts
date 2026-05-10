import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { PropertyFloorListComponent } from './floor-list.component';

describe('PropertyFloorListComponent', () => {
  let fixture: ComponentFixture<PropertyFloorListComponent>;
  let createFloor: ReturnType<typeof vi.fn>;
  let updateFloor: ReturnType<typeof vi.fn>;
  let deleteFloor: ReturnType<typeof vi.fn>;

  const hotel = {
    hotelId: '11111111-1111-1111-1111-111111111111',
    hotelCode: 'HTL001',
    hotelName: 'Atithi Grand',
    propertyType: 'Hotel',
    starRating: 4,
    city: 'Pune',
    primaryPhone: '9999999999',
    primaryEmail: 'frontdesk@example.com',
    defaultCurrencyCode: 'INR',
    status: 'Active',
    isDefaultHotel: true,
    createdOnUtc: '2026-01-01T00:00:00Z',
  };

  const building = {
    id: 7,
    hotelId: hotel.hotelId,
    buildingCode: 'MAIN',
    buildingName: 'Main Tower',
    status: 'Active',
  };

  const floor = {
    id: 40,
    hotelId: hotel.hotelId,
    buildingId: building.id,
    buildingName: building.buildingName,
    floorCode: 'F01',
    floorName: 'First Floor',
    floorNumber: 1,
    description: 'Guest rooms',
    displayOrder: 1,
    status: 'Active',
  };

  beforeEach(async () => {
    createFloor = vi.fn(() => of(floor));
    updateFloor = vi.fn(() => of(null));
    deleteFloor = vi.fn(() => of(null));

    await TestBed.configureTestingModule({
      imports: [PropertyFloorListComponent],
      providers: [
        {
          provide: HotelPropertyService,
          useValue: {
            listHotels: () => of({ items: [hotel], totalCount: 1, page: 1, pageSize: 100, size: 100 }),
          },
        },
        {
          provide: RoomApiService,
          useValue: {
            listBuildings: () => of([building]),
            listFloors: () => of({ items: [floor], totalCount: 1, page: 1, pageSize: 500, size: 500 }),
            createFloor,
            updateFloor,
            deleteFloor,
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PropertyFloorListComponent);
    fixture.detectChanges();
  });

  it('lists floors with hotel and building names', () => {
    expect(fixture.componentInstance.filteredRows()).toEqual([
      expect.objectContaining({
        hotelName: 'Atithi Grand',
        buildingName: 'Main Tower',
        floorCode: 'F01',
        floorName: 'First Floor',
      }),
    ]);
  });

  it('filters floors by search, hotel, building, and status', () => {
    const component = fixture.componentInstance;
    const firstRow = component.filteredRows()[0];
    component.rows.set([
      firstRow,
      {
        ...firstRow,
        id: 41,
        hotelId: '22222222-2222-2222-2222-222222222222',
        hotelCode: 'HTL002',
        hotelName: 'Garden Inn',
        buildingId: 8,
        buildingName: 'Garden Wing',
        floorCode: 'PENT',
        floorName: 'Penthouse',
        floorNumber: 9,
        displayOrder: 9,
        status: 'Inactive',
        rowKey: '22222222-2222-2222-2222-222222222222:41',
      },
    ]);

    component.search.set('pent');
    expect(component.filteredRows().map(row => row.floorCode)).toEqual(['PENT']);

    component.search.set('');
    component.changeHotelFilter(hotel.hotelId);
    expect(component.filteredRows().map(row => row.floorCode)).toEqual(['F01']);

    component.changeHotelFilter('');
    component.buildingFilter.set(8);
    expect(component.filteredRows().map(row => row.floorCode)).toEqual(['PENT']);

    component.buildingFilter.set(0);
    component.statusFilter.set('Active');
    expect(component.filteredRows().map(row => row.floorCode)).toEqual(['F01']);
  });

  it('adds a floor for the selected hotel and building', () => {
    const component = fixture.componentInstance;
    component.floorDraft = {
      hotelId: hotel.hotelId,
      buildingId: building.id,
      floorCode: 'g',
      floorName: 'Ground Floor',
      floorNumber: 0,
      description: 'Lobby level',
      displayOrder: 0,
      status: 'Active',
    };

    component.saveFloor();

    expect(createFloor).toHaveBeenCalledWith(
      hotel.hotelId,
      expect.objectContaining({
        buildingId: building.id,
        floorCode: 'G',
        floorName: 'Ground Floor',
      })
    );
  });

  it('requires hotel, building, code, and name before saving', () => {
    const component = fixture.componentInstance;

    component.floorDraft = {
      hotelId: '',
      buildingId: 0,
      floorCode: '',
      floorName: '',
      floorNumber: null,
      description: '',
      displayOrder: 0,
      status: 'Active',
    };
    component.saveFloor();
    expect(component.toast()?.message).toBe('Hotel is required.');

    component.floorDraft.hotelId = hotel.hotelId;
    component.saveFloor();
    expect(component.toast()?.message).toBe('Building / Wing is required.');

    component.floorDraft.buildingId = building.id;
    component.saveFloor();
    expect(component.toast()?.message).toBe('Floor code and floor name are required.');
    expect(createFloor).not.toHaveBeenCalled();
  });

  it('edits and deletes an existing floor', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const component = fixture.componentInstance;
    const row = component.filteredRows()[0];

    component.openDialog(row);
    component.floorDraft.floorName = 'First Floor Updated';
    component.saveFloor();
    component.removeFloor(row);

    expect(updateFloor).toHaveBeenCalledWith(
      hotel.hotelId,
      row.id,
      expect.objectContaining({ floorName: 'First Floor Updated' })
    );
    expect(deleteFloor).toHaveBeenCalledWith(hotel.hotelId, row.id);
  });

  it('keeps the dialog open and preserves values when save fails', () => {
    createFloor.mockReturnValue(throwError(() => ({ error: { message: "Floor code 'G' already exists for this hotel." } })));
    const component = fixture.componentInstance;

    component.openDialog();
    component.floorDraft = {
      hotelId: hotel.hotelId,
      buildingId: building.id,
      floorCode: 'g',
      floorName: 'Ground Floor',
      floorNumber: 0,
      description: 'Lobby level',
      displayOrder: 0,
      status: 'Active',
    };
    component.saveFloor();

    expect(component.dialogOpen()).toBe(true);
    expect(component.floorDraft.floorCode).toBe('g');
    expect(component.toast()).toEqual(
      expect.objectContaining({
        message: "Floor code 'G' already exists for this hotel.",
        type: 'error',
      })
    );
  });

  it('shows backend delete errors', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    deleteFloor.mockReturnValue(throwError(() => ({ error: { message: 'Floor delete failed.' } })));
    const component = fixture.componentInstance;

    component.removeFloor(component.filteredRows()[0]);

    expect(component.toast()).toEqual(
      expect.objectContaining({
        message: 'Floor delete failed.',
        type: 'error',
      })
    );
  });
});
