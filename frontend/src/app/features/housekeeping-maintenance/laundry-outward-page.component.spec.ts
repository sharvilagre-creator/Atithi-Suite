import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { LaundryOutwardPageComponent } from './laundry-outward-page.component';
import { linenPageProviders, sampleDocument } from './linen-component-test-support.test-support';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LaundryOutwardPageComponent', () => {
  it('loads outward documents with provider and charge fields', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.config.documentType).toBe('laundry-outwards');
    expect(component.config.lineMode).toBe('outward');
    expect(service['documents']).toHaveBeenCalledWith('hotel-1', 'laundry-outwards', component.query);
    expect(text(fixture)).toContain('Laundry Outwards');
    expect(text(fixture)).toContain('Laundry Provider');
    expect(text(fixture)).toContain('Cleaning Charge');
  });

  it('saves external laundry charges and posts or cancels selected outwards', async () => {
    const { component, service } = await createComponent();

    component.form.laundryProviderId = 'vendor-1';
    component.form.cleaningChargeAmount = 1250;
    component.form.lines[0].dirtyQuantity = 5;
    component.form.lines[0].sentQuantity = 5;
    component.submit();
    component.post(sampleDocument);
    component.cancel(sampleDocument);

    expect(service['saveDocument']).toHaveBeenCalledWith('hotel-1', 'laundry-outwards', expect.objectContaining({
      laundryProviderId: 'vendor-1',
      cleaningChargeAmount: 1250,
    }));
    expect(service['postDocument']).toHaveBeenCalledWith('hotel-1', 'laundry-outwards', 'doc-1', expect.any(Object));
    expect(service['cancelDocument']).toHaveBeenCalledWith('hotel-1', 'laundry-outwards', 'doc-1', expect.any(Object));
  });

  it('surfaces dirty-stock validation failures', async () => {
    const { fixture, component } = await createComponent({
      postDocument: vi.fn(() => throwError(() => ({ error: { message: 'Dirty stock is not available.' } }))),
    });

    component.post(sampleDocument);
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Dirty stock is not available.');
    expect(text(fixture)).toContain('Dirty stock is not available.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LaundryOutwardPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LaundryOutwardPageComponent);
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
