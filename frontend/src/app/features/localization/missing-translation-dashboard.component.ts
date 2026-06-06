import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  LocalizationAdminService,
  MissingTranslationLog,
} from '../../core/services/localization-admin.service';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-missing-translation-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <main class="missing-translation-dashboard">
      <header class="page-header">
        <div>
          <p class="eyebrow">{{ t('localization.title', 'Localization') }}</p>
          <h1>{{ t('localization.missingTranslations.title', 'Missing Translations') }}</h1>
        </div>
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
          <button type="submit">{{ t('common.clear', 'Clear') }}</button>
        </form>
      </header>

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
          <span>{{ t('localization.recordsCount', '{count} records', { count: totalCount() }) }}</span>
          <span *ngIf="statusMessage()">{{ statusMessage() }}</span>
        </div>

        <div class="table-wrap">
          <table>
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
      </section>
    </main>
  `,
  styles: [`
    .missing-translation-dashboard { padding: 24px; color: #172033; }
    .page-header { display: flex; align-items: end; justify-content: space-between; gap: 18px; margin-bottom: 20px; }
    .eyebrow { margin: 0 0 4px; color: #5d667a; font-size: 12px; font-weight: 700; text-transform: uppercase; letter-spacing: 0; }
    h1 { margin: 0; font-size: 28px; line-height: 1.2; }
    .panel { display: grid; gap: 14px; max-width: 1180px; border-top: 1px solid #e3e7ef; padding-top: 16px; }
    .cache-tools, .filters { display: grid; align-items: end; gap: 12px; }
    .cache-tools { grid-template-columns: minmax(160px, 220px) minmax(140px, 180px) auto; }
    .filters { grid-template-columns: minmax(130px, 160px) minmax(150px, 1fr) minmax(150px, 1fr) minmax(180px, 1.4fr) auto; }
    label { display: grid; gap: 6px; min-width: 0; color: #3d4658; font-size: 13px; font-weight: 650; }
    input, select { width: 100%; min-width: 0; border: 1px solid #cbd2df; border-radius: 6px; padding: 10px 12px; background: #fff; color: #172033; font: inherit; }
    button { min-height: 40px; border: 1px solid #0f766e; border-radius: 6px; padding: 0 14px; background: #0f766e; color: #fff; font-weight: 750; cursor: pointer; }
    .summary { display: flex; justify-content: space-between; gap: 12px; color: #4b5567; font-size: 13px; font-weight: 700; }
    .table-wrap { overflow-x: auto; border: 1px solid #e3e7ef; border-radius: 8px; }
    table { width: 100%; border-collapse: collapse; min-width: 760px; }
    th, td { border-bottom: 1px solid #e9edf4; padding: 11px 12px; text-align: left; vertical-align: top; }
    th { background: #f8fafc; color: #3d4658; font-size: 12px; text-transform: uppercase; letter-spacing: 0; }
    td { color: #172033; font-size: 14px; }
    tr:last-child td { border-bottom: 0; }
    .key { font-family: ui-monospace, SFMono-Regular, Consolas, 'Liberation Mono', monospace; font-size: 13px; overflow-wrap: anywhere; }
    .empty { text-align: center; color: #697386; }
    @media (max-width: 820px) {
      .missing-translation-dashboard { padding: 16px; }
      .page-header { align-items: stretch; flex-direction: column; }
      .cache-tools, .filters { grid-template-columns: 1fr; }
      button { width: 100%; }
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

  ngOnInit() {
    this.load();
  }

  load() {
    this.service.getMissingTranslations({
      page: 1,
      pageSize: 50,
      languageCode: this.languageCode(),
      resourceType: this.resourceType(),
      moduleName: this.moduleName(),
      search: this.search(),
    }).subscribe(result => {
      this.logs.set(result.items);
      this.totalCount.set(result.totalCount);
      this.statusMessage.set(this.t('localization.updated', 'Updated.'));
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
