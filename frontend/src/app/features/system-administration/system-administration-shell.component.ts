import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { TranslationService } from '../../core/services/translation.service';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';

interface SystemAdministrationTab {
  readonly path: string;
  readonly label: string;
  readonly translationKey: string;
}

@Component({
  selector: 'app-system-administration-shell',
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <section class="mainTable-right room-setup-surface system-admin-surface">
      <section class="legacy-client-title-row room-setup-title-row">
        <h3>{{ title() }}</h3>
        <span>{{ subtitle() }}</span>
      </section>

      <section class="legacy-client-panel room-setup-panel">
        <section class="system-admin-content">
          <router-outlet></router-outlet>
        </section>
      </section>
    </section>
  `,
  styles: [
    `
      .system-admin-surface {
        --system-admin-line: #c8d6e5;
        --system-admin-soft-line: #e3ebf3;
        --system-admin-text: #14263b;
        --system-admin-muted: #62748a;
        --system-admin-accent: #0b6770;
        --system-admin-gold: #b98422;
        display: block;
        width: 100%;
        min-height: calc(100vh - 60px);
        padding: clamp(10px, 1.35vw, 18px);
        padding-bottom: clamp(100px, 12vh, 140px);
        border: 0;
        overflow-x: hidden;
        background: #f3f7fb;
        color: var(--system-admin-text);
        font-family: Raleway, Arial, sans-serif;
      }

      .system-admin-surface,
      .system-admin-surface * {
        box-sizing: border-box;
        letter-spacing: 0;
      }

      .system-admin-surface .room-setup-title-row {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: 16px;
        margin: 0 0 12px;
        padding: 14px 16px;
        border: 1px solid var(--system-admin-line);
        border-top: 3px solid var(--system-admin-accent);
        background: #fff;
        box-shadow: 0 1px 2px rgba(18, 38, 63, 0.04);
      }

      .system-admin-surface .room-setup-title-row h3 {
        margin: 0;
        color: var(--system-admin-text);
        font-size: 18px;
        font-weight: 800;
        line-height: 1.2;
        text-transform: uppercase;
      }

      .system-admin-surface .room-setup-title-row span {
        max-width: min(520px, 48vw);
        color: var(--system-admin-muted);
        font-size: 12px;
        font-weight: 600;
        line-height: 1.35;
        text-align: right;
      }

      .system-admin-surface .room-setup-panel {
        width: 100%;
        min-width: 0;
        min-height: 0;
        border: 1px solid var(--system-admin-line);
        background: #fff;
        box-shadow: 0 1px 2px rgba(18, 38, 63, 0.04);
      }

      .system-admin-surface .room-setup-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 4px;
        min-height: 0;
        padding: 8px 10px 0;
        border-top: 0;
        border-bottom: 1px solid var(--system-admin-line);
        background: #f8fafc;
        overflow-x: auto;
        scrollbar-width: thin;
      }

      .system-admin-surface .room-setup-tabs a {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        min-height: 36px;
        padding: 0 14px;
        border: 1px solid transparent;
        border-bottom: 0;
        border-radius: 6px 6px 0 0;
        color: #40566f;
        font-size: 12px;
        font-weight: 800;
        line-height: 1.2;
        text-decoration: none;
        white-space: nowrap;
      }

      .system-admin-surface .room-setup-tabs a:hover {
        border-color: #d7e1ec;
        background: #eef4fb;
        color: #0b3c70;
      }

      .system-admin-surface .room-setup-tabs a.active {
        border-color: var(--system-admin-line);
        border-top: 3px solid var(--system-admin-gold);
        background: #fff;
        color: #062c55;
      }

      .system-admin-content {
        min-width: 0;
        min-height: 420px;
        padding: 14px;
        background: #fff;
        color: var(--system-admin-text);
      }

      :host ::ng-deep .system-admin-page {
        display: grid;
        gap: 14px;
        min-width: 0;
        color: var(--system-admin-text);
      }

      :host ::ng-deep .system-admin-toolbar,
      :host ::ng-deep .system-health-summary {
        display: flex;
        align-items: center;
        gap: 10px;
        flex-wrap: wrap;
        min-width: 0;
        padding: 10px;
        border: 1px solid var(--system-admin-soft-line);
        background: #f8fafc;
      }

      :host ::ng-deep .system-admin-action-grid {
        display: flex;
        align-items: center;
        gap: 10px;
        flex-wrap: wrap;
        min-width: 0;
      }

      :host ::ng-deep .system-admin-metrics {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
        gap: 8px;
        min-width: 0;
      }

      :host ::ng-deep .system-admin-metric {
        min-height: 64px;
        border: 1px solid var(--system-admin-soft-line);
        border-radius: 6px;
        background: #f8fafc;
        padding: 10px;
        display: grid;
        gap: 6px;
        align-content: center;
      }

      :host ::ng-deep .system-admin-metric span,
      :host ::ng-deep .system-admin-muted {
        display: block;
        color: #64748b;
        font-size: 12px;
        line-height: 1.3;
      }

      :host ::ng-deep .system-admin-metric strong {
        color: #0b2038;
        font-size: 20px;
        line-height: 1;
      }

      :host ::ng-deep .system-admin-metric.attention strong {
        color: #b42318;
      }

      :host ::ng-deep .system-admin-toolbar h4,
      :host ::ng-deep .system-admin-subsection h5 {
        margin: 0;
        color: #0b2038;
        font-size: 14px;
        font-weight: 800;
        line-height: 1.2;
        text-transform: uppercase;
      }

      :host ::ng-deep .system-admin-toolbar h4 {
        margin-right: 4px;
      }

      :host ::ng-deep .system-admin-toolbar input,
      :host ::ng-deep .system-admin-table input {
        width: min(210px, 100%);
        max-width: 100%;
        min-height: 34px;
        border: 1px solid var(--system-admin-line);
        border-radius: 6px;
        background: #fff;
        color: #111827;
        padding: 0 10px;
        font-size: 13px;
      }

      :host ::ng-deep .system-admin-toolbar input::placeholder,
      :host ::ng-deep .system-admin-table input::placeholder {
        color: #7a8796;
      }

      :host ::ng-deep .system-admin-toolbar select,
      :host ::ng-deep .system-admin-table select {
        width: min(210px, 100%);
        max-width: 100%;
        min-height: 34px;
        border: 1px solid var(--system-admin-line);
        border-radius: 6px;
        background: #fff;
        color: #111827;
        padding: 0 8px;
        font-size: 13px;
      }

      :host ::ng-deep .system-admin-table-wrap {
        overflow-x: auto;
        max-width: 100%;
        border: 1px solid var(--atithi-list-table-border-color);
        border-top: 2px solid var(--atithi-list-table-accent-color);
        background: var(--atithi-list-table-row-background-color);
      }

      :host ::ng-deep .system-admin-table {
        width: 100%;
        min-width: 760px;
        border-collapse: collapse;
        color: var(--atithi-list-table-cell-text-color);
        font-size: 13px;
      }

      :host ::ng-deep .system-admin-table thead th {
        background: var(--atithi-list-table-header-background-color);
        color: var(--atithi-list-table-header-text-color);
        font-weight: 800;
        text-transform: uppercase;
      }

      :host ::ng-deep .system-admin-table th,
      :host ::ng-deep .system-admin-table td {
        border-bottom: 1px solid var(--atithi-list-table-cell-border-color);
        padding: 9px 8px;
        text-align: left;
        vertical-align: top;
      }

      :host ::ng-deep .system-admin-table tbody tr:nth-child(even) {
        background: var(--atithi-list-table-row-alt-background-color);
      }

      :host ::ng-deep .system-admin-table tbody tr:hover {
        background: var(--atithi-list-table-row-hover-background-color);
      }

      :host ::ng-deep .system-admin-actions {
        display: flex;
        gap: 6px;
        flex-wrap: wrap;
      }

      :host ::ng-deep .system-admin-table button,
      :host ::ng-deep .system-admin-toolbar button,
      :host ::ng-deep .system-admin-action-grid button {
        white-space: nowrap;
        min-height: 32px;
        border: 1px solid var(--system-admin-line);
        border-radius: 6px;
        background: #fff;
        color: #0b3c70;
        cursor: pointer;
        font-size: 12px;
        font-weight: 800;
        padding: 0 10px;
      }

      :host ::ng-deep .system-admin-table button:hover:not(:disabled),
      :host ::ng-deep .system-admin-toolbar button:hover:not(:disabled),
      :host ::ng-deep .system-admin-action-grid button:hover:not(:disabled) {
        border-color: var(--system-admin-accent);
        background: #eef8fa;
        color: #063b44;
      }

      :host ::ng-deep .system-admin-table button:disabled,
      :host ::ng-deep .system-admin-toolbar button:disabled,
      :host ::ng-deep .system-admin-action-grid button:disabled {
        cursor: default;
        opacity: 0.55;
      }

      :host ::ng-deep .system-admin-error {
        color: #b42318;
        margin: 0;
        font-weight: 700;
      }

      :host ::ng-deep .system-admin-success {
        color: #047857;
        margin: 0;
        font-weight: 700;
      }

      :host ::ng-deep .status-pill {
        display: inline-flex;
        min-height: 24px;
        align-items: center;
        border-radius: 999px;
        padding: 0 8px;
        background: #e7f5ee;
        color: #047857;
      }

      :host ::ng-deep .status-pill.off {
        background: #f1f5f9;
        color: #475569;
      }

      :host ::ng-deep .status-pill.warn {
        background: #fff4e5;
        color: #a15c00;
      }

      :host ::ng-deep .status-pill.running {
        background: #e0f2fe;
        color: #075985;
      }

      :host ::ng-deep .system-admin-subsection {
        display: grid;
        gap: 10px;
        border: 1px solid var(--system-admin-soft-line);
        border-radius: 6px;
        padding: 12px;
        background: #fff;
      }

      :host ::ng-deep .selected-row {
        background: #eef8fa;
      }

      @media (max-width: 720px) {
        .system-admin-surface {
          padding: 10px;
        }

        .system-admin-surface .room-setup-title-row {
          display: grid;
        }

        .system-admin-surface .room-setup-title-row span {
          max-width: none;
          text-align: left;
        }

        .system-admin-surface .room-setup-tabs {
          flex-wrap: nowrap;
        }

        .system-admin-content {
          padding: 10px;
        }

        .room-setup-tabs a {
          flex: 0 0 auto;
        }

        :host ::ng-deep .system-admin-toolbar,
        :host ::ng-deep .system-admin-action-grid {
          align-items: stretch;
        }

        :host ::ng-deep .system-admin-toolbar input,
        :host ::ng-deep .system-admin-toolbar select,
        :host ::ng-deep .system-admin-toolbar button,
        :host ::ng-deep .system-admin-action-grid button {
          width: 100%;
        }
      }
    `,
  ],
})
export class SystemAdministrationShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslationService);
  private readonly shellTabStrip = inject(ShellTabStripService);
  private readonly currentUrl = signal(this.router.url);

  readonly navItems: readonly SystemAdministrationTab[] = [
    { path: 'audit-logs', label: 'Audit Logs', translationKey: 'nav.audit-logs' },
    { path: 'error-logs', label: 'Error Logs', translationKey: 'nav.error-logs' },
    { path: 'background-jobs', label: 'Background Jobs', translationKey: 'nav.background-jobs' },
    { path: 'failed-notifications', label: 'Failed Notifications', translationKey: 'nav.failed-notifications' },
    { path: 'failed-payments', label: 'Failed Payments', translationKey: 'nav.failed-payments' },
    { path: 'inventory-tools', label: 'Inventory Tools', translationKey: 'nav.inventory-tools' },
    { path: 'data-recalculation-tools', label: 'Data Recalculation Tools', translationKey: 'nav.data-recalculation-tools' },
    { path: 'system-health', label: 'System Health', translationKey: 'nav.system-health' },
    { path: 'readiness-checklists', label: 'Readiness Checklists', translationKey: 'nav.readiness-checklists' },
  ];
  private readonly activeTab = computed(() => {
    const url = this.currentUrl();
    return this.navItems.find(item => url.endsWith(`/system-administration/${item.path}`) || url.includes(`/system-administration/${item.path}/`));
  });
  private readonly portalPrefix = computed(() => this.currentUrl().startsWith('/owner/') ? '/owner' : '/admin');

  readonly title = computed(() => this.t('nav.system-administration', 'System Administration'));
  readonly subtitle = computed(() => this.t('system-administration.subtitle', 'Production readiness and support operations'));

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () => this.navItems,
      tabId: item => `system-administration-${item.path}`,
      tabLabel: item => this.t(item.translationKey, item.label),
      isActive: item => this.activeTab()?.path === item.path,
      select: item => {
        void this.router.navigateByUrl(`${this.portalPrefix()}/system-administration/${item.path}`);
      },
    });

    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(event => this.currentUrl.set(event.urlAfterRedirects));
  }

  t(key: string | undefined, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }
}
