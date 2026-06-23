import { Injectable, computed, inject, signal } from '@angular/core';
import { AuthService } from '../../../core/auth/auth.service';
import { HotelScopePreferenceService } from '../../../core/services/hotel-scope-preference.service';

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

const DEFAULT_FILTER_CONFIG: ShellTopFilterConfig = {
  screenId: 'shell-default',
  title: 'Filters',
  fields: [
    {
      id: 'status',
      label: 'Status',
      type: 'select',
      options: [
        { label: '', value: '' },
        { label: 'Active', value: 'Active' },
        { label: 'Arriving', value: 'Arriving' },
        { label: 'Checked In', value: 'Checked In' },
        { label: 'Due Out', value: 'Due Out' },
      ],
    },
    {
      id: 'source',
      label: 'Source',
      type: 'select',
      options: [
        { label: '', value: '' },
        { label: 'Direct', value: 'Direct' },
        { label: 'OTA', value: 'OTA' },
        { label: 'Corporate', value: 'Corporate' },
        { label: 'Travel Agent', value: 'Travel Agent' },
      ],
    },
  ],
};

@Injectable({ providedIn: 'root' })
export class ShellTopFilterDrawerService {
  private readonly auth = inject(AuthService);
  private readonly hotelScope = inject(HotelScopePreferenceService);
  private readonly configSignal = signal<ShellTopFilterConfig>(DEFAULT_FILTER_CONFIG);

  readonly config = this.configSignal.asReadonly();
  readonly fields = computed(() => this.config().fields);
  readonly values = signal<ShellTopFilterValues>(this.defaultValues(DEFAULT_FILTER_CONFIG));
  readonly appliedValues = signal<ShellTopFilterValues>(this.defaultValues(DEFAULT_FILTER_CONFIG));
  readonly activeFilterCount = computed(() => this.countActiveFilters(this.values()));
  readonly appliedFilterCount = computed(() => this.countActiveFilters(this.appliedValues()));

  register(config: ShellTopFilterConfig): () => void {
    const scopedConfig = this.applyHotelScope(config);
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
    const scopedConfig = this.applyHotelScope(config);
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
    this.configSignal.set(DEFAULT_FILTER_CONFIG);
    const values = this.defaultValues(DEFAULT_FILTER_CONFIG);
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
    return this.fields().filter(field => field.countAsActive !== false && !!values[field.id]).length;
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
