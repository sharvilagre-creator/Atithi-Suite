import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { createDefaultHotelWizardRequest } from '../../../core/models/hotel-property.model';
import { HotelLookupService } from '../../../core/services/hotel-lookup.service';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { TranslationService } from '../../../core/services/translation.service';
import { HotelWizardComponent } from './hotel-wizard.component';

class FakeTranslationService {
  private readonly labels: Record<string, string> = {
    'hotelWizard.tab.basic': 'Basic Details',
    'hotelWizard.tab.address': 'Address & Contact',
    'hotelWizard.tab.operations': 'Operations & Policy',
    'hotelWizard.tab.billing': 'Billing & Tax',
    'hotelWizard.tab.sequences': 'Number Sequences',
    'hotelWizard.tab.amenities': 'Amenities & Media',
    'hotelWizard.tab.buildings': 'Buildings',
  };

  translate(key: string, params?: Record<string, string | number>) {
    return this.interpolate(this.labels[key] ?? key, params);
  }

  translateOrDefault(key: string | undefined, fallback: string, params?: Record<string, string | number>) {
    return this.interpolate(key ? this.labels[key] ?? fallback : fallback, params);
  }

  private interpolate(value: string, params?: Record<string, string | number>) {
    return Object.entries(params ?? {}).reduce(
      (message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)),
      value
    );
  }
}

describe('HotelWizardComponent Building Master', () => {
  let fixture: ComponentFixture<HotelWizardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HotelWizardComponent],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: () => null,
              },
            },
          },
        },
        {
          provide: HotelLookupService,
          useValue: {
            getPropertyTypes: () => of([{ id: '1', code: 'HOTEL', name: 'Hotel', status: 'Active' }]),
            getCurrencies: () => of([{ id: 'INR', code: 'INR', name: 'Indian Rupee', status: 'Active' }]),
            getTimeZones: () => of([{ id: '1', code: 'Asia/Kolkata', name: 'India', status: 'Active' }]),
            getPaymentMethods: () => of([{ id: '1', code: 'CASH', name: 'Cash', status: 'Active' }]),
            getTaxProfiles: () => of([]),
          },
        },
        {
          provide: HotelPropertyService,
          useValue: {
            createHotel: () => of({ hotelId: 'hotel-1', hotelCode: 'HTL001', status: 'Draft', recommendedNextStep: { label: '', route: '' } }),
            updateHotel: () => of({ hotelId: 'hotel-1', hotelCode: 'HTL001', status: 'Draft', recommendedNextStep: { label: '', route: '' } }),
            getHotel: () => of(createDefaultHotelWizardRequest()),
          },
        },
        { provide: TranslationService, useClass: FakeTranslationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(HotelWizardComponent);
    fixture.detectChanges();
  });

  it('renders the Buildings tab after Amenities & Media', () => {
    const labels = Array.from(fixture.nativeElement.querySelectorAll('.hotel-form-tabs button')).map(button =>
      (button as HTMLButtonElement).textContent?.trim()
    );

    expect(labels).toEqual([
      '1. Basic Details',
      '2. Address & Contact',
      '3. Operations & Policy',
      '4. Billing & Tax',
      '5. Number Sequences',
      '6. Amenities & Media',
      '7. Buildings',
    ]);
  });

  it('adds, edits, cancels, and deletes building rows', () => {
    const component = fixture.componentInstance;
    component.activeTab.set('buildings');
    component.draft.hotel.hotelName = 'Atithi Grand';
    component.buildingDraft = {
      buildingCode: 'main',
      buildingName: 'Main Building',
      description: 'Primary guest block',
      displayOrder: 1,
      status: 'Active',
    };

    component.saveBuilding();

    expect(component.draft.buildings).toEqual([
      {
        buildingCode: 'MAIN',
        buildingName: 'Main Building',
        description: 'Primary guest block',
        displayOrder: 1,
        status: 'Active',
      },
    ]);

    component.editBuilding(0);
    component.buildingDraft.buildingName = 'Main Building Updated';
    component.saveBuilding();
    expect(component.draft.buildings[0].buildingName).toBe('Main Building Updated');

    component.editBuilding(0);
    component.cancelBuildingEdit();
    expect(component.editingBuildingIndex).toBeNull();

    vi.spyOn(window, 'confirm').mockReturnValue(true);
    component.removeBuilding(0);
    expect(component.draft.buildings).toEqual([]);
  });

  it('shows validation messages for blank, malformed, and duplicate building rows', () => {
    const component = fixture.componentInstance;

    component.buildingDraft = { buildingCode: '', buildingName: '', displayOrder: 0, status: 'Active' };
    component.saveBuilding();
    expect(component.buildingMessage()).toContain('required');

    component.buildingDraft = { buildingCode: 'BAD CODE', buildingName: 'Bad Code', displayOrder: 0, status: 'Active' };
    component.saveBuilding();
    expect(component.buildingMessage()).toContain('uppercase letters');

    component.draft.buildings = [{ buildingCode: 'MAIN', buildingName: 'Main Building', displayOrder: 1, status: 'Active' }];
    component.buildingDraft = { buildingCode: 'main', buildingName: 'Duplicate', displayOrder: 2, status: 'Active' };
    component.saveBuilding();
    expect(component.buildingMessage()).toContain('unique');
  });

  it('returns to the hotel listing when cancelled', () => {
    const component = fixture.componentInstance;
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    component.cancel();

    expect(navigate).toHaveBeenCalledWith(['../'], expect.objectContaining({ relativeTo: expect.any(Object) }));
  });
});
