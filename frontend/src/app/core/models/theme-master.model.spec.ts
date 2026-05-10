import type { CurrentTheme, ThemeLookups } from './theme-master.model';

describe('Theme Master models', () => {
  it('supports guided settings and current theme mapping shapes', () => {
    const lookups: ThemeLookups = {
      statuses: ['Active', 'Inactive'],
      fontFamilies: ['Raleway'],
      fontWeights: ['400'],
      fontSizes: ['14'],
      settingGuidance: [{ number: 1, key: 'site.background.color', label: 'Site background color', group: 'Header', type: 'Color', defaultValue: '#e0e0e0' }],
    };
    const current: CurrentTheme = {
      id: 'theme-1',
      themeName: 'Ocean Blue',
      titleText: 'Ocean Console',
      cssVariables: { '--atithi-header-background-color': '#004477' },
      assets: { siteLogoUrl: '/theme-assets/logo.png', faviconUrl: '/theme-assets/favicon.ico' },
      tileBackgrounds: { clients: { color: '#abcdef' } },
    };

    expect(lookups.settingGuidance[0].number).toBe(1);
    expect(current.cssVariables['--atithi-header-background-color']).toBe('#004477');
    expect(current.tileBackgrounds['clients'].color).toBe('#abcdef');
  });
});
