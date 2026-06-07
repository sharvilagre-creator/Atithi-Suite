import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { linenPageProviders } from './linen-component-test-support.test-support';
import { LinenItemMasterPageComponent } from './linen-item-master-page.component';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LinenItemMasterPageComponent', () => {
  it('loads categories and items for the routed hotel', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.categories).toHaveLength(1);
    expect(component.items).toHaveLength(1);
    expect(service['categories']).toHaveBeenCalledWith('hotel-1', { pageSize: 200 });
    expect(service['items']).toHaveBeenCalledWith('hotel-1', { search: '', pageSize: 200 });
    expect(text(fixture)).toContain('Linen Item Master');
    expect(text(fixture)).toContain('BS-KING');
  });

  it('saves category and item drafts and resets the forms', async () => {
    const { component, service } = await createComponent();
    const categoryRequest = { categoryCode: 'TWL', categoryName: 'Towels', description: 'Guest towels', status: 'Active' };
    const itemRequest = {
      linenItemCategoryId: 'cat-1',
      itemCode: 'TWL-BATH',
      itemName: 'Bath Towel',
      unitOfMeasure: 'Piece',
      standardIssueQty: 2,
      replacementCost: 250,
      expectedLifeCycles: 120,
      reusable: true,
      trackSerialNumber: false,
      status: 'Active',
    };

    component.categoryForm = categoryRequest;
    component.saveCategory();
    component.itemForm = itemRequest;
    component.saveItem();

    expect(service['saveCategory']).toHaveBeenCalledWith('hotel-1', categoryRequest, null);
    expect(service['saveItem']).toHaveBeenCalledWith('hotel-1', itemRequest, null);
    expect(component.categoryForm.categoryCode).toBe('');
    expect(component.itemForm.itemCode).toBe('');
  });

  it('copies selected master rows back into the edit forms', async () => {
    const { component } = await createComponent();

    component.editCategory(component.categories[0]);
    component.editItem(component.items[0]);

    expect(component.editingCategoryId).toBe('cat-1');
    expect(component.categoryForm.categoryCode).toBe('BED');
    expect(component.editingItemId).toBe('item-1');
    expect(component.itemForm.itemCode).toBe('BS-KING');
  });

  it('shows duplicate-code errors from save operations', async () => {
    const { fixture, component } = await createComponent({
      saveCategory: vi.fn(() => throwError(() => ({ error: { message: 'Duplicate category code.' } }))),
    });

    component.categoryForm = { categoryCode: 'BED', categoryName: 'Bedsheet', description: null, status: 'Active' };
    component.saveCategory();
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Duplicate category code.');
    expect(text(fixture)).toContain('Duplicate category code.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LinenItemMasterPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LinenItemMasterPageComponent);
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
