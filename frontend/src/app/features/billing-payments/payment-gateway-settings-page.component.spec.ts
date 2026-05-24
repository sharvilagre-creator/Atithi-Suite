import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import type { PaymentGatewayProvider, PaymentGatewaySetting } from '../../core/models/payment-gateway.model';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { PaymentGatewaySettingsPageComponent } from './payment-gateway-settings-page.component';

describe('PaymentGatewaySettingsPageComponent', () => {
  it('loads hotels, providers, and secret-reference settings', async () => {
    const setting = gatewaySetting();
    const api = {
      providers: vi.fn(() => of([provider()])),
      settings: vi.fn(() => of([setting])),
      saveSetting: vi.fn(),
    };
    const { fixture } = await setup(api);

    const text = fixture.nativeElement.textContent as string;
    expect(api.providers).toHaveBeenCalled();
    expect(api.settings).toHaveBeenCalledWith('hotel-1');
    expect(text).toContain('Razorpay');
    expect(text).toContain('KeyVault:RazorpayKeyId');
    expect(text).toContain('KeyVault:RazorpayWebhookSecret');
    expect(text).not.toContain('rzp_live_');
  });

  it('saves gateway settings and keeps secret references in the form', async () => {
    const saved = gatewaySetting({ merchantId: 'merchant-1' });
    const api = {
      providers: vi.fn(() => of([provider()])),
      settings: vi.fn(() => of([])),
      saveSetting: vi.fn(() => of({ success: true, message: 'Payment gateway setting saved.', data: saved })),
    };
    const { fixture } = await setup(api);

    fixture.componentInstance.form = {
      hotelId: 'hotel-1',
      providerCode: 'RAZORPAY',
      environment: 'Sandbox',
      merchantId: 'merchant-1',
      apiKeyReference: 'KeyVault:RazorpayKeyId',
      secretReference: 'KeyVault:RazorpayKeySecret',
      webhookSecretReference: 'KeyVault:RazorpayWebhookSecret',
      isDefault: true,
      isEnabled: true,
      status: 'Active',
    };
    fixture.componentInstance.save();
    fixture.detectChanges();

    expect(api.saveSetting).toHaveBeenCalledWith(expect.objectContaining({
      secretReference: 'KeyVault:RazorpayKeySecret',
      webhookSecretReference: 'KeyVault:RazorpayWebhookSecret',
    }));
    expect(fixture.componentInstance.form.secretReference).toBe('KeyVault:RazorpayKeySecret');
    expect(fixture.nativeElement.textContent).toContain('Payment gateway setting saved.');
  });
});

async function setup(api: Partial<PaymentGatewayService>): Promise<{ fixture: ComponentFixture<PaymentGatewaySettingsPageComponent> }> {
  TestBed.resetTestingModule();
  await TestBed.configureTestingModule({
    imports: [PaymentGatewaySettingsPageComponent],
    providers: [
      { provide: PaymentGatewayService, useValue: api },
      { provide: RateInventoryService, useValue: { listHotels: vi.fn(() => of([{ id: 'hotel-1', code: 'H1', name: 'Atithi Grand Pune', status: 'Active' }])) } },
    ],
  }).compileComponents();

  const fixture = TestBed.createComponent(PaymentGatewaySettingsPageComponent);
  fixture.detectChanges();
  return { fixture };
}

function provider(): PaymentGatewayProvider {
  return {
    id: 1,
    providerCode: 'RAZORPAY',
    providerName: 'Razorpay',
    supportsRefund: true,
    supportsWebhook: true,
    supportsPartialPayment: true,
    displayOrder: 1,
    status: 'Active',
  };
}

function gatewaySetting(overrides: Partial<PaymentGatewaySetting> = {}): PaymentGatewaySetting {
  return {
    id: 'setting-1',
    hotelId: 'hotel-1',
    providerId: 1,
    providerCode: 'RAZORPAY',
    providerName: 'Razorpay',
    environment: 'Sandbox',
    merchantId: null,
    apiKeyReference: 'KeyVault:RazorpayKeyId',
    secretReference: 'KeyVault:RazorpayKeySecret',
    webhookSecretReference: 'KeyVault:RazorpayWebhookSecret',
    webhookUrl: '/api/v1/public/payments/webhooks/razorpay',
    successRedirectUrl: '/payment/success',
    failureRedirectUrl: '/payment/failed',
    isDefault: true,
    isEnabled: true,
    status: 'Active',
    createdOnUtc: '2026-06-01T10:00:00Z',
    modifiedOnUtc: null,
    ...overrides,
  };
}
