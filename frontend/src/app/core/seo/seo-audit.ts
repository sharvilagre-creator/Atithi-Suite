import type { SeoJsonLd, SeoPageMetadata } from './seo.service';

export type SeoAuditSeverity = 'error' | 'warning';

export interface SeoAuditPage extends SeoPageMetadata {
  url: string;
}

export interface SeoAuditIssue {
  severity: SeoAuditSeverity;
  code: string;
  url: string;
  message: string;
}

export interface SeoAuditResult {
  valid: boolean;
  issues: SeoAuditIssue[];
}

export function auditSeoPages(pages: SeoAuditPage[]): SeoAuditResult {
  const issues: SeoAuditIssue[] = [];
  const titleIndex = new Map<string, string[]>();
  const descriptionIndex = new Map<string, string[]>();

  for (const page of pages) {
    const robots = `${page.robots ?? ''}`.toLowerCase();
    const indexable = !robots.includes('noindex');
    const title = clean(page.title);
    const description = clean(page.description);

    if (indexable && !title) {
      issues.push(issue('error', 'missing-title', page.url, 'Indexable pages must have a title.'));
    }

    if (indexable && !description) {
      issues.push(issue('error', 'missing-description', page.url, 'Indexable pages must have a description.'));
    }

    if (title.length > 70) {
      issues.push(issue('warning', 'long-title', page.url, 'SEO title is longer than 70 characters.'));
    }

    if (description.length > 160) {
      issues.push(issue('warning', 'long-description', page.url, 'SEO description is longer than 160 characters.'));
    }

    if (indexable && title) {
      pushIndex(titleIndex, title.toLowerCase(), page.url);
    }

    if (indexable && description) {
      pushIndex(descriptionIndex, description.toLowerCase(), page.url);
    }

    for (const entry of jsonLdEntries(page.jsonLd)) {
      if (!isValidJsonLd(entry)) {
        issues.push(issue('error', 'invalid-json-ld', page.url, 'JSON-LD entries must include @context and @type.'));
      }
    }
  }

  addDuplicateIssues(issues, titleIndex, 'duplicate-title', 'Indexable pages should not share the same SEO title.');
  addDuplicateIssues(issues, descriptionIndex, 'duplicate-description', 'Indexable pages should not share the same SEO description.');

  return {
    valid: issues.every(item => item.severity !== 'error'),
    issues,
  };
}

function issue(severity: SeoAuditSeverity, code: string, url: string, message: string): SeoAuditIssue {
  return { severity, code, url, message };
}

function pushIndex(index: Map<string, string[]>, key: string, url: string) {
  index.set(key, [...(index.get(key) ?? []), url]);
}

function addDuplicateIssues(
  issues: SeoAuditIssue[],
  index: Map<string, string[]>,
  code: string,
  message: string
) {
  for (const urls of index.values()) {
    if (urls.length < 2) {
      continue;
    }

    for (const url of urls) {
      issues.push(issue('error', code, url, message));
    }
  }
}

function jsonLdEntries(value: SeoPageMetadata['jsonLd']): SeoJsonLd[] {
  if (!value) {
    return [];
  }

  return Array.isArray(value) ? value : [value];
}

function isValidJsonLd(value: SeoJsonLd) {
  return Boolean(clean(value['@context']) && clean(value['@type']));
}

function clean(value: unknown) {
  return `${value ?? ''}`.trim();
}
