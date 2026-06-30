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
      getMasterTranslation: vi.fn(() => of({ languageCode: 'mr-IN', roomTypeName: 'Deluxe Room Localized' })),
      saveMasterTranslation: vi.fn(() => of({ languageCode: 'mr-IN', roomTypeName: 'Deluxe Room Localized' })),
      getEntityTranslation: vi.fn(() => of({
        entityType: 'PaymentMethods',
        entityId: '1',
        fieldName: 'PaymentMethodName',
        languageCode: 'mr-IN',
        translatedValue: 'Cash Localized',
      })),
      saveEntityTranslations: vi.fn(() => of([{
        entityType: 'PaymentMethods',
        entityId: '1',
        fieldName: 'PaymentMethodName',
        languageCode: 'mr-IN',
        translatedValue: 'Cash Localized',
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
    component.primaryValue.set('Deluxe Room Localized');
    component.description.set('Spacious localized room');
    component.seoTitle.set('Deluxe Room in Mumbai');
    component.seoDescription.set('Book a deluxe room with live availability.');

    component.saveMasterTranslation();

    expect(service['saveMasterTranslation']).toHaveBeenCalledWith('roomType', 'room-type-1', expect.objectContaining({
      languageCode: 'mr-IN',
      roomTypeName: 'Deluxe Room Localized',
      description: 'Spacious localized room',
      seoTitle: 'Deluxe Room in Mumbai',
      seoDescription: 'Book a deluxe room with live availability.',
    }));
    expect(component.statusMessage()).toBe('Translation saved.');
  });

  it('blocks invalid SEO metadata before saving a master translation', () => {
    component.entityId.set('room-type-1');
    component.primaryValue.set('Deluxe Room Localized');
    component.seoTitle.set('T'.repeat(component.seoTitleMaxLength + 1));

    component.saveMasterTranslation();
    fixture.detectChanges();

    expect(service['saveMasterTranslation']).not.toHaveBeenCalled();
    expect(component.statusMessage()).toBe('Fix SEO metadata before saving.');
    expect(fixture.nativeElement.textContent).toContain('characters or fewer');
  });

  it('saves generic entity translations', () => {
    component.genericEntityId.set('1');
    component.genericValue.set('Cash Localized');

    component.saveGenericTranslation();

    expect(service['saveEntityTranslations']).toHaveBeenCalledWith([expect.objectContaining({
      entityType: 'PaymentMethods',
      entityId: '1',
      fieldName: 'PaymentMethodName',
      languageCode: 'mr-IN',
      translatedValue: 'Cash Localized',
    })]);
    expect(component.statusMessage()).toBe('Translation saved.');
  });
});
