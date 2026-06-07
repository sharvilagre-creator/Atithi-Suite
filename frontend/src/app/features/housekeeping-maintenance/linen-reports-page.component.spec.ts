import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { linenPageProviders } from './linen-component-test-support.test-support';
import { LinenReportsPageComponent } from './linen-reports-page.component';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LinenReportsPageComponent', () => {
  it('loads stock report rows and aggregates quantity, amount, and document totals', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.rows).toHaveLength(1);
    expect(component.totalQuantity).toBe(100);
    expect(component.totalAmount).toBe(45000);
    expect(component.totalDocuments).toBe(2);
    expect(service['report']).toHaveBeenCalledWith('hotel-1', 'stock-summary', expect.objectContaining({
      pageSize: 200,
    }));
    expect(text(fixture)).toContain('Linen Reports');
    expect(text(fixture)).toContain('Clean');
  });

  it('runs reports with changed filters', async () => {
    const { component, service } = await createComponent();

    component.reportType = 'damage-loss';
    component.fromDate = '2026-06-01';
    component.toDate = '2026-06-07';
    component.linenItemId = 'item-1';
    component.linenLocationId = 'loc-1';
    component.load();

    expect(service['report']).toHaveBeenLastCalledWith('hotel-1', 'damage-loss', {
      fromDate: '2026-06-01',
      toDate: '2026-06-07',
      linenItemId: 'item-1',
      linenLocationId: 'loc-1',
      pageSize: 200,
    });
    expect(component.selectedReportLabel).toBe('Damage & Loss');
  });

  it('shows report query errors', async () => {
    const { fixture, component } = await createComponent({
      report: vi.fn(() => throwError(() => ({ error: { message: 'Report failed.' } }))),
    });

    expect(component.errorMessage).toBe('Report failed.');
    expect(text(fixture)).toContain('Report failed.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LinenReportsPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LinenReportsPageComponent);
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
