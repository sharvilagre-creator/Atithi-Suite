import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import { ThemeMasterService } from '../../core/services/theme-master.service';
import { ThemeMasterPageComponent } from './theme-master-page.component';

describe('ThemeMasterPageComponent', () => {
  let fixture: ComponentFixture<ThemeMasterPageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = themeMasterService();
    await TestBed.configureTestingModule({
      imports: [ThemeMasterPageComponent],
      providers: [
        { provide: ThemeMasterService, useValue: service },
        { provide: TranslationService, useValue: translationService() },
        { provide: ActivatedRoute, useValue: routeStub() },
        { provide: Router, useValue: { navigate: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ThemeMasterPageComponent);
    fixture.detectChanges();
  });

  it('renders Theme Master grid columns and row actions', () => {
    const headers = Array.from(fixture.nativeElement.querySelectorAll('th') as NodeListOf<HTMLElement>).map(item =>
      item.textContent.trim()
    );
    const text = fixture.nativeElement.textContent as string;

    expect(headers).toEqual(['Code', 'Name', 'Status', 'Current', 'Manage']);
    expect(text).toContain('Ocean Blue');
    expect(text).toContain('Preview');
    expect(text).toContain('Edit');
    expect(text).toContain('Set Current');
    expect(text).toContain('Delete');
  });

  it('does not render or call delete for the built-in default theme', () => {
    fixture.componentInstance.rows = [
      {
        id: '11111111-1111-1111-1111-111111111115',
        themeName: 'Default',
        status: 'Active',
        isCurrent: false,
        modifiedOnUtc: null,
      },
    ];
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Default');
    expect(text).not.toContain('Delete');

    fixture.componentInstance.remove(fixture.componentInstance.rows[0]);

    expect(service['deleteTheme']).not.toHaveBeenCalled();
  });

  it('opens the Theme Master dialog for new themes', () => {
    fixture.componentInstance.openCreate();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Theme Name');
    expect(text).toContain('Site background color');
  });

  it('selects the current theme and refreshes the applied theme', () => {
    fixture.componentInstance.selectCurrent(fixture.componentInstance.rows[0]);

    expect(service['selectCurrentTheme']).toHaveBeenCalledWith('theme-1');
    expect(service['getCurrentTheme']).toHaveBeenCalled();
    expect(service['listThemes']).toHaveBeenCalledTimes(2);
  });

  it('clears filters and reloads the list', () => {
    const component = fixture.componentInstance;
    component.search = 'ocean';
    component.status = 'Active';
    component.sort = 'status';
    component.page = 3;

    component.clearFilters();

    expect(component.search).toBe('');
    expect(component.status).toBe('');
    expect(component.sort).toBe('name');
    expect(component.page).toBe(1);
    expect(service['listThemes']).toHaveBeenCalledTimes(2);
  });

  it('loads preview without applying the live current theme', () => {
    fixture.componentInstance.preview(fixture.componentInstance.rows[0]);

    expect(service['getThemePreview']).toHaveBeenCalledWith('theme-1');
    expect(service['getCurrentTheme']).not.toHaveBeenCalled();
    expect(fixture.componentInstance.previewOpen).toBe(true);
  });

  it('creates active themes without setting them current', () => {
    fixture.componentInstance.save({
      themeName: 'New Professional Theme',
      status: 'Active',
      settings: [{ key: 'site.background.color', value: '#ffffff' }],
    });

    expect(service['createTheme']).toHaveBeenCalledWith({
      themeName: 'New Professional Theme',
      status: 'Active',
      settings: [{ key: 'site.background.color', value: '#ffffff' }],
    });
    expect(service['selectCurrentTheme']).not.toHaveBeenCalled();
    expect(service['getCurrentTheme']).not.toHaveBeenCalled();
    expect(service['listThemes']).toHaveBeenCalledTimes(2);
  });
});

function routeStub(params: Record<string, string> = {}) {
  return { snapshot: { queryParamMap: convertToParamMap(params) } };
}

function translationService() {
  return {
    translate: (key: string, params?: Record<string, string | number>) => interpolate(key, params),
    translateOrDefault: (_key: string | undefined, fallback: string, params?: Record<string, string | number>) =>
      interpolate(fallback, params),
  };
}

function interpolate(value: string, params?: Record<string, string | number>) {
  return Object.entries(params ?? {}).reduce((message, [key, replacement]) => message.replaceAll(`{${key}}`, String(replacement)), value);
}

function themeMasterService() {
  return {
    getLookups: vi.fn(() =>
      of({
        statuses: ['Active', 'Inactive'],
        fontFamilies: ['Raleway'],
        fontWeights: ['400'],
        fontSizes: ['14'],
        settingGuidance: [
          {
            number: 1,
            key: 'site.background.color',
            label: 'Site background color',
            group: 'Header',
            type: 'Color',
            defaultValue: '#e0e0e0',
          },
        ],
      })
    ),
    listThemes: vi.fn(() =>
      of({
        items: [
          {
            id: 'theme-1',
            themeName: 'Ocean Blue',
            status: 'Active',
            isCurrent: false,
            modifiedOnUtc: null,
          },
        ],
        totalCount: 1,
        page: 1,
        size: 20,
        pageSize: 20,
      })
    ),
    getTheme: vi.fn(() => of({})),
    createTheme: vi.fn(() => of({ id: 'theme-2', themeName: 'New Professional Theme', status: 'Active' })),
    updateTheme: vi.fn(() => of(null)),
    deleteTheme: vi.fn(() => of(null)),
    changeThemeStatus: vi.fn(() => of(null)),
    selectCurrentTheme: vi.fn(() => of(null)),
    getCurrentTheme: vi.fn(() => of({})),
    getThemePreview: vi.fn(() =>
      of({
        id: 'theme-1',
        themeName: 'Ocean Blue',
        titleText: 'Ocean Console',
        cssVariables: {},
        assets: {},
        tileBackgrounds: {},
      })
    ),
    uploadThemeAsset: vi.fn(() => of({})),
  };
}
