import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { PaymentGatewayProvider, PaymentGatewaySetting, SavePaymentGatewaySettingRequest } from '../../core/models/payment-gateway.model';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';

@Component({
  selector: 'app-payment-gateway-settings-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="settings-page">
      <header class="settings-header">
        <section>
          <span>Billing & Payments</span>
          <h1>Payment Gateway Settings</h1>
        </section>
        <button type="button" class="secondary-action" (click)="newSetting()">New Setting</button>
      </header>

      @if (message) { <p class="settings-message">{{ message }}</p> }
      @if (errorMessage) { <p class="settings-error">{{ errorMessage }}</p> }

      <section class="settings-layout">
        <form class="settings-form" #settingsForm="ngForm" (ngSubmit)="save()">
          <section class="form-band">
            <h2>Provider</h2>
            <section class="form-grid">
              <label>
                <span>Hotel *</span>
                <select [(ngModel)]="form.hotelId" name="hotelId" required (ngModelChange)="hotelChanged($event)">
                  <option value="">Select hotel</option>
                  @for (hotel of hotels; track hotel.id) {
                    <option [value]="hotel.id">{{ hotel.name }}</option>
                  }
                </select>
              </label>
              <label>
                <span>Provider *</span>
                <select [(ngModel)]="form.providerCode" name="providerCode" required>
                  @for (provider of providers; track provider.providerCode) {
                    <option [value]="provider.providerCode">{{ provider.providerName }}</option>
                  }
                </select>
              </label>
              <label>
                <span>Environment *</span>
                <select [(ngModel)]="form.environment" name="environment" required>
                  <option value="Sandbox">Sandbox</option>
                  <option value="Production">Production</option>
                </select>
              </label>
              <label>
                <span>Merchant Id</span>
                <input [(ngModel)]="form.merchantId" name="merchantId" />
              </label>
            </section>
          </section>

          <section class="form-band">
            <h2>Secret References</h2>
            <section class="form-grid">
              <label>
                <span>API Key Reference *</span>
                <input [(ngModel)]="form.apiKeyReference" name="apiKeyReference" required placeholder="KeyVault:RazorpayKeyId" />
              </label>
              <label>
                <span>Secret Reference *</span>
                <input [(ngModel)]="form.secretReference" name="secretReference" required placeholder="KeyVault:RazorpayKeySecret" />
              </label>
              <label>
                <span>Webhook Secret Reference *</span>
                <input [(ngModel)]="form.webhookSecretReference" name="webhookSecretReference" required placeholder="KeyVault:RazorpayWebhookSecret" />
              </label>
            </section>
          </section>

          <section class="form-band">
            <h2>Redirects</h2>
            <section class="form-grid">
              <label>
                <span>Webhook URL</span>
                <input [(ngModel)]="form.webhookUrl" name="webhookUrl" placeholder="/api/v1/public/payments/webhooks/razorpay" />
              </label>
              <label>
                <span>Success Redirect URL</span>
                <input [(ngModel)]="form.successRedirectUrl" name="successRedirectUrl" placeholder="/payment/success" />
              </label>
              <label>
                <span>Failure Redirect URL</span>
                <input [(ngModel)]="form.failureRedirectUrl" name="failureRedirectUrl" placeholder="/payment/failed" />
              </label>
            </section>
          </section>

          <footer class="settings-actions">
            <section class="toggle-row">
              <label class="check"><input type="checkbox" [(ngModel)]="form.isDefault" name="isDefault" /> <span>Default</span></label>
              <label class="check"><input type="checkbox" [(ngModel)]="form.isEnabled" name="isEnabled" /> <span>Enabled</span></label>
              <label>
                <span>Status</span>
                <select [(ngModel)]="form.status" name="status">
                  <option value="Active">Active</option>
                  <option value="Inactive">Inactive</option>
                </select>
              </label>
            </section>
            <button type="submit" class="primary-action" [disabled]="saving || settingsForm.invalid">{{ saving ? 'Saving...' : 'Save' }}</button>
          </footer>
        </form>

        <section class="settings-list">
          <header>
            <h2>Saved Settings</h2>
            <span>{{ settings.length }} records</span>
          </header>
          @if (loadingSettings) {
            <p class="empty-list">Loading gateway settings...</p>
          } @else if (!settings.length) {
            <p class="empty-list">No gateway settings saved for this hotel.</p>
          } @else {
            <section class="settings-items">
              @for (setting of settings; track setting.id) {
                <article class="setting-card" [class.default-card]="setting.isDefault">
                  <header>
                    <strong>{{ setting.providerName }}</strong>
                    <section class="card-badges">
                      <span>{{ setting.environment }}</span>
                      <span [class.enabled-chip]="setting.isEnabled" [class.disabled-chip]="!setting.isEnabled">{{ setting.isEnabled ? 'Enabled' : 'Disabled' }}</span>
                    </section>
                  </header>
                  <dl>
                    <div><dt>Status</dt><dd>{{ setting.status }}</dd></div>
                    <div><dt>Mode</dt><dd>{{ setting.isDefault ? 'Default' : 'Secondary' }}</dd></div>
                    <div><dt>API Key</dt><dd>{{ setting.apiKeyReference || '--' }}</dd></div>
                    <div><dt>Secret</dt><dd>{{ setting.secretReference || '--' }}</dd></div>
                    <div><dt>Webhook Secret</dt><dd>{{ setting.webhookSecretReference || '--' }}</dd></div>
                    <div><dt>Modified</dt><dd>{{ (setting.modifiedOnUtc || setting.createdOnUtc) | date: 'dd-MMM-yyyy HH:mm' }}</dd></div>
                  </dl>
                  <button type="button" class="secondary-action" (click)="edit(setting)">Edit</button>
                </article>
              }
            </section>
          }
        </section>
      </section>
    </section>
  `,
  styleUrl: './payment-gateway-settings-page.component.scss',
})
export class PaymentGatewaySettingsPageComponent implements OnInit {
  private readonly api = inject(PaymentGatewayService);
  private readonly hotelApi = inject(RateInventoryService);
  hotels: RateInventoryLookup[] = [];
  providers: PaymentGatewayProvider[] = [];
  settings: PaymentGatewaySetting[] = [];
  message = '';
  errorMessage = '';
  loadingSettings = false;
  saving = false;
  form: SavePaymentGatewaySettingRequest = emptyForm();

  ngOnInit() {
    this.hotelApi.listHotels().subscribe(hotels => {
      this.hotels = hotels;
      this.form.hotelId = hotels[0]?.id ?? '';
      this.loadSettings();
    });
    this.api.providers().subscribe(providers => this.providers = providers);
  }

  loadSettings() {
    if (!this.form.hotelId) {
      this.settings = [];
      return;
    }

    this.loadingSettings = true;
    this.api.settings(this.form.hotelId).subscribe({
      next: settings => {
        this.settings = settings;
        this.loadingSettings = false;
      },
      error: error => {
        this.loadingSettings = false;
        this.errorMessage = apiMessage(error, 'Unable to load settings.');
      },
    });
  }

  edit(setting: PaymentGatewaySetting) {
    this.message = '';
    this.errorMessage = '';
    this.form = toSaveRequest(setting);
  }

  newSetting() {
    this.message = '';
    this.errorMessage = '';
    this.form = emptyForm(this.form.hotelId || this.hotels[0]?.id || '');
  }

  hotelChanged(hotelId: string) {
    this.form.hotelId = hotelId;
    this.loadSettings();
  }

  save() {
    this.message = '';
    this.errorMessage = '';
    this.saving = true;
    this.api.saveSetting(this.form).subscribe({
      next: response => {
        this.message = response.message;
        this.form = { ...response.data };
        this.saving = false;
        this.loadSettings();
      },
      error: error => {
        this.saving = false;
        this.errorMessage = apiMessage(error, 'Unable to save setting.');
      },
    });
  }
}

function emptyForm(hotelId = ''): SavePaymentGatewaySettingRequest {
  return { hotelId, providerCode: 'RAZORPAY', environment: 'Sandbox', isDefault: true, isEnabled: true, status: 'Active' };
}

function toSaveRequest(setting: PaymentGatewaySetting): SavePaymentGatewaySettingRequest {
  return {
    id: setting.id,
    hotelId: setting.hotelId,
    providerCode: setting.providerCode,
    environment: setting.environment,
    merchantId: setting.merchantId,
    apiKeyReference: setting.apiKeyReference,
    secretReference: setting.secretReference,
    webhookSecretReference: setting.webhookSecretReference,
    webhookUrl: setting.webhookUrl,
    successRedirectUrl: setting.successRedirectUrl,
    failureRedirectUrl: setting.failureRedirectUrl,
    isDefault: setting.isDefault,
    isEnabled: setting.isEnabled,
    status: setting.status,
  };
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
