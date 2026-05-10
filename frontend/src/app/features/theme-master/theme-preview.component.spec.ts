import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ThemePreviewComponent } from './theme-preview.component';

describe('ThemePreviewComponent', () => {
  let fixture: ComponentFixture<ThemePreviewComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ThemePreviewComponent],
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
