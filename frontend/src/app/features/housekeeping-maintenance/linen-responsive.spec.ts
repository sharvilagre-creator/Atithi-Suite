import { TestBed } from '@angular/core/testing';
import type { Type } from '@angular/core';

import { linenPageProviders } from './linen-component-test-support.test-support';
import { DirtyLinenCollectionPageComponent } from './dirty-linen-collection-page.component';
import { LinenDashboardPageComponent } from './linen-dashboard-page.component';
import { LinenStockBalancePageComponent } from './linen-stock-balance-page.component';

describe('linen responsive layout guardrails', () => {
  it('keeps dashboard content in responsive summary and workspace containers', async () => {
    const fixture = await render(LinenDashboardPageComponent);
    const root = fixture.nativeElement as HTMLElement;

    expect(root.querySelector('.linen-page')).toBeTruthy();
    expect(root.querySelector('.linen-summary')).toBeTruthy();
    expect(root.querySelector('.linen-workspace')).toBeTruthy();
    expect(root.querySelectorAll('.linen-table-wrap').length).toBeGreaterThan(1);
  });

  it('keeps stock adjustment forms in grid rows with scrollable tables', async () => {
    const fixture = await render(LinenStockBalancePageComponent);
    const root = fixture.nativeElement as HTMLElement;

    expect(root.querySelector('.linen-toolbar')).toBeTruthy();
    expect(root.querySelector('.linen-line-row')).toBeTruthy();
    expect(root.querySelectorAll('.linen-table-wrap').length).toBeGreaterThan(1);
  });

  it('renders workflow pages with compact-width form sections and stable action rows', async () => {
    Object.defineProperty(window, 'innerWidth', { configurable: true, value: 390 });
    window.dispatchEvent(new Event('resize'));

    const fixture = await render(DirtyLinenCollectionPageComponent);
    const root = fixture.nativeElement as HTMLElement;

    expect(root.querySelector('.linen-heading-actions')).toBeTruthy();
    expect(root.querySelector('.linen-form-grid')).toBeTruthy();
    expect(root.querySelector('.linen-line-row')).toBeTruthy();
    expect(root.querySelector('.linen-actions')).toBeTruthy();
  });
});

async function render<T>(component: Type<T>) {
  await TestBed.configureTestingModule({
    imports: [component],
    providers: linenPageProviders(),
  }).compileComponents();

  const fixture = TestBed.createComponent(component);
  fixture.detectChanges();
  return fixture;
}
