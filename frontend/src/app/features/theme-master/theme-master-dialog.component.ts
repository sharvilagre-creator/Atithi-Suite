import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslationService } from '../../core/services/translation.service';
import type {
  ThemeDetail,
  ThemeFontSetting,
  ThemeLookups,
  ThemeSetting,
  ThemeSettingGuidance,
  UpsertThemeRequest,
} from '../../core/models/theme-master.model';

@Component({
  selector: 'app-theme-master-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="amenity-modal-backdrop" role="presentation" (click)="requestCancel(true)">
      <section class="amenity-modal theme-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
        <h3 class="amenity-modal-title">{{ theme ? t('themeMaster.editTheme', 'Edit Theme') : t('themeMaster.addTheme', 'Add Theme') }}</h3>
        <form class="amenity-dialog-form" #formRef="ngForm" (ngSubmit)="submit()" (input)="dirty = true" (change)="dirty = true">
          <section class="amenity-modal-body theme-modal-body">
            <section class="theme-basic-grid">
              <label class="amenity-field">
                <span>{{ t('themeMaster.themeNameRequired', 'Theme Name *') }}</span>
                <input class="amenity-input" required maxlength="80" name="themeName" [(ngModel)]="themeName" />
                <small *ngIf="fieldError('themeName')">{{ fieldError('themeName') }}</small>
              </label>
              <label class="amenity-field">
                <span>{{ t('themeMaster.statusRequired', 'Status *') }}</span>
                <select class="amenity-select" required name="status" [(ngModel)]="status">
                  <option *ngFor="let item of lookups.statuses" [value]="item">{{ statusLabel(item) }}</option>
                </select>
                <small *ngIf="fieldError('status')">{{ fieldError('status') }}</small>
              </label>
            </section>

            <section class="theme-guidance">
              <section class="theme-guidance-panel">
                <strong>{{ t('themeMaster.contentGuidance', 'Theme Content Guidance') }}</strong>
                <span *ngFor="let item of activeGuidance">{{ item.number }}. {{ item.label }}</span>
              </section>
            </section>

            <section class="theme-setting-tools">
              <label class="amenity-field theme-setting-search">
                <span>{{ t('themeMaster.searchSettings', 'Search settings') }}</span>
                <input
                  class="amenity-input"
                  name="themeSettingSearch"
                  [ngModel]="settingSearch"
                  [ngModelOptions]="{ standalone: true }"
                  (ngModelChange)="settingSearch = $event"
                  (input)="$event.stopPropagation()"
                  [placeholder]="t('themeMaster.searchSettingsPlaceholder', 'Color, button, grid, status...')"
                />
              </label>
              <nav class="theme-setting-tabs" [attr.aria-label]="t('themeMaster.settingGroups', 'Theme setting groups')">
                <button
                  *ngFor="let group of groupNames"
                  type="button"
                  [class.active]="group === activeGroup && !settingSearch.trim()"
                  (click)="selectGroup(group)"
                >
                  {{ group }}
                </button>
              </nav>
            </section>

            <section class="theme-setting-groups">
              <section class="theme-setting-group" *ngFor="let group of visibleGroupNames">
                <h4>{{ group }}</h4>
                <section class="theme-setting-grid">
                  <section class="theme-setting-field" *ngFor="let setting of settingsForGroup(group)">
                    <label class="amenity-field">
                      <span>{{ setting.displayOrder }}. {{ setting.label }}</span>
                      <ng-container [ngSwitch]="setting.type">
                        <section *ngSwitchCase="'Color'" class="theme-color-row">
                          <input type="color" [name]="setting.key + '-color'" [ngModel]="colorValue(setting)" (ngModelChange)="setSettingValue(setting, $event)" />
                          <input class="amenity-input" [name]="setting.key" [ngModel]="setting.value" (ngModelChange)="setSettingValue(setting, $event)" />
                        </section>
                        <section *ngSwitchCase="'TileBackground'" class="theme-color-row">
                          <input type="color" [name]="setting.key + '-tile-color'" [ngModel]="colorValue(setting)" (ngModelChange)="setSettingValue(setting, $event)" />
                          <input class="amenity-input" [name]="setting.key" [ngModel]="setting.value" (ngModelChange)="setSettingValue(setting, $event)" />
                          <input type="file" accept="image/*" [disabled]="!theme" (change)="emitUpload(setting.key, $event)" />
                        </section>
                        <section *ngSwitchCase="'FontGroup'" class="theme-font-grid">
                          <select class="amenity-select" [name]="setting.key + '-family'" [ngModel]="fontValue(setting).family" (ngModelChange)="updateFont(setting, 'family', $event)">
                            <option *ngFor="let item of lookups.fontFamilies" [value]="item">{{ item }}</option>
                          </select>
                          <select class="amenity-select" [name]="setting.key + '-size'" [ngModel]="fontValue(setting).size" (ngModelChange)="updateFont(setting, 'size', $event)">
                            <option *ngFor="let item of lookups.fontSizes" [value]="item">{{ item }}px</option>
                          </select>
                          <select class="amenity-select" [name]="setting.key + '-weight'" [ngModel]="fontValue(setting).weight" (ngModelChange)="updateFont(setting, 'weight', $event)">
                            <option *ngFor="let item of lookups.fontWeights" [value]="item">{{ item }}</option>
                          </select>
                          <input type="color" [name]="setting.key + '-font-color'" [ngModel]="fontValue(setting).color" (ngModelChange)="updateFont(setting, 'color', $event)" />
                        </section>
                        <section *ngSwitchCase="'Asset'" class="theme-asset-row">
                          <input class="amenity-input" [name]="setting.key" [ngModel]="setting.value" (ngModelChange)="setSettingValue(setting, $event)" />
                          <input type="file" accept="image/*" [disabled]="!theme" (change)="emitUpload(setting.key, $event)" />
                          <small *ngIf="!theme">{{ t('themeMaster.saveBeforeUpload', 'Save the theme before uploading assets.') }}</small>
                        </section>
                        <input *ngSwitchDefault class="amenity-input" [name]="setting.key" [ngModel]="setting.value" (ngModelChange)="setSettingValue(setting, $event)" />
                      </ng-container>
                      <small *ngIf="fieldError(setting.key)">{{ fieldError(setting.key) }}</small>
                    </label>
                  </section>
                </section>
              </section>
            </section>
          </section>

          <p class="amenity-error" *ngIf="saveError">{{ saveError }}</p>
          <footer class="amenity-modal-actions">
            <button class="amenity-cancel-button" type="button" (click)="requestCancel(!!formRef.dirty)">{{ t('common.cancel', 'Cancel') }}</button>
            <button class="amenity-primary-button" type="submit" [disabled]="saving">{{ saving ? t('common.saving', 'Saving...') : t('common.save', 'Save') }}</button>
          </footer>
        </form>
      </section>
    </section>
  `,
  styles: [
    `
      .theme-modal {
        width: min(1180px, calc(100vw - 48px));
      }

      .theme-modal-body {
        display: grid;
        gap: 16px;
      }

      .theme-basic-grid {
        display: grid;
        grid-template-columns: minmax(280px, 1fr) 220px;
        gap: 12px;
      }

      .theme-guidance-panel {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
        gap: 6px 12px;
        padding: 12px;
        border: 1px solid var(--atithi-card-border-color);
        background: var(--atithi-card-background-color);
        color: var(--atithi-card-text-color);
        font-size: 12px;
      }

      .theme-guidance-panel strong {
        grid-column: 1 / -1;
        color: var(--atithi-card-header-text-color);
        font-size: 14px;
      }

      .theme-setting-tools {
        display: grid;
        grid-template-columns: minmax(240px, 320px) 1fr;
        gap: 12px;
        align-items: end;
      }

      .theme-setting-tabs {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        align-items: center;
      }

      .theme-setting-tabs button {
        min-height: 30px;
        padding: 0 10px;
        border: 1px solid var(--atithi-tab-border-color);
        border-bottom: 2px solid var(--atithi-tab-border-color);
        background: var(--atithi-tab-background-color);
        color: var(--atithi-tab-text-color);
        cursor: pointer;
        font-family: var(--atithi-body-font-family);
        font-size: 12px;
        font-weight: 600;
      }

      .theme-setting-tabs button.active {
        border-bottom-color: var(--atithi-tab-accent-color);
        background: var(--atithi-tab-active-background-color);
        color: var(--atithi-tab-active-text-color);
      }

      .theme-setting-groups {
        display: grid;
        gap: 14px;
      }

      .theme-setting-group {
        border: 1px solid var(--atithi-card-border-color);
        background: var(--atithi-card-background-color);
      }

      .theme-setting-group h4 {
        margin: 0;
        padding: 10px 12px;
        background: var(--atithi-card-header-background-color);
        color: var(--atithi-card-header-text-color);
        font-size: 14px;
      }

      .theme-setting-grid {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
        gap: 12px;
        padding: 12px;
      }

      .theme-color-row,
      .theme-asset-row {
        display: grid;
        grid-template-columns: 42px minmax(0, 1fr);
        gap: 8px;
        align-items: center;
      }

      .theme-asset-row {
        grid-template-columns: minmax(0, 1fr);
      }

      .theme-font-grid {
        display: grid;
        grid-template-columns: minmax(0, 1.4fr) 90px 90px 42px;
        gap: 8px;
        align-items: center;
      }

      input[type='color'] {
        width: 42px;
        height: 38px;
        border: 1px solid var(--atithi-form-control-border-color);
        background: var(--atithi-form-control-background-color);
      }

      input[type='file'] {
        color: var(--atithi-form-control-text-color);
        font-size: 12px;
      }

      @media (max-width: 800px) {
        .theme-basic-grid,
        .theme-setting-tools,
        .theme-font-grid,
        .theme-color-row {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class ThemeMasterDialogComponent implements OnChanges {
  private readonly translations = inject(TranslationService);

  @Input() theme: ThemeDetail | null = null;
  @Input() lookups: ThemeLookups = { statuses: ['Active', 'Inactive'], fontFamilies: [], fontWeights: [], fontSizes: [], settingGuidance: [] };
  @Input() saveError = '';
  @Input() fieldErrors: Record<string, string[]> = {};
  @Input() saving = false;
  @Output() saveTheme = new EventEmitter<UpsertThemeRequest>();
  @Output() cancel = new EventEmitter<boolean>();
  @Output() uploadAsset = new EventEmitter<{ assetKey: string; file: File }>();

  themeName = '';
  status = 'Active';
  settings: ThemeSetting[] = [];
  groupedSettings: Record<string, ThemeSetting[]> = {};
  groupNames: string[] = [];
  settingSearch = '';
  activeGroup = '';
  dirty = false;

  ngOnChanges(changes: SimpleChanges) {
    if (changes['theme'] || changes['lookups']) this.resetDraft();
  }

  submit() {
    this.saveTheme.emit({
      themeName: this.themeName,
      status: this.status,
      settings: this.settings.map(setting => ({ key: setting.key, value: setting.value ?? null })),
    });
  }

  requestCancel(checkDirty: boolean) {
    this.cancel.emit(checkDirty && this.dirty);
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  statusLabel(status: string | null | undefined) {
    if (!status) return '-';
    const normalized = status.trim().toLowerCase();
    if (normalized === 'active') return this.t('master.value.active', 'Active');
    if (normalized === 'inactive') return this.t('master.value.inactive', 'Inactive');
    return this.t(`themeMaster.status.${normalized}`, status);
  }

  fieldError(field: string) {
    return this.fieldErrors[field]?.[0] ?? '';
  }

  setSettingValue(setting: ThemeSetting, value: string | null) {
    setting.value = value;
    this.dirty = true;
  }

  colorValue(setting: ThemeSetting) {
    return setting.value?.startsWith('#') ? setting.value : '#000000';
  }

  fontValue(setting: ThemeSetting): ThemeFontSetting {
    try {
      return { family: 'Raleway', size: '14', weight: '400', color: '#000000', ...JSON.parse(setting.value || '{}') };
    } catch {
      return { family: 'Raleway', size: '14', weight: '400', color: '#000000' };
    }
  }

  updateFont(setting: ThemeSetting, field: keyof ThemeFontSetting, value: string) {
    const font = this.fontValue(setting);
    font[field] = value;
    setting.value = JSON.stringify(font);
    this.dirty = true;
  }

  emitUpload(assetKey: string, event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    this.uploadAsset.emit({ assetKey, file });
    input.value = '';
  }

  selectGroup(group: string) {
    this.activeGroup = group;
    this.settingSearch = '';
  }

  get activeGuidance() {
    const groups = this.visibleGroupNames;
    const visibleKeys = new Set(groups.flatMap(group => this.settingsForGroup(group).map(setting => setting.key)));
    return this.lookups.settingGuidance.filter(item => visibleKeys.has(item.key));
  }

  get visibleGroupNames() {
    const query = this.settingSearch.trim().toLowerCase();
    if (query) {
      return this.groupNames.filter(group => this.settingsForGroup(group).length > 0);
    }
    return this.activeGroup ? [this.activeGroup] : this.groupNames.slice(0, 1);
  }

  settingsForGroup(group: string) {
    const settings = this.groupedSettings[group] ?? [];
    const query = this.settingSearch.trim().toLowerCase();
    if (!query) return settings;
    return settings.filter(setting =>
      [setting.label, setting.key, setting.group, setting.type].some(value => value.toLowerCase().includes(query)),
    );
  }

  private resetDraft() {
    this.themeName = this.theme?.themeName ?? '';
    this.status = this.theme?.status ?? this.lookups.statuses[0] ?? 'Active';
    const existing = new Map((this.theme?.settings ?? []).map(setting => [setting.key, setting]));
    this.settings = this.lookups.settingGuidance.map(item => {
      const saved = existing.get(item.key);
      return {
        key: item.key,
        type: item.type,
        value: saved?.value ?? item.defaultValue ?? '',
        label: item.label,
        group: item.group,
        displayOrder: item.number,
      };
    });
    this.groupedSettings = this.settings.reduce<Record<string, ThemeSetting[]>>((groups, setting) => {
      groups[setting.group] = [...(groups[setting.group] ?? []), setting];
      return groups;
    }, {});
    this.groupNames = Object.keys(this.groupedSettings);
    if (!this.activeGroup || !this.groupedSettings[this.activeGroup]) this.activeGroup = this.groupNames[0] ?? '';
    this.settingSearch = '';
    this.dirty = false;
  }
}
