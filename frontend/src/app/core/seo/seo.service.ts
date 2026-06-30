import { DOCUMENT } from '@angular/common';
import { Injectable, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { environment } from '../../../environments/environment';

declare global {
  interface Window {
    dataLayer?: unknown[];
    gtag?: (...args: unknown[]) => void;
  }
}

export type SeoJsonLd = Record<string, unknown>;

export interface SeoAlternateLink {
  hrefLang: string;
  url: string;
}

export interface SeoPageMetadata {
  title?: string | null;
  description?: string | null;
  url?: string | null;
  image?: string | null;
  type?: string | null;
  robots?: string | null;
  locale?: string | null;
  siteName?: string | null;
  keywords?: string | string[] | null;
  alternates?: SeoAlternateLink[] | null;
  jsonLd?: SeoJsonLd | SeoJsonLd[] | null;
}

export interface SeoBreadcrumbItem {
  name: string;
  url: string;
}

export interface SeoHotelInput {
  name: string;
  description?: string | null;
  url?: string | null;
  imageUrls?: string[] | null;
  telephone?: string | null;
  email?: string | null;
  address?: {
    streetAddress?: string | null;
    addressLocality?: string | null;
    addressRegion?: string | null;
    postalCode?: string | null;
    addressCountry?: string | null;
  } | null;
  aggregateRating?: {
    ratingValue: number;
    reviewCount: number;
  } | null;
  priceRange?: string | null;
}

export interface SeoRoomInput {
  name: string;
  description?: string | null;
  url?: string | null;
  imageUrls?: string[] | null;
  maxGuests?: number | null;
  amenities?: string[] | null;
  hotelName?: string | null;
  price?: number | null;
  currency?: string | null;
}

const DEFAULT_SITE_NAME = 'Atithi Suite';
const DEFAULT_TITLE = 'Atithi Suite - Find Your Perfect Stay in India';
const DEFAULT_DESCRIPTION = 'Book hotels across India with live availability, secure payment, and instant confirmation.';
const DEFAULT_IMAGE = '/assets/brand/atithi-logo-hz.png';
const DEFAULT_LOCALE = 'en_IN';
const INDEX_FOLLOW = 'index,follow';
const NOINDEX_NOFOLLOW = 'noindex,nofollow';
const PRIVATE_ROUTE_PREFIXES = ['/admin', '/owner', '/auth', '/account', '/bookings'];

@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly router = inject(Router, { optional: true });
  private readonly route = inject(ActivatedRoute, { optional: true });
  private readonly document = inject(DOCUMENT);
  private routerBindingStarted = false;
  private analyticsInitialized = false;

  initRouterBinding() {
    this.initCrawlerIntegrations();

    if (this.routerBindingStarted) {
      return;
    }

    if (!this.router || !this.route) {
      return;
    }

    this.routerBindingStarted = true;
    queueMicrotask(() => this.applyFromRoute());
    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe(() => this.applyFromRoute());
  }

  apply(input: SeoPageMetadata) {
    const title = cleanText(input.title) || DEFAULT_TITLE;
    const description = cleanText(input.description) || DEFAULT_DESCRIPTION;
    const canonicalUrl = this.absoluteUrl(input.url || this.currentCanonicalPath());
    const imageUrl = this.absoluteUrl(input.image || DEFAULT_IMAGE);
    const siteName = cleanText(input.siteName) || DEFAULT_SITE_NAME;
    const locale = cleanText(input.locale) || DEFAULT_LOCALE;
    const robots = cleanText(input.robots) || this.defaultRobots(this.currentPathname());
    const type = cleanText(input.type) || 'website';

    this.title.setTitle(title);
    this.setNameTag('description', description);
    this.setNameTag('robots', robots);
    this.setNameTag('keywords', normalizeKeywords(input.keywords));
    this.setNameTag('twitter:card', 'summary_large_image');
    this.setNameTag('twitter:title', title);
    this.setNameTag('twitter:description', description);
    this.setNameTag('twitter:image', imageUrl);
    this.setPropertyTag('og:title', title);
    this.setPropertyTag('og:description', description);
    this.setPropertyTag('og:type', type);
    this.setPropertyTag('og:url', canonicalUrl);
    this.setPropertyTag('og:image', imageUrl);
    this.setPropertyTag('og:site_name', siteName);
    this.setPropertyTag('og:locale', locale);
    this.setCanonical(canonicalUrl);
    this.setAlternateLinks(input.alternates ?? []);
    this.setDocumentLanguage(locale);
    this.setJsonLd(input.jsonLd);
  }

  buildWebsiteJsonLd(url = '/'): SeoJsonLd {
    return {
      '@context': 'https://schema.org',
      '@type': 'WebSite',
      name: DEFAULT_SITE_NAME,
      url: this.absoluteUrl(url),
      potentialAction: {
        '@type': 'SearchAction',
        target: `${this.absoluteUrl('/booking-search')}?destination={search_term_string}`,
        'query-input': 'required name=search_term_string',
      },
    };
  }

  buildBreadcrumbJsonLd(items: SeoBreadcrumbItem[]): SeoJsonLd {
    return {
      '@context': 'https://schema.org',
      '@type': 'BreadcrumbList',
      itemListElement: items.map((item, index) => ({
        '@type': 'ListItem',
        position: index + 1,
        name: item.name,
        item: this.absoluteUrl(item.url),
      })),
    };
  }

  buildHotelJsonLd(input: SeoHotelInput): SeoJsonLd {
    const payload: SeoJsonLd = {
      '@context': 'https://schema.org',
      '@type': 'Hotel',
      name: input.name,
      description: input.description || undefined,
      url: this.absoluteUrl(input.url || this.currentCanonicalPath()),
      image: input.imageUrls?.filter(Boolean).map(url => this.absoluteUrl(url)) ?? undefined,
      telephone: input.telephone || undefined,
      email: input.email || undefined,
      priceRange: input.priceRange || undefined,
    };

    if (input.address) {
      payload['address'] = {
        '@type': 'PostalAddress',
        streetAddress: input.address.streetAddress || undefined,
        addressLocality: input.address.addressLocality || undefined,
        addressRegion: input.address.addressRegion || undefined,
        postalCode: input.address.postalCode || undefined,
        addressCountry: input.address.addressCountry || 'IN',
      };
    }

    if (input.aggregateRating && input.aggregateRating.reviewCount > 0) {
      payload['aggregateRating'] = {
        '@type': 'AggregateRating',
        ratingValue: input.aggregateRating.ratingValue,
        reviewCount: input.aggregateRating.reviewCount,
      };
    }

    return stripUndefined(payload);
  }

  buildRoomJsonLd(input: SeoRoomInput): SeoJsonLd {
    return stripUndefined({
      '@context': 'https://schema.org',
      '@type': 'HotelRoom',
      name: input.name,
      description: input.description || undefined,
      url: this.absoluteUrl(input.url || this.currentCanonicalPath()),
      image: input.imageUrls?.filter(Boolean).map(url => this.absoluteUrl(url)) ?? undefined,
      occupancy: input.maxGuests ? { '@type': 'QuantitativeValue', maxValue: input.maxGuests } : undefined,
      amenityFeature: input.amenities?.filter(Boolean).map(name => ({
        '@type': 'LocationFeatureSpecification',
        name,
        value: true,
      })),
      containedInPlace: input.hotelName ? { '@type': 'Hotel', name: input.hotelName } : undefined,
      offers: input.price ? {
        '@type': 'Offer',
        price: input.price,
        priceCurrency: input.currency || 'INR',
        availability: 'https://schema.org/InStock',
      } : undefined,
    });
  }

  absoluteUrl(value: string): string {
    const trimmed = cleanText(value) || '/';
    if (/^https?:\/\//i.test(trimmed)) {
      return trimmed;
    }

    const base = cleanText(environment.siteUrl) || this.document.location.origin;
    const path = trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
    return new URL(path, base).toString();
  }

  private applyFromRoute() {
    if (!this.route) {
      return;
    }

    const active = deepestRoute(this.route);
    const routeSeo = active.snapshot.data['seo'] as SeoPageMetadata | undefined;
    const canonicalPath = this.currentCanonicalPath();
    this.apply({
      ...routeSeo,
      url: routeSeo?.url || canonicalPath,
      robots: routeSeo?.robots || this.defaultRobots(canonicalPath),
    });
    this.trackPageView();
  }

  private currentCanonicalPath() {
    return this.router?.url.split('?')[0].split('#')[0] || this.document.location.pathname || '/';
  }

  private currentPathname() {
    return this.document.location.pathname || this.currentCanonicalPath();
  }

  private defaultRobots(path: string) {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return PRIVATE_ROUTE_PREFIXES.some(prefix => normalized === prefix || normalized.startsWith(`${prefix}/`))
      ? NOINDEX_NOFOLLOW
      : INDEX_FOLLOW;
  }

  private setNameTag(name: string, content?: string | null) {
    this.setTag(`name="${name}"`, content, { name });
  }

  private setPropertyTag(property: string, content?: string | null) {
    this.setTag(`property="${property}"`, content, { property });
  }

  private setTag(selector: string, content: string | null | undefined, identity: { name?: string; property?: string }) {
    const normalized = cleanText(content);
    if (!normalized) {
      this.meta.removeTag(selector);
      return;
    }

    this.meta.updateTag({ ...identity, content: normalized });
  }

  private setCanonical(url: string) {
    let link = this.document.querySelector<HTMLLinkElement>('link[rel="canonical"]');
    if (!link) {
      link = this.document.createElement('link');
      link.setAttribute('rel', 'canonical');
      this.document.head.appendChild(link);
    }

    link.setAttribute('href', url);
  }

  private setAlternateLinks(alternates: readonly SeoAlternateLink[]) {
    this.document.querySelectorAll('link[data-seo-alternate="true"]').forEach(link => link.remove());

    for (const alternate of alternates) {
      const hrefLang = cleanText(alternate.hrefLang);
      const url = cleanText(alternate.url);
      if (!hrefLang || !url) {
        continue;
      }

      const link = this.document.createElement('link');
      link.setAttribute('rel', 'alternate');
      link.setAttribute('hreflang', hrefLang);
      link.setAttribute('href', this.absoluteUrl(url));
      link.setAttribute('data-seo-alternate', 'true');
      this.document.head.appendChild(link);
    }
  }

  private setDocumentLanguage(locale: string) {
    const language = locale.replace('_', '-');
    this.document.documentElement.setAttribute('lang', language);
  }

  private setJsonLd(value: SeoJsonLd | SeoJsonLd[] | null | undefined) {
    this.document
      .querySelectorAll('script[type="application/ld+json"][data-seo-json-ld="true"]')
      .forEach(script => script.remove());

    const entries = Array.isArray(value) ? value : value ? [value] : [];
    for (const entry of entries) {
      const script = this.document.createElement('script');
      script.type = 'application/ld+json';
      script.setAttribute('data-seo-json-ld', 'true');
      script.textContent = JSON.stringify(stripUndefined(entry));
      this.document.head.appendChild(script);
    }
  }

  private initCrawlerIntegrations() {
    this.setNameTag('google-site-verification', environment.googleSearchConsoleVerification);

    const measurementId = cleanText(environment.googleAnalyticsId);
    if (!measurementId || this.analyticsInitialized) {
      return;
    }

    const win = this.document.defaultView;
    if (!win) {
      return;
    }

    this.analyticsInitialized = true;
    win.dataLayer = win.dataLayer ?? [];
    win.gtag = win.gtag ?? ((...args: unknown[]) => {
      win.dataLayer?.push(args);
    });
    win.gtag('js', new Date());
    win.gtag('config', measurementId, { send_page_view: false });

    if (!this.document.querySelector(`script[data-seo-analytics="${measurementId}"]`)) {
      const script = this.document.createElement('script');
      script.async = true;
      script.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(measurementId)}`;
      script.setAttribute('data-seo-analytics', measurementId);
      this.document.head.appendChild(script);
    }
  }

  private trackPageView() {
    const measurementId = cleanText(environment.googleAnalyticsId);
    const gtag = this.document.defaultView?.gtag;
    if (!measurementId || !gtag) {
      return;
    }

    const pagePath = this.currentCanonicalPath();
    gtag('event', 'page_view', {
      page_title: this.document.title,
      page_location: this.absoluteUrl(pagePath),
      page_path: pagePath,
    });
  }
}

function deepestRoute(route: ActivatedRoute): ActivatedRoute {
  let current = route;
  while (current.firstChild) {
    current = current.firstChild;
  }
  return current;
}

function cleanText(value: unknown): string {
  return `${value ?? ''}`.trim();
}

function normalizeKeywords(value: SeoPageMetadata['keywords']) {
  if (Array.isArray(value)) {
    return value.map(cleanText).filter(Boolean).join(', ');
  }

  return cleanText(value);
}

function stripUndefined<T extends Record<string, unknown>>(source: T): T {
  return Object.entries(source).reduce((acc, [key, value]) => {
    if (value === undefined || value === null || value === '') {
      return acc;
    }

    if (Array.isArray(value) && value.length === 0) {
      return acc;
    }

    acc[key as keyof T] = value as T[keyof T];
    return acc;
  }, {} as T);
}
