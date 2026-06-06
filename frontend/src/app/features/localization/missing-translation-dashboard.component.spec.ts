import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import { LocalizationAdminService } from '../../core/services/localization-admin.service';
import { MissingTranslationDashboardComponent } from './missing-translation-dashboard.component';

describe('MissingTranslationDashboardComponent', () => {
  let fixture: ComponentFixture<MissingTranslationDashboardComponent>;
  let component: MissingTranslationDashboardComponent;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = {
      getMissingTranslations: vi.fn(() => of({
        items: [{
          id: 'missing-1',
          languageCode: 'mr-IN',
          resourceType: 'DocumentLabel',
          resourceKey: 'checkout.invoice.title',
          moduleName: 'Checkout',
          requestedOnUtc: new Date('2026-05-31T10:00:00Z').toISOString(),
        }],
        totalCount: 1,
        page: 1,
        pageSize: 50,
      })),
      invalidateCache: vi.fn(() => of({
        scope: 'MenuTranslations',
        languageCode: 'mr-IN',
        key: null,
        removedCount: 2,
        invalidatedOnUtc: new Date('2026-05-31T10:01:00Z').toISOString(),
      })),
    };

    await TestBed.configureTestingModule({
      imports: [MissingTranslationDashboardComponent],
      providers: [
        { provide: LocalizationAdminService, useValue: service },
        { provide: TranslationService, useValue: translationService() },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(MissingTranslationDashboardComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('renders missing translation records from the admin service', () => {
    expect(fixture.nativeElement.textContent).toContain('Missing Translations');
    expect(fixture.nativeElement.textContent).toContain('checkout.invoice.title');
    expect(service['getMissingTranslations']).toHaveBeenCalledWith(expect.objectContaining({
      languageCode: 'mr-IN',
      pageSize: 50,
    }));
  });

  it('reloads logs with selected filters', () => {
    component.resourceType.set('Menu');
    component.moduleName.set('Navigation');
    component.search.set('dashboard');

    component.load();

    expect(service['getMissingTranslations']).toHaveBeenLastCalledWith(expect.objectContaining({
      resourceType: 'Menu',
      moduleName: 'Navigation',
      search: 'dashboard',
    }));
  });

  it('invalidates the selected cache scope and refreshes the list', () => {
    component.cacheScope.set('MasterTranslations');
    component.cacheLanguage.set('mr-IN');

    component.invalidateCache();

    expect(service['invalidateCache']).toHaveBeenCalledWith({
      scope: 'MasterTranslations',
      languageCode: 'mr-IN',
    });
    expect(component.statusMessage()).toBe('Updated.');
    expect(service['getMissingTranslations']).toHaveBeenCalledTimes(2);
  });
});

function translationService() {
  return {
    translate: (key: string, params?: Record<string, string | number>) =>
      Object.entries(params ?? {}).reduce((message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)), key),
    translateOrDefault: (_key: string | undefined, fallback: string, params?: Record<string, string | number>) =>
      Object.entries(params ?? {}).reduce((message, [key, replacement]) => message.replaceAll(`{${key}}`, String(replacement)), fallback),
  };
}
