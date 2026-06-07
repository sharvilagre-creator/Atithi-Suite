import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { linenPageProviders, sampleDocument } from './linen-component-test-support.test-support';
import { LinenDamageLossPageComponent } from './linen-damage-loss-page.component';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LinenDamageLossPageComponent', () => {
  it('loads damage and loss drafts with approval, recovery, and guest charge fields', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.config.documentType).toBe('damage-loss');
    expect(component.config.lineMode).toBe('damage');
    expect(service['documents']).toHaveBeenCalledWith('hotel-1', 'damage-loss', component.query);
    expect(text(fixture)).toContain('Linen Damage & Loss');
    expect(text(fixture)).toContain('Responsible');
    expect(text(fixture)).toContain('Guest Folio ID');
    expect(text(fixture)).toContain('Recovery');
  });

  it('saves damage records and runs approval plus guest-charge actions', async () => {
    const { fixture, component, service } = await createComponent();

    component.form.bookingId = 'booking-1';
    component.form.responsibleParty = 'Guest';
    component.form.recordType = 'Damage';
    component.form.lines[0].reason = 'Guest damaged towel';
    component.form.lines[0].recoveryAmount = 250;
    component.submit();
    component.select(sampleDocument);
    fixture.detectChanges();

    component.approveSelected(true);
    component.createGuestCharge();

    expect(service['saveDocument']).toHaveBeenCalledWith('hotel-1', 'damage-loss', expect.objectContaining({
      bookingId: 'booking-1',
      responsibleParty: 'Guest',
    }));
    expect(service['approveDamageLoss']).toHaveBeenCalledWith('hotel-1', 'doc-1', {
      approved: true,
      remarks: '',
    });
    expect(service['createDamageLossGuestCharge']).toHaveBeenCalledWith('hotel-1', 'doc-1', {
      description: '',
    });
    expect(text(fixture)).toContain('Approve');
    expect(text(fixture)).toContain('Guest Charge');
  });

  it('shows duplicate guest-charge retry errors', async () => {
    const { fixture, component } = await createComponent({
      createDamageLossGuestCharge: vi.fn(() => throwError(() => ({ error: { message: 'Guest charge already exists.' } }))),
    });

    component.select(sampleDocument);
    component.createGuestCharge();
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Guest charge already exists.');
    expect(text(fixture)).toContain('Guest charge already exists.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LinenDamageLossPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LinenDamageLossPageComponent);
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
