import { TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';

import type { LinenDashboardResponse } from '../../core/models/linen-laundry.model';
import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { LinenDashboardPageComponent } from './linen-dashboard-page.component';
import { linenPageProviders, stockBalance } from './linen-component-test-support.test-support';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LinenDashboardPageComponent', () => {
  it('loads KPI cards, low stock, and pending laundry for the routed hotel', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.hotelId).toBe('hotel-1');
    expect(service['dashboard']).toHaveBeenCalledWith('hotel-1', { businessDate: component.businessDate });
    expect(component.summaryCards.map(card => card.label)).toContain('Replacement Value');
    expect(text(fixture)).toContain('Linen Dashboard');
    expect(text(fixture)).toContain('Atithi Test Hotel');
    expect(text(fixture)).not.toContain('Hotel GUID');
    expect(fixture.nativeElement.querySelector('input[placeholder="Hotel GUID"]')).toBeNull();
    expect(text(fixture)).toContain('BS-KING');
    expect(text(fixture)).toContain('LO-000001');
  });

  it('shows loading copy while the dashboard request is pending', async () => {
    const pending = new Subject<LinenDashboardResponse>();
    const { fixture, component } = await createComponent({
      dashboard: vi.fn(() => pending.asObservable()),
    });

    expect(component.loading).toBe(true);
    expect(text(fixture)).toContain('Loading low stock');
    expect(text(fixture)).toContain('Loading pending laundry');

    pending.next(emptyDashboard());
    fixture.detectChanges();

    expect(component.loading).toBe(false);
  });

  it('renders empty states when no exception rows are returned', async () => {
    const { fixture } = await createComponent({
      dashboard: vi.fn(() => of(emptyDashboard())),
    });

    expect(text(fixture)).toContain('No low-stock items');
    expect(text(fixture)).toContain('No pending laundry');
  });

  it('surfaces dashboard API errors', async () => {
    const { fixture, component } = await createComponent({
      dashboard: vi.fn(() => throwError(() => ({ error: { message: 'Dashboard failed.' } }))),
    });

    expect(component.errorMessage).toBe('Dashboard failed.');
    expect(text(fixture)).toContain('Dashboard failed.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LinenDashboardPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LinenDashboardPageComponent);
  fixture.detectChanges();

  return {
    fixture,
    component: fixture.componentInstance,
    service: TestBed.inject(LinenLaundryService) as unknown as ServiceSpy,
  };
}

function emptyDashboard(): LinenDashboardResponse {
  return {
    hotelId: 'hotel-1',
    businessDate: '2026-06-07',
    summary: {
      cleanStock: 0,
      dirtyStock: 0,
      inLaundryStock: 0,
      damagedStock: 0,
      lostStock: 0,
      pendingOutwards: 0,
      pendingInwards: 0,
      replacementValue: 0,
      laundryChargesMonthToDate: 0,
    },
    lowStockItems: [],
    pendingLaundry: [],
  };
}

function text(fixture: { nativeElement: HTMLElement }) {
  return fixture.nativeElement.textContent ?? '';
}
