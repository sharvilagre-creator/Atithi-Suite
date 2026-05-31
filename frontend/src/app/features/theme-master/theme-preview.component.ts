import { CommonModule } from '@angular/common';
import { Component, Input, inject } from '@angular/core';
import type { CurrentTheme } from '../../core/models/theme-master.model';
import { TranslationService } from '../../core/services/translation.service';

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
          <a>{{ t('nav.dashboard', 'Dashboard') }}</a>
          <a>{{ t('nav.front-office', 'Front Office') }}</a>
          <a class="active">{{ t('nav.theme-master', 'Theme Master') }}</a>
          <a class="nested">{{ t('nav.reports', 'Reports') }}</a>
        </aside>
        <main class="theme-preview-main">
          <nav class="theme-preview-tabs">
            <button class="active">{{ t('nav.settings', 'Settings') }}</button>
            <button>{{ t('themeMaster.preview', 'Preview') }}</button>
            <button>{{ t('themeMaster.history', 'History') }}</button>
          </nav>
          <section class="theme-preview-card">
            <h4>{{ t('nav.theme-master', 'Theme Master') }}</h4>
            <section class="theme-preview-form-grid">
              <label>{{ t('common.name', 'Name') }}<input [value]="t('themeMaster.previewThemeName', 'Classic Green')" readonly /></label>
              <label>{{ t('common.status', 'Status') }}<select><option>{{ t('master.value.active', 'Active') }}</option></select></label>
              <label class="check"><input type="checkbox" checked /> {{ t('themeMaster.currentPropertyOnly', 'Current property only') }}</label>
            </section>
            <section class="theme-preview-actions">
              <button class="primary">{{ t('common.save', 'Save') }}</button>
              <button class="secondary">{{ t('common.search', 'Search') }}</button>
              <button class="ghost">{{ t('common.cancel', 'Cancel') }}</button>
              <button class="danger">{{ t('common.delete', 'Delete') }}</button>
              <button class="link">{{ t('themeMaster.preview', 'Preview') }}</button>
            </section>
            <section class="theme-preview-alert">{{ t('themeMaster.previewAlert', 'Theme contrast and status colors remain readable.') }}</section>
            <table>
              <thead><tr><th>{{ t('common.code', 'Code') }}</th><th>{{ t('common.name', 'Name') }}</th><th>{{ t('common.status', 'Status') }}</th></tr></thead>
              <tbody>
                <tr><td>001</td><td>{{ t('themeMaster.previewThemeName', 'Classic Green') }}</td><td><span class="chip active">{{ t('master.value.active', 'Active') }}</span></td></tr>
                <tr><td>002</td><td>{{ t('themeMaster.previewThemeAltName', 'Warm Desk') }}</td><td><span class="chip inactive">{{ t('master.value.inactive', 'Inactive') }}</span></td></tr>
              </tbody>
            </table>
          </section>
          <section class="theme-preview-lower">
            <section class="theme-preview-kpi">
              <span>{{ t('themeMaster.occupancy', 'Occupancy') }}</span>
              <strong>76%</strong>
              <i></i>
            </section>
            <section class="theme-preview-planner">
              <b>{{ t('themeMaster.previewDate', 'May 21') }}</b>
              <span class="cell today"><i class="booking confirmed"></i></span>
              <span class="cell muted"></span>
              <span class="cell"><i class="booking tentative"></i></span>
            </section>
            <section class="theme-preview-modal-mini">
              <strong>{{ t('themeMaster.dialogHeader', 'Dialog Header') }}</strong>
              <span>{{ t('themeMaster.dialogBodyFooter', 'Drawer/modal body and footer') }}</span>
            </section>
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
        background: var(--preview-screen-bg, #eef2f6);
        color: var(--preview-text, #111827);
        overflow: hidden;
      }

      .theme-preview-header {
        display: flex;
        align-items: center;
        gap: 14px;
        min-height: 58px;
        padding: 0 18px;
        background: linear-gradient(180deg, var(--preview-header-start, #0b3c70), var(--preview-header-end, #062c55));
        border-bottom: 3px solid var(--preview-header-border, #b98422);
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

      .theme-preview-nav a.active {
        background: var(--preview-sidebar-active-bg, #f8fbfd);
        color: var(--preview-sidebar-active-color, #005f8f);
      }

      .theme-preview-nav a.nested {
        background: var(--preview-submenu-bg, #f3f3f3);
        font-size: 12px;
      }

      .theme-preview-main {
        display: grid;
        gap: 12px;
        align-content: start;
        padding: 16px;
        background: var(--preview-screen-bg, #e0e0e0);
      }

      .theme-preview-tabs {
        display: flex;
        gap: 6px;
      }

      .theme-preview-tabs button {
        min-height: 30px;
        border: 1px solid var(--preview-tab-border, #d1dce7);
        background: var(--preview-tab-bg, #eef4f8);
        color: var(--preview-tab-color, #4f6176);
        font: inherit;
      }

      .theme-preview-tabs button.active {
        border-bottom: 2px solid var(--preview-tab-accent, #b98422);
        background: var(--preview-tab-active-bg, #fff);
        color: var(--preview-tab-active-color, #005f8f);
      }

      .theme-preview-card {
        border: 1px solid var(--preview-card-border, #d2dee9);
        background: var(--preview-card-bg, #fff);
        color: var(--preview-card-text, #0b2038);
      }

      .theme-preview-card h4 {
        margin: 0;
        padding: 12px;
        background: var(--preview-modal-header-bg, #062c55);
        color: var(--preview-form-header-color, #fff);
        font-family: var(--preview-form-header-font, Raleway, Arial, sans-serif);
        font-size: var(--preview-form-header-size, 18px);
        font-weight: var(--preview-form-header-weight, 600);
      }

      .theme-preview-form-grid {
        display: grid;
        grid-template-columns: 1fr 160px;
        gap: 10px;
        padding: 12px;
      }

      .theme-preview-card label {
        display: block;
        color: var(--preview-form-label-color, #000);
        font-size: 12px;
      }

      .theme-preview-card input,
      .theme-preview-card select {
        width: 100%;
        height: 34px;
        margin-top: 4px;
        border: 1px solid var(--preview-control-border, #a9a9a9);
        background: var(--preview-control-bg, #fff);
        color: var(--preview-control-color, #282422);
      }

      .theme-preview-card .check {
        display: flex;
        align-items: center;
        gap: 8px;
        grid-column: 1 / -1;
      }

      .theme-preview-card .check input {
        width: 16px;
        height: 16px;
        margin: 0;
        accent-color: var(--preview-checkbox, #062c55);
      }

      .theme-preview-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 8px;
        padding: 0 12px 12px;
      }

      .theme-preview-actions button {
        height: 30px;
        border-radius: 0;
        cursor: default;
        font-family: var(--preview-button-font, Raleway, Arial, sans-serif);
        font-size: var(--preview-button-size, 13px);
        font-weight: var(--preview-button-weight, 700);
      }

      .theme-preview-actions .primary {
        border: 1px solid var(--preview-button-primary-border, #0b5e92);
        border-bottom: 3px solid var(--preview-button-accent, #b98422);
        background: var(--preview-button-primary-bg, #0b5e92);
        color: var(--preview-button-primary-color, #fff);
      }

      .theme-preview-actions .secondary {
        border: 1px solid var(--preview-button-secondary-border, #b98422);
        border-bottom: 3px solid var(--preview-button-accent, #b98422);
        background: var(--preview-button-secondary-bg, #0b5e92);
        color: var(--preview-button-secondary-color, #fff);
      }

      .theme-preview-actions .ghost {
        border: 1px solid var(--preview-button-ghost-color, #062c55);
        background: var(--preview-button-ghost-bg, #fff);
        color: var(--preview-button-ghost-color, #062c55);
      }

      .theme-preview-actions .danger {
        border: 1px solid var(--preview-button-danger-bg, #b00020);
        background: var(--preview-button-danger-bg, #b00020);
        color: var(--preview-button-danger-color, #fff);
      }

      .theme-preview-actions .link {
        border: 0;
        background: transparent;
        color: var(--preview-link, #0069a8);
      }

      .theme-preview-alert {
        margin: 0 12px 12px;
        padding: 9px 10px;
        border: 1px solid var(--preview-alert-border, #9dccf0);
        background: var(--preview-alert-bg, #e8f4ff);
        color: var(--preview-alert-color, #0f3d5f);
        font-size: 12px;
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
        color: var(--preview-grid-cell-color, #18324f);
        border-bottom: 1px solid var(--preview-grid-border, #a7a7a7);
      }

      .theme-preview-card tr:nth-child(even) td {
        background: var(--preview-grid-row-alt-bg, #e0e0e0);
      }

      .chip {
        display: inline-block;
        padding: 3px 7px;
        border: 1px solid var(--preview-status-border, #d2dee9);
        background: var(--preview-status-bg, #f8fafc);
        color: var(--preview-status-color, #334155);
        font-size: 11px;
        font-weight: 700;
      }

      .chip.active {
        border-color: var(--preview-status-active-border, #9fd8b6);
        background: var(--preview-status-active-bg, #e8f7ee);
        color: var(--preview-status-active-color, #17633a);
      }

      .chip.inactive {
        border-color: var(--preview-status-inactive-border, #cbd5e1);
        background: var(--preview-status-inactive-bg, #f1f5f9);
        color: var(--preview-status-inactive-color, #475569);
      }

      .theme-preview-lower {
        display: grid;
        grid-template-columns: 160px 1fr 180px;
        gap: 12px;
      }

      .theme-preview-kpi,
      .theme-preview-planner,
      .theme-preview-modal-mini {
        min-height: 98px;
        border: 1px solid var(--preview-card-border, #d2dee9);
        background: var(--preview-card-bg, #fff);
      }

      .theme-preview-kpi {
        display: grid;
        gap: 4px;
        padding: 12px;
        color: var(--preview-dashboard-text, #0b2038);
      }

      .theme-preview-kpi span {
        color: var(--preview-dashboard-muted, #606060);
        font-size: 12px;
      }

      .theme-preview-kpi strong {
        font-size: 24px;
      }

      .theme-preview-kpi i {
        display: block;
        height: 8px;
        background: linear-gradient(90deg, var(--preview-chart-primary, #0b5e92) 0 76%, var(--preview-chart-track, #e2e8f0) 76%);
      }

      .theme-preview-planner {
        display: grid;
        grid-template-columns: repeat(3, 1fr);
        gap: 6px;
        padding: 10px;
        background: var(--preview-planner-toolbar, #f8fafc);
      }

      .theme-preview-planner b {
        grid-column: 1 / -1;
        color: var(--preview-card-text, #0b2038);
      }

      .theme-preview-planner .cell {
        min-height: 40px;
        border: 1px solid var(--preview-grid-border, #c8d6e3);
        background: var(--preview-planner-cell, #fff);
      }

      .theme-preview-planner .cell.muted {
        background: var(--preview-planner-muted-cell, #f1f5f9);
      }

      .theme-preview-planner .cell.today {
        border-color: var(--preview-planner-today, #0b5e92);
      }

      .theme-preview-planner .booking {
        display: block;
        height: 12px;
        margin: 8px;
      }

      .theme-preview-planner .confirmed {
        background: var(--preview-planner-confirmed, #17633a);
      }

      .theme-preview-planner .tentative {
        background: var(--preview-planner-tentative, #b98422);
      }

      .theme-preview-modal-mini {
        display: grid;
        grid-template-rows: 34px 1fr;
        overflow: hidden;
      }

      .theme-preview-modal-mini strong {
        padding: 8px 10px;
        background: var(--preview-modal-header-bg, #062c55);
        color: var(--preview-modal-header-color, #fff);
      }

      .theme-preview-modal-mini span {
        padding: 10px;
        background: var(--preview-modal-bg, #eef2f6);
        color: var(--preview-text, #0b2038);
        font-size: 12px;
      }

      @media (max-width: 760px) {
        .theme-preview-body,
        .theme-preview-lower,
        .theme-preview-form-grid {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class ThemePreviewComponent {
  private readonly translations = inject(TranslationService);

  @Input() theme: CurrentTheme | null = null;

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  get previewStyles() {
    const vars = this.theme?.cssVariables ?? {};
    return {
      '--preview-site-bg': vars['--atithi-site-background-color'] ?? '#EEF2F6',
      '--preview-screen-bg': vars['--atithi-screen-background-color'] ?? '#EEF2F6',
      '--preview-text': vars['--atithi-text-color'] ?? '#111827',
      '--preview-link': vars['--atithi-link-color'] ?? '#0069a8',
      '--preview-header-bg': vars['--atithi-header-background-color'] ?? '#062c55',
      '--preview-header-start': vars['--atithi-header-background-start-color'] ?? '#0b3c70',
      '--preview-header-end': vars['--atithi-header-background-end-color'] ?? '#062c55',
      '--preview-header-border': vars['--atithi-header-border-color'] ?? '#b98422',
      '--preview-menu-bg': vars['--atithi-menu-background-color'] ?? '#e0e0e0',
      '--preview-submenu-bg': vars['--atithi-submenu-background-color'] ?? '#f3f3f3',
      '--preview-sidebar-active-bg': vars['--atithi-sidebar-active-background-color'] ?? '#f8fbfd',
      '--preview-sidebar-active-color': vars['--atithi-sidebar-active-text-color'] ?? '#005f8f',
      '--preview-tab-bg': vars['--atithi-tab-background-color'] ?? '#eef4f8',
      '--preview-tab-active-bg': vars['--atithi-tab-active-background-color'] ?? '#fff',
      '--preview-tab-color': vars['--atithi-tab-text-color'] ?? '#4f6176',
      '--preview-tab-active-color': vars['--atithi-tab-active-text-color'] ?? '#005f8f',
      '--preview-tab-border': vars['--atithi-tab-border-color'] ?? '#d1dce7',
      '--preview-tab-accent': vars['--atithi-tab-accent-color'] ?? '#b98422',
      '--preview-control-bg': vars['--atithi-form-control-background-color'] ?? '#fff',
      '--preview-control-border': vars['--atithi-form-control-border-color'] ?? '#C8D6E3',
      '--preview-control-color': vars['--atithi-form-control-text-color'] ?? vars['--atithi-form-control-font-color'] ?? '#282422',
      '--preview-checkbox': vars['--atithi-checkbox-accent-color'] ?? '#062c55',
      '--preview-button-primary-bg': vars['--atithi-button-primary-background-color'] ?? '#0b5e92',
      '--preview-button-primary-color': vars['--atithi-button-primary-text-color'] ?? '#fff',
      '--preview-button-primary-border': vars['--atithi-button-primary-border-color'] ?? '#0b5e92',
      '--preview-button-secondary-bg': vars['--atithi-button-secondary-background-color'] ?? '#0b5e92',
      '--preview-button-secondary-color': vars['--atithi-button-secondary-text-color'] ?? '#fff',
      '--preview-button-secondary-border': vars['--atithi-button-secondary-border-color'] ?? '#b98422',
      '--preview-button-ghost-bg': vars['--atithi-button-ghost-background-color'] ?? '#fff',
      '--preview-button-ghost-color': vars['--atithi-button-ghost-text-color'] ?? '#062c55',
      '--preview-button-danger-bg': vars['--atithi-button-danger-background-color'] ?? '#b00020',
      '--preview-button-danger-color': vars['--atithi-button-danger-text-color'] ?? '#fff',
      '--preview-button-accent': vars['--atithi-button-bottom-accent-color'] ?? '#b98422',
      '--preview-grid-header-bg': vars['--atithi-grid-header-background-color'] ?? '#EAF2F8',
      '--preview-grid-header-color': vars['--atithi-grid-header-font-color'] ?? '#062C55',
      '--preview-grid-row-bg': vars['--atithi-grid-row-background-color'] ?? '#FFFFFF',
      '--preview-grid-row-alt-bg': vars['--atithi-grid-row-alt-background-color'] ?? '#F6F9FC',
      '--preview-grid-cell-color': vars['--atithi-grid-cell-text-color'] ?? '#18324f',
      '--preview-grid-border': vars['--atithi-grid-border-color'] ?? '#c8d6e3',
      '--preview-card-bg': vars['--atithi-card-background-color'] ?? '#fff',
      '--preview-card-border': vars['--atithi-card-border-color'] ?? '#d2dee9',
      '--preview-card-text': vars['--atithi-card-text-color'] ?? '#0b2038',
      '--preview-alert-bg': vars['--atithi-alert-info-background-color'] ?? '#e8f4ff',
      '--preview-alert-color': vars['--atithi-alert-info-text-color'] ?? '#0f3d5f',
      '--preview-alert-border': vars['--atithi-alert-info-border-color'] ?? '#9dccf0',
      '--preview-status-bg': vars['--atithi-status-neutral-background-color'] ?? '#f8fafc',
      '--preview-status-color': vars['--atithi-status-neutral-text-color'] ?? '#334155',
      '--preview-status-border': vars['--atithi-status-neutral-border-color'] ?? '#d2dee9',
      '--preview-status-active-bg': vars['--atithi-status-active-background-color'] ?? '#e8f7ee',
      '--preview-status-active-color': vars['--atithi-status-active-text-color'] ?? '#17633a',
      '--preview-status-active-border': vars['--atithi-status-active-border-color'] ?? '#9fd8b6',
      '--preview-status-inactive-bg': vars['--atithi-status-inactive-background-color'] ?? '#f1f5f9',
      '--preview-status-inactive-color': vars['--atithi-status-inactive-text-color'] ?? '#475569',
      '--preview-status-inactive-border': vars['--atithi-status-inactive-border-color'] ?? '#cbd5e1',
      '--preview-dashboard-text': vars['--atithi-dashboard-kpi-text-color'] ?? '#0b2038',
      '--preview-dashboard-muted': vars['--atithi-dashboard-kpi-muted-text-color'] ?? '#606060',
      '--preview-chart-primary': vars['--atithi-dashboard-chart-primary-color'] ?? '#0b5e92',
      '--preview-chart-track': vars['--atithi-dashboard-chart-track-color'] ?? '#e2e8f0',
      '--preview-planner-toolbar': vars['--atithi-planner-toolbar-background-color'] ?? '#f8fafc',
      '--preview-planner-cell': vars['--atithi-planner-calendar-cell-background-color'] ?? '#fff',
      '--preview-planner-muted-cell': vars['--atithi-planner-calendar-cell-muted-background-color'] ?? '#f1f5f9',
      '--preview-planner-today': vars['--atithi-planner-calendar-cell-today-border-color'] ?? '#0b5e92',
      '--preview-planner-confirmed': vars['--atithi-planner-booking-confirmed-color'] ?? '#17633a',
      '--preview-planner-tentative': vars['--atithi-planner-booking-tentative-color'] ?? '#b98422',
      '--preview-modal-bg': vars['--atithi-modal-background-color'] ?? '#eef2f6',
      '--preview-modal-header-bg': vars['--atithi-modal-header-background-color'] ?? '#062c55',
      '--preview-modal-header-color': vars['--atithi-modal-header-text-color'] ?? '#fff',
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
      '--preview-button-font': vars['--atithi-button-font-family'] ?? 'Raleway',
      '--preview-button-size': vars['--atithi-button-font-size'] ?? '13px',
      '--preview-button-weight': vars['--atithi-button-font-weight'] ?? '700',
    };
  }

  get logoImage() {
    return this.theme?.assets.siteLogoUrl ? `url("${this.theme.assets.siteLogoUrl}")` : undefined;
  }
}
