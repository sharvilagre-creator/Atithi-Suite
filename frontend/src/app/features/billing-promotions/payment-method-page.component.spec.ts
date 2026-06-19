import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { BillingPromotionsService } from '../../core/services/billing-promotions.service';
import { ShellTopFilterDrawerService } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PaymentMethodPageComponent } from './payment-method-page.component';

describe('PaymentMethodPageComponent', () => {
  let fixture: ComponentFixture<PaymentMethodPageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = billingPromotionsService();
    await TestBed.configureTestingModule({
      imports: [PaymentMethodPageComponent],
      providers: [
        { provide: BillingPromotionsService, useValue: service },
        ShellTopFilterDrawerService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PaymentMethodPageComponent);
    fixture.detectChanges();
  });

  it('moves payment method filters except search into the top drawer', () => {
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('input[type="search"]')).not.toBeNull();
    expect(fixture.nativeElement.querySelectorAll('header.billing-toolbar select').length).toBe(0);
    expect(shellFilters.fields().map(field => field.id)).toEqual(['status']);

    shellFilters.setFilter('status', 'Inactive');
    shellFilters.applyFilters();

    expect(service['listPaymentMethods']).toHaveBeenLastCalledWith(expect.objectContaining({
      page: 1,
      status: 'Inactive',
    }));
  });
});

function billingPromotionsService() {
  return {
    listPaymentMethods: vi.fn(() => of({
      items: [{
        id: 1,
        paymentMethodCode: 'CASH',
        paymentMethodName: 'Cash',
        requiresReferenceNumber: false,
        isOnline: false,
        displayOrder: 1,
        status: 'Active',
      }],
      totalCount: 1,
      page: 1,
      size: 20,
      pageSize: 20,
    })),
    createPaymentMethod: vi.fn(() => of({})),
    updatePaymentMethod: vi.fn(() => of(null)),
    deletePaymentMethod: vi.fn(() => of(null)),
  };
}
