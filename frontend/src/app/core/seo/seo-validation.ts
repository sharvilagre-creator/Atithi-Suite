export const SEO_TITLE_MAX_LENGTH = 70;
export const SEO_DESCRIPTION_MAX_LENGTH = 160;

export interface SeoMetadataValidationInput {
  seoTitle?: string | null;
  seoDescription?: string | null;
}

export interface SeoMetadataValidationResult {
  valid: boolean;
  errors: {
    seoTitle?: string;
    seoDescription?: string;
  };
}

export function validateSeoMetadata(input: SeoMetadataValidationInput): SeoMetadataValidationResult {
  const errors: SeoMetadataValidationResult['errors'] = {};
  validateField(errors, 'seoTitle', input.seoTitle, SEO_TITLE_MAX_LENGTH);
  validateField(errors, 'seoDescription', input.seoDescription, SEO_DESCRIPTION_MAX_LENGTH);

  return {
    valid: Object.keys(errors).length === 0,
    errors,
  };
}

function validateField(
  errors: SeoMetadataValidationResult['errors'],
  field: keyof SeoMetadataValidationResult['errors'],
  value: string | null | undefined,
  maxLength: number
) {
  const normalized = `${value ?? ''}`.trim();
  if (!normalized) {
    return;
  }

  if (normalized.length > maxLength) {
    errors[field] = `Must be ${maxLength} characters or fewer.`;
    return;
  }

  if (/[<>\u0000-\u001F\u007F]/.test(normalized)) {
    errors[field] = 'Must not contain HTML tags or control characters.';
  }
}
