import { Injectable, computed, inject, signal } from '@angular/core';
import { AuthService } from '../../../core/auth/auth.service';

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
  private readonly configSignal = signal<ShellTopFilterConfig>(DEFAULT_FILTER_CONFIG);

  readonly config = this.configSignal.asReadonly();
  readonly fields = computed(() => this.config().fields);
  readonly values = signal<ShellTopFilterValues>(this.defaultValues(DEFAULT_FILTER_CONFIG));
  readonly appliedValues = signal<ShellTopFilterValues>(this.defaultValues(DEFAULT_FILTER_CONFIG));
  readonly activeFilterCount = computed(() => this.countActiveFilters(this.values()));
  readonly appliedFilterCount = computed(() => this.countActiveFilters(this.appliedValues()));

  register(config: ShellTopFilterConfig): () => void {
    this.configSignal.set(config);
    const values = this.defaultValues(config);
    this.values.set(values);
    this.appliedValues.set(values);
    this.syncHotelContext(config, values);
    return () => {
      if (this.configSignal().screenId === config.screenId) {
        this.resetToDefault();
      }
    };
  }

  update(config: ShellTopFilterConfig): void {
    this.configSignal.set(config);
    const values = this.defaultValues(config);
    this.values.set(values);
    this.appliedValues.set(values);
    this.syncHotelContext(config, values);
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

  private syncHotelContext(config: ShellTopFilterConfig, values: ShellTopFilterValues, changedFieldId = 'hotelId') {
    if (changedFieldId !== 'hotelId') return;

    const hotelId = values['hotelId']?.trim();
    if (!hotelId) return;

    const hotelField = config.fields.find(field => field.id === 'hotelId');
    const hotelName = hotelField?.options?.find(option => option.value === hotelId)?.label?.trim();

    this.auth.setSelectedHotelContext?.(hotelId, hotelName);
  }
}
