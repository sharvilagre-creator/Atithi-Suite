import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { createDefaultHotelWizardRequest } from '../../../core/models/hotel-property.model';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { BuildingListComponent } from './building-list.component';

describe('BuildingListComponent', () => {
  let fixture: ComponentFixture<BuildingListComponent>;
  let updateHotel: ReturnType<typeof vi.fn>;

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
    const draft = createDefaultHotelWizardRequest();
    draft.saveMode = 'Activate';
    draft.hotel.hotelCode = hotel.hotelCode;
    draft.hotel.hotelName = hotel.hotelName;
    draft.hotel.defaultCurrencyCode = 'INR';
    draft.hotel.timeZoneCode = 'Asia/Kolkata';
    draft.hotel.defaultLanguageCode = 'en-IN';
    draft.hotel.status = 'Active';
    draft.address.country = 'India';
    draft.buildings = [
      {
        id: 7,
        buildingCode: 'MAIN',
        buildingName: 'Main Tower',
        description: 'Primary block',
        displayOrder: 1,
        status: 'Active',
      },
    ];

    updateHotel = vi.fn(() =>
      of({ hotelId: hotel.hotelId, hotelCode: hotel.hotelCode, status: 'Active', recommendedNextStep: { label: '', route: '' } })
    );

    await TestBed.configureTestingModule({
      imports: [BuildingListComponent],
      providers: [
        {
          provide: HotelPropertyService,
          useValue: {
            listHotels: () => of({ items: [hotel], totalCount: 1, page: 1, pageSize: 100, size: 100 }),
            getHotel: () => of(draft),
            updateHotel,
          },
        },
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
    expect(component.editingBuildingKey).toBeNull();

    component.closeDialog();
    component.openDialog(component.filteredRows()[0]);
    expect(component.dialogOpen()).toBe(true);
    expect(component.editingBuildingKey).toEqual(
      expect.objectContaining({ hotelId: hotel.hotelId, id: 7, buildingCode: 'MAIN' })
    );
  });

  it('adds a building through the selected hotel aggregate', () => {
    const component = fixture.componentInstance;
    component.buildingDraft = {
      hotelId: hotel.hotelId,
      buildingCode: 'annex',
      buildingName: 'Annex Block',
      displayOrder: 2,
      status: 'Active',
    };

    component.saveBuilding();

    expect(updateHotel).toHaveBeenCalledWith(
      hotel.hotelId,
      expect.objectContaining({
        buildings: expect.arrayContaining([
          expect.objectContaining({ buildingCode: 'ANNEX', buildingName: 'Annex Block' }),
        ]),
      })
    );
  });

  it('deletes a building through the selected hotel aggregate', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const component = fixture.componentInstance;

    component.removeBuilding(component.filteredRows()[0]);

    expect(updateHotel).toHaveBeenCalledWith(
      hotel.hotelId,
      expect.objectContaining({
        buildings: [],
      })
    );
  });
});
