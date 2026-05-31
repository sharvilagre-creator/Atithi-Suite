import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslationService } from '../../core/services/translation.service';
import { ThemeMasterDialogComponent } from './theme-master-dialog.component';

describe('ThemeMasterDialogComponent', () => {
  let fixture: ComponentFixture<ThemeMasterDialogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ThemeMasterDialogComponent],
      providers: [{ provide: TranslationService, useValue: translationService() }],
    }).compileComponents();

    fixture = TestBed.createComponent(ThemeMasterDialogComponent);
    fixture.componentRef.setInput('lookups', {
      statuses: ['Active', 'Inactive'],
      fontFamilies: ['Raleway', 'Arial'],
      fontWeights: ['400', '600'],
      fontSizes: ['14', '18'],
      settingGuidance: [
        { number: 1, key: 'site.background.color', label: 'Site background color', group: 'Header', type: 'Color', defaultValue: '#e0e0e0' },
        { number: 5, key: 'header.font', label: 'Header font style', group: 'Header', type: 'FontGroup', defaultValue: '{"family":"Raleway","size":"18","weight":"400","color":"#ffffff"}' },
        { number: 31, key: 'branding.favicon', label: 'Title image or favicon', group: 'Branding', type: 'Asset', defaultValue: '/favicon.ico' },
        { number: 32, key: 'branding.titleText', label: 'Browser or application title text', group: 'Branding', type: 'Text', defaultValue: 'Atithi Suite' },
      ],
    });
    fixture.detectChanges();
  });

  it('renders guided theme fields and disables asset upload before save', () => {
    let text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Theme Content Guidance');
    expect(text).toContain('1. Site background color');
    expect(text).toContain('5. Header font style');

    fixture.componentInstance.selectGroup('Branding');
    fixture.detectChanges();
    text = fixture.nativeElement.textContent as string;
    const fileInput = fixture.nativeElement.querySelector('input[type="file"]') as HTMLInputElement;

    expect(text).toContain('31. Title image or favicon');
    expect(text).toContain('32. Browser or application title text');
    expect(fileInput.disabled).toBe(true);
  });

  it('emits a save request with edited settings', () => {
    const component = fixture.componentInstance;
    const save = vi.spyOn(component.saveTheme, 'emit');

    component.themeName = 'Ocean Blue';
    component.status = 'Active';
    component.setSettingValue(component.settings[0], '#112233');
    component.submit();

    expect(save).toHaveBeenCalledWith(
      expect.objectContaining({
        themeName: 'Ocean Blue',
        status: 'Active',
        settings: expect.arrayContaining([expect.objectContaining({ key: 'site.background.color', value: '#112233' })]),
      })
    );
  });

  it('shows server field errors without clearing the draft', () => {
    fixture.componentInstance.themeName = 'Ocean Blue';
    fixture.componentInstance.fieldErrors = { themeName: ['Theme name already exists.'] };
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Theme name already exists.');
    expect(fixture.componentInstance.themeName).toBe('Ocean Blue');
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
