import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  LocalizationAdminService,
  MissingTranslationLog,
} from '../../core/services/localization-admin.service';
import { TranslationService } from '../../core/services/translation.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';

@Component({
  selector: 'app-missing-translation-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, PmsScreenLoaderComponent],
  template: `
    <main class="mainTable-right pms-page missing-translation-dashboard">
      <header class="page-header">
        <div class="page-header-copy">
          <p class="eyebrow">{{ t('localization.title', 'Localization') }}</p>
          <h1>{{ t('localization.missingTranslations.title', 'Missing Translations') }}</h1>
          <p class="page-subtitle">{{ t('localization.missingTranslations.subtitle', 'Review untranslated labels captured from live PMS usage and clear the cache when values are refreshed.') }}</p>
        </div>
        <strong class="page-count">{{ t('localization.recordsCount', '{count} records', { count: totalCount() }) }}</strong>
      </header>

      <section class="toolbar-card">
        <form class="cache-tools" (ngSubmit)="invalidateCache()">
          <label>
            <span>{{ t('localization.cacheScope', 'Cache Scope') }}</span>
            <select name="cacheScope" [ngModel]="cacheScope()" (ngModelChange)="cacheScope.set($event)">
              <option *ngFor="let scope of cacheScopes" [value]="scope">{{ cacheScopeLabel(scope) }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('localization.language', 'Language') }}</span>
            <select name="cacheLanguage" [ngModel]="cacheLanguage()" (ngModelChange)="cacheLanguage.set($event)">
              <option value="">{{ t('common.all', 'All') }}</option>
              <option value="en-IN">{{ t('localization.language.en-IN', 'English India') }}</option>
              <option value="mr-IN">{{ t('localization.language.mr-IN', 'Marathi India') }}</option>
            </select>
          </label>
          <button class="secondary" type="submit">{{ t('localization.clearCache', 'Clear Cache') }}</button>
        </form>
      </section>

      <section class="panel">
        <form class="filters" (ngSubmit)="load()">
          <label>
            <span>{{ t('localization.language', 'Language') }}</span>
            <select name="languageCode" [ngModel]="languageCode()" (ngModelChange)="languageCode.set($event)">
              <option value="">{{ t('common.all', 'All') }}</option>
              <option value="en-IN">{{ t('localization.language.en-IN', 'English India') }}</option>
              <option value="mr-IN">{{ t('localization.language.mr-IN', 'Marathi India') }}</option>
            </select>
          </label>
          <label>
            <span>{{ t('localization.resourceType', 'Resource Type') }}</span>
            <input name="resourceType" [ngModel]="resourceType()" (ngModelChange)="resourceType.set($event)" />
          </label>
          <label>
            <span>{{ t('localization.module', 'Module') }}</span>
            <input name="moduleName" [ngModel]="moduleName()" (ngModelChange)="moduleName.set($event)" />
          </label>
          <label class="search">
            <span>{{ t('common.search', 'Search') }}</span>
            <input name="search" [ngModel]="search()" (ngModelChange)="search.set($event)" />
          </label>
          <button type="submit">{{ t('common.refresh', 'Refresh') }}</button>
        </form>

        <div class="summary">
          <span>{{ t('localization.missingTranslations.summary', 'Latest 50 requested translation gaps') }}</span>
          <span *ngIf="statusMessage()" class="summary-status">{{ statusMessage() }}</span>
        </div>

        @if (loading()) {
          <app-pms-screen-loader mode="inline" [message]="t('common.loading', 'Loading')" [subtext]="t('localization.missingTranslations.loadingSubtext', 'Preparing translation dashboard data.')"></app-pms-screen-loader>
        }

        <div class="table-shell">
          <div class="table-wrap">
            <table class="list-table">
            <thead>
              <tr>
                <th>{{ t('localization.language', 'Language') }}</th>
                <th>{{ t('localization.type', 'Type') }}</th>
                <th>{{ t('localization.key', 'Key') }}</th>
                <th>{{ t('localization.module', 'Module') }}</th>
                <th>{{ t('localization.requested', 'Requested') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let log of logs(); trackBy: trackById">
                <td>{{ log.languageCode }}</td>
                <td>{{ log.resourceType }}</td>
                <td class="key">{{ log.resourceKey }}</td>
                <td>{{ log.moduleName || '-' }}</td>
                <td>{{ log.requestedOnUtc | date: 'short' }}</td>
              </tr>
              <tr *ngIf="logs().length === 0">
                <td colspan="5" class="empty">{{ t('localization.noRecords', 'No records') }}</td>
              </tr>
            </tbody>
            </table>
          </div>
        </div>
      </section>
    </main>
  `,
  styles: [`
    .missing-translation-dashboard {
      position: relative;
      min-height: calc(100vh - var(--erp-topbar-height, 44px));
      padding: 0 14px 24px;
      background: #eef3f7;
      color: #13263b;
      font-family: Raleway, Arial, sans-serif;
    }

    .page-header,
    .toolbar-card,
    .panel {
      border: 1px solid var(--atithi-list-table-border-color);
      background: #fff;
      box-shadow: 0 1px 2px rgba(18, 38, 63, 0.04);
    }

    .page-header {
      display: flex;
      align-items: end;
      justify-content: space-between;
      gap: 18px;
      margin-bottom: 12px;
      padding: 10px 12px;
    }

    .page-header-copy {
      display: grid;
      gap: 4px;
      min-width: 0;
    }

    .eyebrow {
      margin: 0;
      color: #5d7385;
      font-size: 11px;
      font-weight: 800;
      text-transform: uppercase;
      letter-spacing: 0.02em;
    }

    h1 {
      margin: 0;
      color: #0f172a;
      font-size: 20px;
      font-weight: 850;
      line-height: 1.2;
    }

    .page-subtitle {
      margin: 0;
      color: #5f7384;
      font-size: 12px;
      font-weight: 700;
      line-height: 1.35;
    }

    .page-count {
      display: inline-flex;
      align-items: center;
      min-height: 30px;
      border: 1px solid var(--atithi-list-table-border-color);
      background: #f8fbfe;
      color: #42596f;
      font-size: 12px;
      font-weight: 800;
      padding: 0 10px;
      white-space: nowrap;
    }

    .toolbar-card {
      margin-bottom: 12px;
      padding: 12px;
    }

    .panel {
      display: grid;
      gap: 12px;
      max-width: 100%;
      padding: 12px;
    }

    .cache-tools,
    .filters {
      display: grid;
      align-items: end;
      gap: 12px;
    }

    .cache-tools {
      grid-template-columns: minmax(180px, 240px) minmax(160px, 200px) auto;
    }

    .filters {
      grid-template-columns: minmax(140px, 180px) minmax(180px, 1fr) minmax(180px, 1fr) minmax(220px, 1.4fr) auto;
      padding-bottom: 12px;
      border-bottom: 1px solid var(--atithi-list-table-cell-border-color);
    }

    label {
      display: grid;
      gap: 6px;
      min-width: 0;
      color: #53687b;
      font-size: 12px;
      font-weight: 800;
      line-height: 1.25;
    }

    input,
    select {
      width: 100%;
      min-width: 0;
      min-height: 32px;
      border: 1px solid var(--atithi-list-table-border-color);
      border-radius: 2px;
      padding: 0 10px;
      background: #fff;
      color: #172033;
      font: inherit;
      font-size: 13px;
    }

    input:focus,
    select:focus {
      outline: 0;
      border-color: var(--pms-header-blue);
      box-shadow: 0 0 0 2px rgba(0, 122, 195, 0.12);
    }

    button {
      min-height: 32px;
      border: 1px solid #86aac3;
      border-radius: 2px;
      padding: 0 14px;
      background: var(--pms-header-blue);
      color: #fff;
      font-size: 12px;
      font-weight: 800;
      cursor: pointer;
      white-space: nowrap;
    }

    button.secondary {
      border-color: var(--atithi-list-table-border-color);
      background: #fff;
      color: #0b3c70;
    }

    .summary {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      min-width: 0;
      border: 1px solid var(--atithi-list-table-cell-border-color);
      background: #f8fbfe;
      color: #4b5e70;
      font-size: 12px;
      font-weight: 800;
      padding: 8px 10px;
    }

    .summary-status {
      color: #0b5f85;
    }

    .table-shell {
      border: 1px solid var(--atithi-list-table-border-color);
      border-top: 2px solid var(--atithi-list-table-accent-color);
      background: var(--atithi-list-table-row-background-color);
    }

    .table-wrap {
      overflow: auto;
      max-height: min(64vh, 720px);
      background: var(--atithi-list-table-row-background-color);
    }

    .list-table {
      width: 100%;
      min-width: 760px;
      border-collapse: collapse;
    }

    th,
    td {
      border-bottom: 1px solid var(--atithi-list-table-cell-border-color);
      border-right: 1px solid var(--atithi-list-table-cell-border-color);
      padding: 10px 12px;
      text-align: left;
      vertical-align: top;
    }

    th:last-child,
    td:last-child {
      border-right: 0;
    }

    th {
      position: sticky;
      top: 0;
      z-index: 1;
      background: var(--atithi-list-table-header-background-color);
      color: var(--atithi-list-table-header-text-color);
      font-size: 12px;
      font-weight: 800;
      text-transform: uppercase;
      letter-spacing: 0;
    }

    td {
      color: var(--atithi-list-table-cell-text-color);
      font-size: 13px;
      font-weight: 700;
    }

    tbody tr:nth-child(even) {
      background: var(--atithi-list-table-row-alt-background-color);
    }

    tbody tr:hover {
      background: var(--atithi-list-table-row-hover-background-color);
    }

    .key {
      font-family: ui-monospace, SFMono-Regular, Consolas, 'Liberation Mono', monospace;
      font-size: 12px;
      overflow-wrap: anywhere;
    }

    .empty {
      text-align: center;
      color: #697386;
    }

    @media (max-width: 820px) {
      .missing-translation-dashboard {
        padding: 12px;
      }

      .page-header {
        align-items: stretch;
        flex-direction: column;
      }

      .cache-tools,
      .filters {
        grid-template-columns: 1fr;
      }

      .summary {
        align-items: flex-start;
        flex-direction: column;
      }

      button {
        width: 100%;
      }
    }
  `],
})
export class MissingTranslationDashboardComponent implements OnInit {
  private readonly service = inject(LocalizationAdminService);
  private readonly translations = inject(TranslationService);

  readonly cacheScopes = ['All', 'MenuTranslations', 'MasterTranslations', 'EntityTranslations', 'NotificationTemplates', 'HotelContent'];
  readonly languageCode = signal('mr-IN');
  readonly resourceType = signal('');
  readonly moduleName = signal('');
  readonly search = signal('');
  readonly cacheScope = signal('MenuTranslations');
  readonly cacheLanguage = signal('mr-IN');
  readonly logs = signal<MissingTranslationLog[]>([]);
  readonly totalCount = signal(0);
  readonly statusMessage = signal('');
  readonly loading = signal(false);

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.service.getMissingTranslations({
      page: 1,
      pageSize: 50,
      languageCode: this.languageCode(),
      resourceType: this.resourceType(),
      moduleName: this.moduleName(),
      search: this.search(),
    }).subscribe({
      next: result => {
        this.logs.set(result.items);
        this.totalCount.set(result.totalCount);
        this.statusMessage.set(this.t('localization.updated', 'Updated.'));
        this.loading.set(false);
      },
      error: () => {
        this.statusMessage.set(this.t('localization.missingTranslations.loadFailed', 'Unable to load missing translations.'));
        this.loading.set(false);
      },
    });
  }

  invalidateCache() {
    this.service.invalidateCache({
      scope: this.cacheScope(),
      languageCode: this.cacheLanguage(),
    }).subscribe(result => {
      this.statusMessage.set(this.t('localization.cacheEntriesCleared', '{count} cache entries cleared.', { count: result.removedCount }));
      this.load();
    });
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  cacheScopeLabel(scope: string) {
    const key = scope.replace(/([a-z])([A-Z])/g, '$1-$2').toLowerCase();
    return this.t(`localization.cacheScope.${key}`, scope);
  }

  trackById(_: number, log: MissingTranslationLog) {
    return log.id;
  }
}
