import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { BuildingListComponent } from './building-list.component';

class FakeTranslationService {
  translate(key: string) {
    return key;
  }

  translateOrDefault(_key: string | undefined, defaultValue: string, params?: Record<string, string | number>) {
    if (!params) return defaultValue;
    return Object.entries(params).reduce(
      (message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)),
      defaultValue
    );
  }
}

describe('BuildingListComponent', () => {
  let fixture: ComponentFixture<BuildingListComponent>;
  let listBuildings: ReturnType<typeof vi.fn>;
  let createBuilding: ReturnType<typeof vi.fn>;
  let updateBuilding: ReturnType<typeof vi.fn>;
  let deleteBuilding: ReturnType<typeof vi.fn>;

  const hotel = {
    hotelId: 'hotel-1',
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

  beforeEach(async () => {
    const buildings = [
      {
        id: 7,
        hotelId: hotel.hotelId,
        buildingCode: 'MAIN',
        buildingName: 'Main Tower',
        description: 'Primary block',
        displayOrder: 1,
        status: 'Active',
      },
    ];

    listBuildings = vi.fn(() => of(buildings));
    createBuilding = vi.fn(() => of({ ...buildings[0], id: 8, buildingCode: 'ANNEX', buildingName: 'Annex Block' }));
    updateBuilding = vi.fn(() => of(undefined));
    deleteBuilding = vi.fn(() => of(undefined));

    await TestBed.configureTestingModule({
      imports: [BuildingListComponent],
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
            listBuildings,
            createBuilding,
            updateBuilding,
            deleteBuilding,
          },
        },
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildingListComponent);
    fixture.detectChanges();
  });

  it('lists buildings from hotel drafts', () => {
    expect(fixture.componentInstance.filteredRows()).toEqual([
      expect.objectContaining({
        hotelName: 'Atithi Grand',
        buildingCode: 'MAIN',
        buildingName: 'Main Tower',
      }),
    ]);
  });

  it('opens add and edit building actions in a dialog', () => {
    const component = fixture.componentInstance;

    expect(fixture.nativeElement.querySelector('.building-editor')).toBeNull();

    component.openDialog();
    expect(component.dialogOpen()).toBe(true);
    expect(component.editingBuilding).toBeNull();

    component.closeDialog();
    component.openDialog(component.filteredRows()[0]);
    expect(component.dialogOpen()).toBe(true);
    expect(component.editingBuilding).toEqual(
      expect.objectContaining({ hotelId: hotel.hotelId, id: 7, buildingCode: 'MAIN' })
    );
  });

  it('adds a building through the room setup API', () => {
    const component = fixture.componentInstance;
    component.buildingDraft = {
      hotelId: hotel.hotelId,
      buildingCode: 'annex',
      buildingName: 'Annex Block',
      displayOrder: 2,
      status: 'Active',
    };

    component.saveBuilding();

    expect(createBuilding).toHaveBeenCalledWith(
      hotel.hotelId,
      expect.objectContaining({ buildingCode: 'ANNEX', buildingName: 'Annex Block' })
    );
  });

  it('deletes a building through the room setup API', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const component = fixture.componentInstance;

    component.removeBuilding(component.filteredRows()[0]);

    expect(deleteBuilding).toHaveBeenCalledWith(hotel.hotelId, 7);
  });
});
