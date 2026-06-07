import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { linenPageProviders } from './linen-component-test-support.test-support';
import { LinenStockBalancePageComponent } from './linen-stock-balance-page.component';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LinenStockBalancePageComponent', () => {
  it('loads balances and ledger rows with stock filters', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.balances).toHaveLength(1);
    expect(component.ledger).toHaveLength(1);
    expect(service['stockBalances']).toHaveBeenCalledWith('hotel-1', {
      search: '',
      linenLocationId: '',
      conditionStatus: '',
      lowStockOnly: false,
      pageSize: 200,
    });
    expect(service['stockLedger']).toHaveBeenCalledWith('hotel-1', {
      linenLocationId: '',
      transactionType: '',
      pageSize: 100,
    });
    expect(text(fixture)).toContain('Linen Stock Balances');
    expect(text(fixture)).toContain('LST-000001');
  });

  it('edits adjustment lines without dropping the final line', async () => {
    const { component } = await createComponent();

    component.addLine();
    expect(component.adjustment.lines).toHaveLength(2);

    component.removeLine(0);
    expect(component.adjustment.lines).toHaveLength(1);
  });

  it('saves and posts a stock adjustment draft', async () => {
    const { component, service } = await createComponent();

    component.adjustment.lines[0].linenItemId = 'item-1';
    component.saveAdjustment();

    expect(service['saveStockAdjustment']).toHaveBeenCalledWith('hotel-1', component.adjustment);
    expect(component.savedAdjustmentId).toBe('doc-1');

    const postRequest = {
      businessDate: component.adjustment.businessDate,
      remarks: component.adjustment.remarks,
    };
    component.postAdjustment();

    expect(service['postStockAdjustment']).toHaveBeenCalledWith('hotel-1', 'doc-1', postRequest);
    expect(component.savedAdjustmentId).toBeNull();
  });

  it('surfaces negative-stock posting errors', async () => {
    const { fixture, component } = await createComponent({
      saveStockAdjustment: vi.fn(() => throwError(() => ({ error: { message: 'Insufficient clean stock.' } }))),
    });

    component.saveAdjustment();
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Insufficient clean stock.');
    expect(text(fixture)).toContain('Insufficient clean stock.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LinenStockBalancePageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LinenStockBalancePageComponent);
  fixture.detectChanges();

  return {
    fixture,
    component: fixture.componentInstance,
    service: TestBed.inject(LinenLaundryService) as unknown as ServiceSpy,
  };
}

function text(fixture: { nativeElement: HTMLElement }) {
  return fixture.nativeElement.textContent ?? '';
}
