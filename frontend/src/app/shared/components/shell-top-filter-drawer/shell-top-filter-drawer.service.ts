import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { AuthService } from '../../../core/auth/auth.service';
import { HotelScopePreferenceService } from '../../../core/services/hotel-scope-preference.service';
import { TranslationService } from '../../../core/services/translation.service';
import { normalizeMojibakePayload } from '../../../core/text/mojibake.util';

export type ShellTopFilterFieldType = 'select' | 'date' | 'search' | 'text';
export type ShellTopFilterValues = Record<string, string>;

export interface ShellTopFilterOption {
  readonly label: string;
  readonly value: string;
}

export interface ShellTopFilterField {
  readonly id: string;
  readonly label: string;
  readonly type?: ShellTopFilterFieldType;
  readonly options?: readonly ShellTopFilterOption[];
  readonly placeholder?: string;
  readonly disabled?: boolean;
  readonly defaultValue?: string;
  readonly countAsActive?: boolean;
  readonly width?: 'sm' | 'md' | 'lg';
}

export interface ShellTopFilterConfig {
  readonly screenId: string;
  readonly title?: string;
  readonly summaryText?: string;
  readonly tabLabel?: string;
  readonly fields: readonly ShellTopFilterField[];
  readonly values?: ShellTopFilterValues;
  readonly apply?: (values: ShellTopFilterValues) => void;
  readonly clear?: (values: ShellTopFilterValues) => void;
}

const DEFAULT_FILTER_SCREEN_ID = 'shell-default';

@Injectable({ providedIn: 'root' })
export class ShellTopFilterDrawerService {
  private readonly auth = inject(AuthService);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly translations = inject(TranslationService);
  private readonly configSignal = signal<ShellTopFilterConfig>(this.defaultFilterConfig());

  readonly config = this.configSignal.asReadonly();
  readonly fields = computed(() => this.config().fields);
  readonly values = signal<ShellTopFilterValues>(this.defaultValues(this.configSignal()));
  readonly appliedValues = signal<ShellTopFilterValues>(this.defaultValues(this.configSignal()));
  readonly activeFilterCount = computed(() => this.countActiveFilters(this.values()));
  readonly appliedFilterCount = computed(() => this.countActiveFilters(this.appliedValues()));

  constructor() {
    effect(() => {
      this.translations.activeLanguage();
      if (untracked(() => this.configSignal().screenId) === DEFAULT_FILTER_SCREEN_ID) {
        this.resetToDefault();
      }
    });
  }

  register(config: ShellTopFilterConfig): () => void {
    const scopedConfig = this.applyHotelScope(normalizeMojibakePayload(config));
    this.configSignal.set(scopedConfig);
    const values = this.defaultValues(scopedConfig);
    this.values.set(values);
    this.appliedValues.set(values);
    this.syncHotelContext(scopedConfig, values);
    return () => {
      if (this.configSignal().screenId === scopedConfig.screenId) {
        this.resetToDefault();
      }
    };
  }

  update(config: ShellTopFilterConfig): void {
    const scopedConfig = this.applyHotelScope(normalizeMojibakePayload(config));
    this.configSignal.set(scopedConfig);
    const values = this.defaultValues(scopedConfig);
    this.values.set(values);
    this.appliedValues.set(values);
    this.syncHotelContext(scopedConfig, values);
  }

  setFilter(fieldId: string, value: string): void {
    const nextValues = { ...this.values(), [fieldId]: value };
    this.values.set(nextValues);
    this.syncHotelContext(this.config(), nextValues, fieldId);
  }

  applyFilters(): ShellTopFilterValues {
    const values = { ...this.values() };
    this.appliedValues.set(values);
    this.config().apply?.(values);
    return values;
  }

  clearFilters(): ShellTopFilterValues {
    const values = this.clearValues(this.config());
    this.values.set(values);
    this.appliedValues.set(values);
    this.config().clear?.(values);
    return values;
  }

  private resetToDefault(): void {
    const config = this.defaultFilterConfig();
    this.configSignal.set(config);
    const values = this.defaultValues(config);
    this.values.set(values);
    this.appliedValues.set(values);
  }

  private defaultValues(config: ShellTopFilterConfig): ShellTopFilterValues {
    return Object.fromEntries(
      config.fields.map(field => [field.id, config.values?.[field.id] ?? field.defaultValue ?? ''])
    );
  }

  private clearValues(config: ShellTopFilterConfig): ShellTopFilterValues {
    return Object.fromEntries(config.fields.map(field => [field.id, field.defaultValue ?? '']));
  }

  private countActiveFilters(values: ShellTopFilterValues): number {
    return this.fields().filter(field => this.shouldCountAsActive(field, values[field.id])).length;
  }

  private shouldCountAsActive(field: ShellTopFilterField, value: string | undefined): boolean {
    if (!value?.trim()) {
      return false;
    }

    if (field.id === 'hotelId') {
      return true;
    }

    return field.countAsActive !== false;
  }

  private defaultFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: DEFAULT_FILTER_SCREEN_ID,
      title: this.t('shellFilter.title', 'Filters'),
      fields: [
        {
          id: 'status',
          label: this.t('shellFilter.default.status', 'Status'),
          type: 'select',
          options: [
            { label: '', value: '' },
            { label: this.t('shellFilter.default.option.active', 'Active'), value: 'Active' },
            { label: this.t('shellFilter.default.option.arriving', 'Arriving'), value: 'Arriving' },
            { label: this.t('shellFilter.default.option.checkedIn', 'Checked In'), value: 'Checked In' },
            { label: this.t('shellFilter.default.option.dueOut', 'Due Out'), value: 'Due Out' },
          ],
        },
        {
          id: 'source',
          label: this.t('shellFilter.default.source', 'Source'),
          type: 'select',
          options: [
            { label: '', value: '' },
            { label: this.t('shellFilter.default.option.direct', 'Direct'), value: 'Direct' },
            { label: this.t('shellFilter.default.option.ota', 'OTA'), value: 'OTA' },
            { label: this.t('shellFilter.default.option.corporate', 'Corporate'), value: 'Corporate' },
            { label: this.t('shellFilter.default.option.travelAgent', 'Travel Agent'), value: 'Travel Agent' },
          ],
        },
      ],
    };
  }

  private t(key: string, defaultValue: string) {
    return this.translations.translateOrDefault(key, defaultValue);
  }

  private applyHotelScope(config: ShellTopFilterConfig): ShellTopFilterConfig {
    const values = { ...(config.values ?? {}) };
    const fields = config.fields.map(field => {
      if (field.id !== 'hotelId' || (field.type ?? 'select') !== 'select') {
        return field;
      }

      const scopedField = this.scopedHotelField(field);
      const allowedValues = new Set((scopedField.options ?? []).map(option => option.value));
      const currentValue = values[field.id] ?? scopedField.defaultValue ?? '';
      if (currentValue && !allowedValues.has(currentValue)) {
        values[field.id] = scopedField.defaultValue ?? firstHotelOptionValue(scopedField.options) ?? '';
      } else if (currentValue) {
        values[field.id] = currentValue;
      } else if (!currentValue && scopedField.defaultValue) {
        values[field.id] = scopedField.defaultValue;
      }

      return scopedField;
    });

    return { ...config, fields, values };
  }

  private scopedHotelField(field: ShellTopFilterField): ShellTopFilterField {
    const options = field.options ?? [];
    const emptyOptions = options.filter(option => option.value === '');
    const hotelOptions = this.hotelScope.filterById(
      options.filter(option => option.value !== ''),
      option => option.value
    );
    const scopedOptions = [...emptyOptions, ...hotelOptions];
    const firstHotelValue = firstHotelOptionValue(scopedOptions);
    const selectedHotelIds = this.hotelScope.selectedHotelIds();
    const allowedHotelIds = this.hotelScope.allowedHotelIds();
    const shouldDefaultSingleHotel = allowedHotelIds.length === 1 && hotelOptions.length === 1;
    const defaultValue = field.defaultValue && this.hotelScope.isHotelAllowed(field.defaultValue)
      ? field.defaultValue
      : shouldDefaultSingleHotel
        ? firstHotelValue
        : selectedHotelIds.length > 0
          ? undefined
          : undefined;

    return {
      ...field,
      options: scopedOptions,
      defaultValue,
    };
  }

  private syncHotelContext(config: ShellTopFilterConfig, values: ShellTopFilterValues, changedFieldId = 'hotelId') {
    if (changedFieldId !== 'hotelId') return;

    const hotelId = values['hotelId']?.trim();
    if (!hotelId) return;

    const hotelField = config.fields.find(field => field.id === 'hotelId');
    const hotelName = hotelField?.options?.find(option => option.value === hotelId)?.label?.trim();

    this.auth.setSelectedHotelContext?.(hotelId, hotelName);
  }
}

function firstHotelOptionValue(options: readonly ShellTopFilterOption[] | undefined) {
  return options?.find(option => option.value)?.value;
}
