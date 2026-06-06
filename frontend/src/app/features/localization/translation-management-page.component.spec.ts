import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { LocalizationAdminService } from '../../core/services/localization-admin.service';
import { TranslationManagementPageComponent } from './translation-management-page.component';

describe('TranslationManagementPageComponent', () => {
  let fixture: ComponentFixture<TranslationManagementPageComponent>;
  let component: TranslationManagementPageComponent;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = {
      getMasterTranslation: vi.fn(() => of({ languageCode: 'mr-IN', roomTypeName: 'डिलक्स रूम' })),
      saveMasterTranslation: vi.fn(() => of({ languageCode: 'mr-IN', roomTypeName: 'डिलक्स रूम' })),
      getEntityTranslation: vi.fn(() => of({
        entityType: 'PaymentMethods',
        entityId: '1',
        fieldName: 'PaymentMethodName',
        languageCode: 'mr-IN',
        translatedValue: 'रोख',
      })),
      saveEntityTranslations: vi.fn(() => of([{
        entityType: 'PaymentMethods',
        entityId: '1',
        fieldName: 'PaymentMethodName',
        languageCode: 'mr-IN',
        translatedValue: 'रोख',
      }])),
    };

    await TestBed.configureTestingModule({
      imports: [TranslationManagementPageComponent],
      providers: [{ provide: LocalizationAdminService, useValue: service }],
    }).compileComponents();

    fixture = TestBed.createComponent(TranslationManagementPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('renders the translation management tool', () => {
    expect(fixture.nativeElement.textContent).toContain('Translation Management');
    expect(fixture.nativeElement.textContent).toContain('Room Type');
  });

  it('saves the selected master translation payload', () => {
    component.entityId.set('room-type-1');
    component.primaryValue.set('डिलक्स रूम');
    component.description.set('प्रशस्त खोली');

    component.saveMasterTranslation();

    expect(service['saveMasterTranslation']).toHaveBeenCalledWith('roomType', 'room-type-1', expect.objectContaining({
      languageCode: 'mr-IN',
      roomTypeName: 'डिलक्स रूम',
      description: 'प्रशस्त खोली',
    }));
    expect(component.statusMessage()).toBe('Translation saved.');
  });

  it('saves generic entity translations', () => {
    component.genericEntityId.set('1');
    component.genericValue.set('रोख');

    component.saveGenericTranslation();

    expect(service['saveEntityTranslations']).toHaveBeenCalledWith([expect.objectContaining({
      entityType: 'PaymentMethods',
      entityId: '1',
      fieldName: 'PaymentMethodName',
      languageCode: 'mr-IN',
      translatedValue: 'रोख',
    })]);
    expect(component.statusMessage()).toBe('Translation saved.');
  });
});
