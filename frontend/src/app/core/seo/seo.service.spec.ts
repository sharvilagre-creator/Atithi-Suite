import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject } from 'rxjs';
import { SeoService } from './seo.service';

describe('SeoService', () => {
  let service: SeoService;
  let documentRef: Document;
  let title: { setTitle: ReturnType<typeof vi.fn> };
  let meta: { updateTag: ReturnType<typeof vi.fn>; removeTag: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    title = { setTitle: vi.fn() };
    meta = { updateTag: vi.fn(), removeTag: vi.fn() };

    TestBed.configureTestingModule({
      providers: [
        SeoService,
        { provide: Title, useValue: title },
        { provide: Meta, useValue: meta },
        { provide: Router, useValue: { url: '/hotels/demo', events: new Subject() } },
        { provide: ActivatedRoute, useValue: { snapshot: { data: {} }, firstChild: null } },
      ],
    });

    service = TestBed.inject(SeoService);
    documentRef = TestBed.inject(DOCUMENT);
    documentRef
      .querySelectorAll('link[rel="canonical"], link[data-seo-alternate="true"], script[data-seo-json-ld="true"]')
      .forEach(node => node.remove());
  });

  it('applies page metadata, canonical links, social tags, and JSON-LD', () => {
    service.apply({
      title: 'Localized Hotel SEO',
      description: 'Localized hotel description.',
      url: '/hotels/atithi-bayfront',
      image: '/assets/hotel.jpg',
      locale: 'en_IN',
      jsonLd: service.buildBreadcrumbJsonLd([
        { name: 'Home', url: '/' },
        { name: 'Hotel', url: '/hotels/atithi-bayfront' },
      ]),
    });

    expect(title.setTitle).toHaveBeenCalledWith('Localized Hotel SEO');
    expect(meta.updateTag).toHaveBeenCalledWith({ name: 'description', content: 'Localized hotel description.' });
    expect(meta.updateTag).toHaveBeenCalledWith({ property: 'og:url', content: 'http://localhost:4200/hotels/atithi-bayfront' });
    expect(meta.updateTag).toHaveBeenCalledWith({ name: 'twitter:image', content: 'http://localhost:4200/assets/hotel.jpg' });
    expect(documentRef.querySelector('link[rel="canonical"]')?.getAttribute('href')).toBe('http://localhost:4200/hotels/atithi-bayfront');
    expect(documentRef.documentElement.getAttribute('lang')).toBe('en-IN');
    expect(documentRef.querySelector('script[data-seo-json-ld="true"]')?.textContent).toContain('BreadcrumbList');
  });

  it('builds hotel and room structured data without empty optional fields', () => {
    const hotelJson = service.buildHotelJsonLd({
      name: 'Atithi Bayfront',
      description: 'Sea-facing hotel.',
      url: '/hotels/atithi-bayfront',
      address: { addressLocality: 'Mumbai', addressRegion: 'Maharashtra' },
      aggregateRating: { ratingValue: 4.8, reviewCount: 10 },
    });
    const roomJson = service.buildRoomJsonLd({
      name: 'Deluxe Room',
      url: '/accommodation/deluxe-room',
      maxGuests: 2,
      amenities: ['Breakfast'],
      price: 9800,
      currency: 'INR',
    });

    expect(hotelJson['@type']).toBe('Hotel');
    expect(hotelJson['aggregateRating']).toEqual(expect.objectContaining({ reviewCount: 10 }));
    expect(roomJson['@type']).toBe('HotelRoom');
    expect(roomJson['offers']).toEqual(expect.objectContaining({ price: 9800, priceCurrency: 'INR' }));
  });
});
