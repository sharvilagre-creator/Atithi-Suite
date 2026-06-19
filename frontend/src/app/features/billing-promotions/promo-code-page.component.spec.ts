import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { ShellTopFilterDrawerService } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PromoCodePageComponent } from './promo-code-page.component';

describe('PromoCodePageComponent', () => {
  let fixture: ComponentFixture<PromoCodePageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = billingPromotionsService();
    await TestBed.configureTestingModule({
      imports: [PromoCodePageComponent],
      providers: [
        { provide: BillingPromotionsService, useValue: service },
        ShellTopFilterDrawerService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PromoCodePageComponent);
    fixture.detectChanges();
  });

  it('moves promo code filters except search into the top drawer', () => {
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('input[type="search"]')).not.toBeNull();
    expect(fixture.nativeElement.querySelectorAll('header.promo-toolbar select').length).toBe(0);
    expect(shellFilters.fields().map(field => field.id)).toEqual(['hotelId', 'discountType', 'status']);

    shellFilters.setFilter('hotelId', 'hotel-1');
    shellFilters.setFilter('discountType', 'FixedAmount');
    shellFilters.setFilter('status', 'Expired');
    shellFilters.applyFilters();

    expect(service['listPromoCodes']).toHaveBeenLastCalledWith(expect.objectContaining({
      page: 1,
      hotelId: 'hotel-1',
      discountType: 'FixedAmount',
      status: 'Expired',
    }));
  });
});

function billingPromotionsService() {
  return {
    getLookups: vi.fn(() => of({
      hotels: [{ id: 'hotel-1', code: 'HTL', name: 'Atithi Test Hotel', status: 'Active' }],
      roomTypes: [{ id: 'room-type-1', code: 'DLX', name: 'Deluxe', status: 'Active', parentId: 'hotel-1' }],
      ratePlans: [{ id: 'rate-plan-1', code: 'BAR', name: 'Best Available Rate', status: 'Active', parentId: 'hotel-1' }],
      discountTypes: ['Percentage', 'FixedAmount', 'FreeNight', 'PackageDiscount'],
      statuses: ['Active', 'Inactive', 'Expired'],
    })),
    listPromoCodes: vi.fn(() => of({
      items: [{
        id: 'promo-1',
        hotelId: 'hotel-1',
        hotelName: 'Atithi Test Hotel',
        promoCode: 'SUMMER25',
        promoName: 'Summer 25',
        discountType: 'Percentage',
        discountValue: 25,
        minimumBookingAmount: 1000,
        maximumDiscountAmount: 500,
        validFrom: '2026-06-01',
        validTo: '2026-06-30',
        usageLimit: 100,
        perCustomerLimit: 1,
        usedCount: 5,
        applicableRoomTypeIds: ['room-type-1'],
        applicableRatePlanIds: ['rate-plan-1'],
        status: 'Active',
        description: 'Seasonal promo',
      }],
      totalCount: 1,
      page: 1,
      size: 20,
      pageSize: 20,
    })),
    createPromoCode: vi.fn(() => of({})),
    updatePromoCode: vi.fn(() => of(null)),
    deletePromoCode: vi.fn(() => of(null)),
  };
}
