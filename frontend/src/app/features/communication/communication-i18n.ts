import { TranslationService } from '../../core/services/translation.service';

export function t(
  translations: TranslationService,
  key: string,
  fallback: string,
  params?: Record<string, string | number>
) {
  return translations.translateOrDefault(key, fallback, params);
}

export function dashKey(value: string | null | undefined) {
  return (value ?? '')
    .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
    .replace(/[\s_]+/g, '-')
    .replace(/-+/g, '-')
    .toLowerCase();
}

export function camelKey(value: string | null | undefined) {
  return dashKey(value).replace(/-([a-z0-9])/g, (_, char: string) => char.toUpperCase());
}

export function channelLabel(translations: TranslationService, value: string | null | undefined) {
  const fallback = value || '-';
  return t(translations, `communication.channel.${camelKey(value)}`, fallback);
}

export function valueLabel(translations: TranslationService, prefix: string, value: string | null | undefined, fallback = value || '-') {
  return t(translations, `${prefix}.${camelKey(value)}`, fallback);
}

export function statusLabel(translations: TranslationService, value: string | null | undefined, fallback = value || '-') {
  const masterKey = `master.value.${dashKey(value)}`;
  const masterValue = translations.translate(masterKey);
  if (masterValue !== masterKey) {
    return masterValue;
  }

  return t(translations, `communication.status.${camelKey(value)}`, fallback);
}

export function countNoun(translations: TranslationService, count: number, singularKey: string, singular: string, pluralKey: string, plural: string) {
  return count === 1 ? t(translations, singularKey, singular) : t(translations, pluralKey, plural);
}
