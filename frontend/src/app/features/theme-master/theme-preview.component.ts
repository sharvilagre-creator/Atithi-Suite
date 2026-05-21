import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';
import type { CurrentTheme } from '../../core/models/theme-master.model';

@Component({
  selector: 'app-theme-preview',
  standalone: true,
  imports: [CommonModule],
  template: `
    <section class="theme-preview-shell" [ngStyle]="previewStyles">
      <header class="theme-preview-header">
        <section class="theme-preview-logo" [style.background-image]="logoImage"></section>
        <span>{{ theme?.titleText || 'Atithi Suite' }}</span>
      </header>
      <section class="theme-preview-body">
        <aside class="theme-preview-nav">
          <a>Home</a>
          <a>Settings</a>
          <a>Theme Master</a>
        </aside>
        <main class="theme-preview-main">
          <section class="theme-preview-card">
            <h4>Theme Master</h4>
            <label>Name</label>
            <input value="Classic Green" readonly />
            <table>
              <thead><tr><th>Code</th><th>Name</th><th>Status</th></tr></thead>
              <tbody>
                <tr><td>001</td><td>Classic Green</td><td>Active</td></tr>
                <tr><td>002</td><td>Warm Desk</td><td>Inactive</td></tr>
              </tbody>
            </table>
          </section>
        </main>
      </section>
    </section>
  `,
  styles: [
    `
      .theme-preview-shell {
        width: 100%;
        min-height: 420px;
        border: 1px solid #9ca3af;
        background: var(--preview-site-bg, #e0e0e0);
        color: #111827;
        overflow: hidden;
      }

      .theme-preview-header {
        display: flex;
        align-items: center;
        gap: 14px;
        min-height: 58px;
        padding: 0 18px;
        background: var(--preview-header-bg, #062c55);
        color: var(--preview-header-color, #fff);
        font-family: var(--preview-header-font, Raleway, Arial, sans-serif);
        font-size: var(--preview-header-size, 18px);
        font-weight: var(--preview-header-weight, 400);
      }

      .theme-preview-logo {
        width: 120px;
        height: 42px;
        background: center / contain no-repeat;
      }

      .theme-preview-body {
        display: grid;
        grid-template-columns: 190px 1fr;
        min-height: 360px;
      }

      .theme-preview-nav {
        display: grid;
        align-content: start;
        gap: 1px;
        padding: 14px;
        background: var(--preview-menu-bg, #e0e0e0);
      }

      .theme-preview-nav a {
        padding: 11px 10px;
        color: var(--preview-menu-color, #606060);
        font-family: var(--preview-menu-font, Raleway, Arial, sans-serif);
        font-size: var(--preview-menu-size, 14px);
        font-weight: var(--preview-menu-weight, 400);
      }

      .theme-preview-main {
        padding: 16px;
        background: var(--preview-site-bg, #e0e0e0);
      }

      .theme-preview-card {
        border: 1px solid #a7a7a7;
        background: #fff;
      }

      .theme-preview-card h4 {
        margin: 0;
        padding: 12px;
        background: var(--preview-header-bg, #062c55);
        color: var(--preview-form-header-color, #fff);
        font-family: var(--preview-form-header-font, Raleway, Arial, sans-serif);
        font-size: var(--preview-form-header-size, 18px);
        font-weight: var(--preview-form-header-weight, 600);
      }

      .theme-preview-card label {
        display: block;
        padding: 14px 12px 4px;
        color: var(--preview-form-label-color, #000);
      }

      .theme-preview-card input {
        width: calc(100% - 24px);
        height: 34px;
        margin: 0 12px 14px;
        border: 1px solid var(--preview-control-border, #a9a9a9);
        background: var(--preview-control-bg, #fff);
        color: var(--preview-control-color, #282422);
      }

      .theme-preview-card table {
        width: calc(100% - 24px);
        margin: 0 12px 14px;
        border-collapse: collapse;
      }

      .theme-preview-card th {
        padding: 9px;
        background: var(--preview-grid-header-bg, #062c55);
        color: var(--preview-grid-header-color, #062c55);
        text-align: left;
      }

      .theme-preview-card td {
        padding: 9px;
        background: var(--preview-grid-row-bg, #eee);
        border-bottom: 1px solid #a7a7a7;
      }

      .theme-preview-card tr:nth-child(even) td {
        background: var(--preview-grid-row-alt-bg, #e0e0e0);
      }
    `,
  ],
})
export class ThemePreviewComponent {
  @Input() theme: CurrentTheme | null = null;

  get previewStyles() {
    const vars = this.theme?.cssVariables ?? {};
    return {
      '--preview-site-bg': vars['--atithi-site-background-color'] ?? '#EEF2F6',
      '--preview-header-bg': vars['--atithi-header-background-color'] ?? '#062c55',
      '--preview-menu-bg': vars['--atithi-menu-background-color'] ?? '#e0e0e0',
      '--preview-control-bg': vars['--atithi-form-control-background-color'] ?? '#fff',
      '--preview-control-border': vars['--atithi-form-control-border-color'] ?? '#C8D6E3',
      '--preview-grid-header-bg': vars['--atithi-grid-header-background-color'] ?? '#EAF2F8',
      '--preview-grid-header-color': vars['--atithi-grid-header-font-color'] ?? '#062C55',
      '--preview-grid-row-bg': vars['--atithi-grid-row-background-color'] ?? '#FFFFFF',
      '--preview-grid-row-alt-bg': vars['--atithi-grid-row-alt-background-color'] ?? '#F6F9FC',
      '--preview-header-font': vars['--atithi-header-font-family'] ?? 'Raleway',
      '--preview-header-size': vars['--atithi-header-font-size'] ?? '18px',
      '--preview-header-weight': vars['--atithi-header-font-weight'] ?? '400',
      '--preview-header-color': vars['--atithi-header-font-color'] ?? '#fff',
      '--preview-menu-font': vars['--atithi-menu-font-family'] ?? 'Raleway',
      '--preview-menu-size': vars['--atithi-menu-font-size'] ?? '14px',
      '--preview-menu-weight': vars['--atithi-menu-font-weight'] ?? '400',
      '--preview-menu-color': vars['--atithi-menu-font-color'] ?? '#606060',
      '--preview-form-header-font': vars['--atithi-form-header-font-family'] ?? 'Raleway',
      '--preview-form-header-size': vars['--atithi-form-header-font-size'] ?? '18px',
      '--preview-form-header-weight': vars['--atithi-form-header-font-weight'] ?? '600',
      '--preview-form-header-color': vars['--atithi-form-header-font-color'] ?? '#fff',
      '--preview-form-label-color': vars['--atithi-form-label-font-color'] ?? '#000',
      '--preview-control-color': vars['--atithi-form-control-font-color'] ?? '#282422',
    };
  }

  get logoImage() {
    return this.theme?.assets.siteLogoUrl ? `url("${this.theme.assets.siteLogoUrl}")` : undefined;
  }
}
