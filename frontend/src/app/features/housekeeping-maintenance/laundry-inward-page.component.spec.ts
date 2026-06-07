import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { LaundryInwardPageComponent } from './laundry-inward-page.component';
import { linenPageProviders, sampleDocument } from './linen-component-test-support.test-support';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LaundryInwardPageComponent', () => {
  it('loads inward documents with outward references and split quantities', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.config.documentType).toBe('laundry-inwards');
    expect(component.config.lineMode).toBe('inward');
    expect(service['documents']).toHaveBeenCalledWith('hotel-1', 'laundry-inwards', component.query);
    expect(text(fixture)).toContain('Laundry Inwards');
    expect(text(fixture)).toContain('Outward Line');
    expect(text(fixture)).toContain('Rejected');
    expect(text(fixture)).toContain('Vendor Invoice');
  });

  it('saves partial inward splits and document actions', async () => {
    const { component, service } = await createComponent();
    const line = component.form.lines[0];

    line.sourceLineId = 'out-line-1';
    line.sentQuantity = 5;
    line.receivedCleanQuantity = 3;
    line.damagedQuantity = 1;
    line.lostQuantity = 1;
    line.reason = 'Short received from vendor';
    component.form.vendorInvoiceNumber = 'INV-7';
    component.submit();
    component.post(sampleDocument);
    component.cancel(sampleDocument);

    expect(component.lineMovement(line)).toBe('5');
    expect(service['saveDocument']).toHaveBeenCalledWith('hotel-1', 'laundry-inwards', expect.objectContaining({
      vendorInvoiceNumber: 'INV-7',
    }));
    expect(service['postDocument']).toHaveBeenCalledWith('hotel-1', 'laundry-inwards', 'doc-1', expect.any(Object));
    expect(service['cancelDocument']).toHaveBeenCalledWith('hotel-1', 'laundry-inwards', 'doc-1', expect.any(Object));
  });

  it('shows over-receipt errors returned by posting', async () => {
    const { fixture, component } = await createComponent({
      postDocument: vi.fn(() => throwError(() => ({ error: { message: 'Received quantity exceeds pending quantity.' } }))),
    });

    component.post(sampleDocument);
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Received quantity exceeds pending quantity.');
    expect(text(fixture)).toContain('Received quantity exceeds pending quantity.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LaundryInwardPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LaundryInwardPageComponent);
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
