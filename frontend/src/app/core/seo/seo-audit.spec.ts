import { auditSeoPages } from './seo-audit';

describe('auditSeoPages', () => {
  it('passes unique indexable pages with valid JSON-LD', () => {
    const result = auditSeoPages([
      {
        url: '/',
        title: 'Atithi Suite - Hotel Booking',
        description: 'Book hotels across India with instant confirmation.',
        jsonLd: { '@context': 'https://schema.org', '@type': 'WebSite' },
      },
      {
        url: '/accommodation',
        title: 'Rooms and Suites - Atithi Suite',
        description: 'Explore rooms and suites with live availability.',
        jsonLd: { '@context': 'https://schema.org', '@type': 'BreadcrumbList' },
      },
    ]);

    expect(result.valid).toBe(true);
    expect(result.issues).toEqual([]);
  });

  it('flags missing metadata, duplicates, and invalid JSON-LD', () => {
    const result = auditSeoPages([
      {
        url: '/one',
        title: 'Duplicate Title',
        description: 'Duplicate description.',
        jsonLd: { '@context': 'https://schema.org' },
      },
      {
        url: '/two',
        title: 'Duplicate Title',
        description: 'Duplicate description.',
      },
      {
        url: '/missing',
        title: '',
        description: '',
      },
      {
        url: '/search',
        title: '',
        description: '',
        robots: 'noindex,follow',
      },
    ]);

    expect(result.valid).toBe(false);
    expect(result.issues.map(issue => issue.code)).toEqual(expect.arrayContaining([
      'duplicate-title',
      'duplicate-description',
      'invalid-json-ld',
      'missing-title',
      'missing-description',
    ]));
    expect(result.issues.some(issue => issue.url === '/search')).toBe(false);
  });
});
