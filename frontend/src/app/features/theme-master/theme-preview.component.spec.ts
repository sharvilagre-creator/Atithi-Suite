import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TranslationService } from '../../core/services/translation.service';
import { ThemePreviewComponent } from './theme-preview.component';

describe('ThemePreviewComponent', () => {
  let fixture: ComponentFixture<ThemePreviewComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ThemePreviewComponent],
      providers: [{ provide: TranslationService, useValue: translationService() }],
    }).compileComponents();

    fixture = TestBed.createComponent(ThemePreviewComponent);
  });

  it('renders a representative preview with isolated theme variables', () => {
    fixture.componentInstance.theme = {
      id: 'theme-1',
      themeName: 'Ocean Blue',
      titleText: 'Ocean Console',
      cssVariables: {
        '--atithi-site-background-color': '#112233',
        '--atithi-header-background-color': '#004477',
        '--atithi-grid-row-alt-background-color': '#ddeeff',
      },
      assets: { siteLogoUrl: '/theme-assets/logo.png' },
      tileBackgrounds: {},
    };
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    const shell = fixture.nativeElement.querySelector('.theme-preview-shell') as HTMLElement;
    const logo = fixture.nativeElement.querySelector('.theme-preview-logo') as HTMLElement;

    expect(text).toContain('Ocean Console');
    expect(text).toContain('Theme Master');
    expect(shell.style.getPropertyValue('--preview-header-bg')).toBe('#004477');
    expect(shell.style.getPropertyValue('--preview-grid-row-alt-bg')).toBe('#ddeeff');
    expect(logo.style.backgroundImage).toContain('/theme-assets/logo.png');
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
