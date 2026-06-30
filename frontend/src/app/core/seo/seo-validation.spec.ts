import {
  SEO_DESCRIPTION_MAX_LENGTH,
  SEO_TITLE_MAX_LENGTH,
  validateSeoMetadata,
} from './seo-validation';

describe('validateSeoMetadata', () => {
  it('accepts empty values and recommended metadata lengths', () => {
    expect(validateSeoMetadata({
      seoTitle: 'Ocean View Suite in Mumbai',
      seoDescription: 'Book an ocean view suite with breakfast, live availability, and secure confirmation.',
    })).toEqual({ valid: true, errors: {} });
  });

  it('rejects overlong values and markup/control characters', () => {
    const result = validateSeoMetadata({
      seoTitle: 'T'.repeat(SEO_TITLE_MAX_LENGTH + 1),
      seoDescription: `Book now ${'<strong>today</strong>'.padEnd(SEO_DESCRIPTION_MAX_LENGTH + 1, '.')}`,
    });

    expect(result.valid).toBe(false);
    expect(result.errors.seoTitle).toContain(String(SEO_TITLE_MAX_LENGTH));
    expect(result.errors.seoDescription).toContain(String(SEO_DESCRIPTION_MAX_LENGTH));
  });

  it('rejects markup even when the field is under the max length', () => {
    const result = validateSeoMetadata({
      seoTitle: 'Valid title',
      seoDescription: '<strong>Book now</strong>',
    });

    expect(result.valid).toBe(false);
    expect(result.errors.seoDescription).toContain('HTML');
  });
});
