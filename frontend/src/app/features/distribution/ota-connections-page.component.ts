import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type {
  AgodaConnectionSettingsRequest,
  AgodaProductCandidate,
  ExpediaConnectionSettingsRequest,
  ExpediaProductCandidate,
  GoMmtConnectionSettingsRequest,
  GoMmtPackageCandidate,
  GoMmtRatePlanCandidate,
  GoMmtRoomCandidate,
  OtaAriSettingsRequest,
  OtaChannel,
  OtaConnection,
  OtaConnectionSaveRequest,
  OtaModificationSettingsRequest,
} from '../../core/models/ota-integration.model';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';

@Component({
  selector: 'app-ota-connections-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="ota-page">
      <header class="ota-toolbar">
        <section>
          <h1>OTA Connections</h1>
          <p>Configure Booking.com sandbox or production credentials before enabling sync and imports.</p>
        </section>
        <button type="button" class="ota-button" (click)="resetForm()">New</button>
      </header>

      <section class="ota-layout">
        <section class="ota-panel">
          <h2>{{ editingId ? 'Edit connection' : 'Create connection' }}</h2>
          <form class="ota-form" (ngSubmit)="save()">
            <label>
              <span>Hotel Id</span>
              <input [(ngModel)]="form.hotelId" name="hotelId" required />
            </label>
            <label>
              <span>Channel</span>
              <select [(ngModel)]="form.otaChannelId" name="otaChannelId" required>
                <option [ngValue]="0">Select channel</option>
                <option *ngFor="let channel of channels" [ngValue]="channel.otaChannelId">{{ channel.channelName }}</option>
              </select>
            </label>
            <label>
              <span>Connection name</span>
              <input [(ngModel)]="form.connectionName" name="connectionName" required />
            </label>
            <label>
              <span>External hotel code</span>
              <input [(ngModel)]="form.externalHotelCode" name="externalHotelCode" required />
            </label>
            <label>
              <span>Environment</span>
              <select [(ngModel)]="form.environment" name="environment">
                <option>Sandbox</option>
                <option>Production</option>
              </select>
            </label>
            <label>
              <span>Status</span>
              <select [(ngModel)]="form.status" name="status">
                <option>Draft</option>
                <option>Testing</option>
                <option>Active</option>
                <option>Paused</option>
                <option>Disabled</option>
              </select>
            </label>
            <label>
              <span>Credential reference</span>
              <input [(ngModel)]="form.credentialReference" name="credentialReference" required />
            </label>
            <label>
              <span>Webhook secret reference</span>
              <input [(ngModel)]="form.webhookSecretReference" name="webhookSecretReference" />
            </label>
            <label>
              <span>Certificate reference</span>
              <input [(ngModel)]="form.certificateReference" name="certificateReference" />
            </label>
            <label>
              <span>Retry attempts</span>
              <input type="number" min="1" max="10" [(ngModel)]="form.retryMaxAttempts" name="retryMaxAttempts" />
            </label>

            <section class="ota-switches">
              <label><input type="checkbox" [(ngModel)]="form.isAriSyncEnabled" name="isAriSyncEnabled" /> ARI sync</label>
              <label><input type="checkbox" [(ngModel)]="form.isReservationImportEnabled" name="isReservationImportEnabled" /> Reservation import</label>
              <label><input type="checkbox" [(ngModel)]="form.autoConfirmOtaBookings" name="autoConfirmOtaBookings" /> Auto confirm</label>
              <label><input type="checkbox" [(ngModel)]="form.autoApplyOtaModifications" name="autoApplyOtaModifications" /> Auto modify</label>
              <label><input type="checkbox" [(ngModel)]="form.autoCancelOnOtaCancellation" name="autoCancelOnOtaCancellation" /> Auto cancel</label>
            </section>

            <footer class="ota-form-actions">
              <button type="submit" class="ota-button primary">{{ editingId ? 'Update' : 'Create' }}</button>
              <button type="button" class="ota-button" (click)="resetForm()">Clear</button>
            </footer>
          </form>
          <p *ngIf="message" class="ota-message">{{ message }}</p>

          <section *ngIf="editingId && isAgodaSelected()" class="ota-settings agoda-settings">
            <section class="ota-list-heading">
              <h2>Agoda Settings</h2>
              <span class="ota-badge">{{ agodaTokenStatus }}</span>
            </section>
            <section class="ota-form">
              <label>
                <span>Provider mode</span>
                <select [(ngModel)]="agodaSettings.providerMode" name="agodaProviderMode">
                  <option>YCS</option>
                  <option>OTA_DIRECT</option>
                </select>
              </label>
              <label>
                <span>API version</span>
                <select [(ngModel)]="agodaSettings.agodaApiVersion" name="agodaApiVersion">
                  <option>YCS5</option>
                  <option>OTA2014B</option>
                </select>
              </label>
              <label>
                <span>OAuth client id reference</span>
                <input [(ngModel)]="agodaSettings.oauthClientIdReference" name="agodaOauthClientIdReference" />
              </label>
              <label>
                <span>OAuth client secret reference</span>
                <input [(ngModel)]="agodaSettings.oauthClientSecretReference" name="agodaOauthClientSecretReference" />
              </label>
              <label>
                <span>Token cache key</span>
                <input [(ngModel)]="agodaSettings.accessTokenCacheKey" name="agodaTokenCacheKey" />
              </label>
              <label>
                <span>API base URL</span>
                <input [(ngModel)]="agodaSettings.apiBaseUrl" name="agodaApiBaseUrl" />
              </label>
              <label>
                <span>IP whitelist notes</span>
                <input [(ngModel)]="agodaSettings.whitelistedIpNotes" name="agodaWhitelistedIpNotes" />
              </label>
              <label>
                <span>Booking poll minutes</span>
                <input type="number" min="5" max="60" [(ngModel)]="agodaSettings.bookingPollingIntervalMinutes" name="agodaBookingPollingIntervalMinutes" />
              </label>
              <label>
                <span>Hourly request limit</span>
                <input type="number" min="1" [(ngModel)]="agodaSettings.maxRequestsPerHour" name="agodaMaxRequestsPerHour" />
              </label>
              <label>
                <span>ARI batch bytes</span>
                <input type="number" min="10000" max="1000000" [(ngModel)]="agodaSettings.ariBatchSizeLimitBytes" name="agodaAriBatchSizeLimitBytes" />
              </label>
              <section class="ota-switches">
                <label><input type="checkbox" [(ngModel)]="agodaSettings.availabilitySyncEnabled" name="agodaAvailabilitySyncEnabled" /> Availability</label>
                <label><input type="checkbox" [(ngModel)]="agodaSettings.rateSyncEnabled" name="agodaRateSyncEnabled" /> Rates</label>
                <label><input type="checkbox" [(ngModel)]="agodaSettings.restrictionSyncEnabled" name="agodaRestrictionSyncEnabled" /> Restrictions</label>
                <label><input type="checkbox" [(ngModel)]="agodaSettings.bookingImportEnabled" name="agodaBookingImportEnabled" /> Bookings</label>
                <label><input type="checkbox" [(ngModel)]="agodaSettings.cancellationImportEnabled" name="agodaCancellationImportEnabled" /> Cancellations</label>
                <label><input type="checkbox" [(ngModel)]="agodaSettings.autoConfirmAgodaBookings" name="agodaAutoConfirm" /> Auto confirm</label>
                <label><input type="checkbox" [(ngModel)]="agodaSettings.autoCancelOnAgodaCancellation" name="agodaAutoCancel" /> Auto cancel</label>
                <label><input type="checkbox" [checked]="false" disabled name="agodaAutoModify" /> Auto modify</label>
              </section>
              <footer class="ota-form-actions">
                <button type="button" class="ota-button primary" (click)="saveAgodaSettings()">Save Agoda</button>
                <button type="button" class="ota-button" (click)="refreshAgodaToken()">Refresh Token</button>
                <button type="button" class="ota-button" (click)="fetchAgodaProducts()">Fetch Products</button>
                <button type="button" class="ota-button" (click)="pullAgodaBookings()">Pull Bookings</button>
              </footer>
            </section>
            <section *ngIf="agodaProducts.length" class="agoda-products">
              <section *ngFor="let product of agodaProducts" class="agoda-product">
                <strong>{{ product.externalProductCode }}</strong>
                <span>{{ product.externalRoomTypeCode || '-' }} / {{ product.externalRatePlanCode || '-' }}</span>
                <span>{{ product.externalProductName || product.status || '-' }}</span>
              </section>
            </section>
          </section>

          <section *ngIf="editingId && isExpediaSelected()" class="ota-settings expedia-settings">
            <section class="ota-list-heading">
              <h2>Expedia Settings</h2>
              <span class="ota-badge">{{ expediaCredentialStatus }}</span>
            </section>
            <section class="ota-form">
              <label>
                <span>Provider mode</span>
                <select [(ngModel)]="expediaSettings.providerMode" name="expediaProviderMode">
                  <option>EXPEDIA_CONNECT</option>
                  <option>QUICKCONNECT</option>
                  <option>GRAPHQL</option>
                </select>
              </label>
              <label>
                <span>Reservation mode</span>
                <select [(ngModel)]="expediaSettings.reservationManagementMode" name="expediaReservationMode">
                  <option>BookingNotification</option>
                  <option>BookingRetrieval</option>
                  <option>ConfirmationRequired</option>
                </select>
              </label>
              <label>
                <span>API base URL</span>
                <input [(ngModel)]="expediaSettings.apiBaseUrl" name="expediaApiBaseUrl" />
              </label>
              <label>
                <span>Credential reference</span>
                <input [(ngModel)]="expediaSettings.credentialReference" name="expediaCredentialReference" placeholder="configured" />
              </label>
              <label>
                <span>Webhook secret reference</span>
                <input [(ngModel)]="expediaSettings.webhookSecretReference" name="expediaWebhookSecretReference" placeholder="configured" />
              </label>
              <label>
                <span>Rate transmission</span>
                <select [(ngModel)]="expediaSettings.rateTransmissionType" name="expediaRateTransmissionType">
                  <option>SellRate</option>
                  <option>NetRate</option>
                  <option>LowestAvailableRate</option>
                </select>
              </label>
              <label>
                <span>Booking poll minutes</span>
                <input type="number" min="5" max="60" [(ngModel)]="expediaSettings.bookingPollingIntervalMinutes" name="expediaBookingPollingIntervalMinutes" />
              </label>
              <label>
                <span>ARI batch bytes</span>
                <input type="number" min="10000" max="1000000" [(ngModel)]="expediaSettings.ariBatchSizeLimitBytes" name="expediaAriBatchSizeLimitBytes" />
              </label>
              <section class="ota-switches">
                <label><input type="checkbox" [(ngModel)]="expediaSettings.productApiEnabled" name="expediaProductApiEnabled" /> Product API</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.availabilitySyncEnabled" name="expediaAvailabilitySyncEnabled" /> Availability</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.rateSyncEnabled" name="expediaRateSyncEnabled" /> Rates</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.restrictionSyncEnabled" name="expediaRestrictionSyncEnabled" /> Restrictions</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.bookingImportEnabled" name="expediaBookingImportEnabled" /> Bookings</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.cancellationImportEnabled" name="expediaCancellationImportEnabled" /> Cancellations</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.modificationImportEnabled" name="expediaModificationImportEnabled" /> Modifications</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.autoConfirmExpediaBookings" name="expediaAutoConfirm" /> Auto confirm</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.autoCancelOnExpediaCancellation" name="expediaAutoCancel" /> Auto cancel</label>
                <label><input type="checkbox" [(ngModel)]="expediaSettings.autoApplyExpediaModifications" name="expediaAutoModify" /> Auto modify</label>
              </section>
              <footer class="ota-form-actions">
                <button type="button" class="ota-button primary" (click)="saveExpediaSettings()">Save Expedia</button>
                <button type="button" class="ota-button" (click)="fetchExpediaProducts()">Fetch Products</button>
                <button type="button" class="ota-button" (click)="pullExpediaReservations()">Pull Reservations</button>
              </footer>
            </section>
            <section *ngIf="expediaProducts.length" class="agoda-products">
              <section *ngFor="let product of expediaProducts" class="agoda-product">
                <strong>{{ product.externalProductCode }}</strong>
                <span>{{ product.externalRoomTypeCode || '-' }} / {{ product.externalRatePlanCode || '-' }}</span>
                <span>{{ product.rateTransmissionType || '-' }} / {{ product.externalProductName || product.status || '-' }}</span>
              </section>
            </section>
          </section>

          <section *ngIf="editingId && isGoMmtSelected()" class="ota-settings go-mmt-settings">
            <section class="ota-list-heading">
              <h2>Go-MMT Settings</h2>
              <span class="ota-badge">{{ goMmtTokenStatus }}</span>
            </section>
            <section class="ota-form">
              <label>
                <span>Provider mode</span>
                <select [(ngModel)]="goMmtSettings.providerMode" name="goMmtProviderMode">
                  <option>Manual</option>
                  <option>ApiPull</option>
                  <option>Webhook</option>
                  <option>Hybrid</option>
                </select>
              </label>
              <label>
                <span>Brand mapping</span>
                <select [(ngModel)]="goMmtSettings.brandMappingMode" name="goMmtBrandMappingMode">
                  <option>PayloadBrand</option>
                  <option>VoucherBrand</option>
                  <option>DefaultBrand</option>
                  <option>ManualReview</option>
                </select>
              </label>
              <label>
                <span>Go-MMT hotel code</span>
                <input [(ngModel)]="goMmtSettings.externalHotelCode" name="goMmtExternalHotelCode" />
              </label>
              <label>
                <span>Go-MMT hotel name</span>
                <input [(ngModel)]="goMmtSettings.externalHotelName" name="goMmtExternalHotelName" />
              </label>
              <label>
                <span>Access-token reference</span>
                <input [(ngModel)]="goMmtSettings.accessTokenReference" name="goMmtAccessTokenReference" placeholder="configured" />
              </label>
              <label>
                <span>Webhook secret reference</span>
                <input [(ngModel)]="goMmtSettings.webhookSecretReference" name="goMmtWebhookSecretReference" placeholder="configured" />
              </label>
              <label>
                <span>API base URL</span>
                <input [(ngModel)]="goMmtSettings.apiBaseUrl" name="goMmtApiBaseUrl" />
              </label>
              <label>
                <span>Approved API contract</span>
                <input [(ngModel)]="goMmtSettings.approvedApiContractVersion" name="goMmtApprovedApiContractVersion" />
              </label>
              <label>
                <span>Booking poll minutes</span>
                <input type="number" min="5" max="60" [(ngModel)]="goMmtSettings.bookingPollingIntervalMinutes" name="goMmtBookingPollingIntervalMinutes" />
              </label>
              <label>
                <span>ARI batch bytes</span>
                <input type="number" min="10000" max="1000000" [(ngModel)]="goMmtSettings.ariBatchSizeLimitBytes" name="goMmtAriBatchSizeLimitBytes" />
              </label>
              <section class="ota-switches">
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.enableMakeMyTrip" name="goMmtEnableMakeMyTrip" /> MakeMyTrip</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.enableGoibibo" name="goMmtEnableGoibibo" /> Goibibo</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.pushAvailabilityEnabled" name="goMmtPushAvailabilityEnabled" /> Availability</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.pushRatesEnabled" name="goMmtPushRatesEnabled" /> Rates</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.pushRestrictionsEnabled" name="goMmtPushRestrictionsEnabled" /> Restrictions</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.bookingImportEnabled" name="goMmtBookingImportEnabled" /> Bookings</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.cancellationImportEnabled" name="goMmtCancellationImportEnabled" /> Cancellations</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.modificationImportEnabled" name="goMmtModificationImportEnabled" /> Modifications</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.paymentStatusImportEnabled" name="goMmtPaymentStatusImportEnabled" /> Payment status</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.settlementImportEnabled" name="goMmtSettlementImportEnabled" /> Settlements</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.gstInvoiceUploadEnabled" name="goMmtGstInvoiceUploadEnabled" /> GST upload</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.manualGstTrackingEnabled" name="goMmtManualGstTrackingEnabled" /> Manual GST</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.autoCancelOnOtaCancellation" name="goMmtAutoCancel" /> Auto cancel</label>
                <label><input type="checkbox" [(ngModel)]="goMmtSettings.autoApplyOtaModifications" name="goMmtAutoModify" /> Auto modify</label>
              </section>
              <footer class="ota-form-actions">
                <button type="button" class="ota-button primary" (click)="saveGoMmtSettings()">Save Go-MMT</button>
                <button type="button" class="ota-button" (click)="validateGoMmtToken()">Validate Token</button>
                <button type="button" class="ota-button" (click)="fetchGoMmtProducts()">Fetch Products</button>
                <button type="button" class="ota-button" (click)="pullGoMmtBookings()">Pull Bookings</button>
                <button type="button" class="ota-button" (click)="pullGoMmtPayments()">Pull Payments</button>
              </footer>
            </section>
            <section *ngIf="goMmtRooms.length || goMmtRatePlans.length || goMmtPackages.length" class="agoda-products go-mmt-products">
              <section *ngFor="let room of goMmtRooms" class="agoda-product">
                <strong>{{ room.externalRoomTypeCode }}</strong>
                <span>Room</span>
                <span>{{ room.externalRoomTypeName || '-' }}</span>
              </section>
              <section *ngFor="let rate of goMmtRatePlans" class="agoda-product">
                <strong>{{ rate.externalRatePlanCode }}</strong>
                <span>{{ rate.externalRoomTypeCode || '-' }} / {{ rate.pricingMode }}</span>
                <span>{{ rate.externalRatePlanName || '-' }}</span>
              </section>
              <section *ngFor="let item of goMmtPackages" class="agoda-product">
                <strong>{{ item.externalPackageCode }}</strong>
                <span>{{ item.externalRatePlanCode || '-' }} / {{ item.externalMealPlanCode || '-' }}</span>
                <span>{{ item.externalPackageName || item.externalInclusionCode || '-' }}</span>
              </section>
            </section>
          </section>

          <section *ngIf="editingId" class="ota-settings">
            <h2>Automatic ARI Settings</h2>
            <section class="ota-form">
              <section class="ota-switches">
                <label><input type="checkbox" [(ngModel)]="ariSettings.autoSyncAvailability" name="autoSyncAvailability" /> Availability</label>
                <label><input type="checkbox" [(ngModel)]="ariSettings.autoSyncRates" name="autoSyncRates" /> Rates</label>
                <label><input type="checkbox" [(ngModel)]="ariSettings.autoSyncRestrictions" name="autoSyncRestrictions" /> Restrictions</label>
                <label><input type="checkbox" [(ngModel)]="ariSettings.skipSourceOtaAfterOtaBookingImport" name="skipSourceOtaAfterOtaBookingImport" /> Skip source OTA after import</label>
                <label><input type="checkbox" [(ngModel)]="ariSettings.emergencyDisableAriSync" name="emergencyDisableAriSync" /> Emergency disable ARI</label>
              </section>
              <label>
                <span>Delay seconds</span>
                <input type="number" min="0" max="300" [(ngModel)]="ariSettings.syncDelaySeconds" name="syncDelaySeconds" />
              </label>
              <label>
                <span>Horizon days</span>
                <input type="number" min="1" max="365" [(ngModel)]="ariSettings.syncHorizonDays" name="syncHorizonDays" />
              </label>
              <label>
                <span>Retry attempts</span>
                <input type="number" min="1" max="10" [(ngModel)]="ariSettings.retryMaxAttempts" name="ariRetryMaxAttempts" />
              </label>
              <label>
                <span>Rate mode</span>
                <select [(ngModel)]="ariSettings.rateSyncMode" name="rateSyncMode">
                  <option>SellRate</option>
                  <option>NetRate</option>
                  <option>LowestAvailableRate</option>
                </select>
              </label>
              <label>
                <span>Restriction mode</span>
                <select [(ngModel)]="ariSettings.restrictionSyncMode" name="restrictionSyncMode">
                  <option>ProviderSupportedOnly</option>
                  <option>FullPmsRules</option>
                </select>
              </label>
              <label>
                <span>Refresh schedule</span>
                <input [(ngModel)]="ariSettings.fullRefreshSchedule" name="fullRefreshSchedule" />
              </label>
              <footer class="ota-form-actions">
                <button type="button" class="ota-button primary" (click)="saveAriSettings()">Save ARI Settings</button>
              </footer>
            </section>
          </section>

          <section *ngIf="editingId" class="ota-settings">
            <h2>Modification Policy</h2>
            <section class="ota-form">
              <section class="ota-switches">
                <label><input type="checkbox" [(ngModel)]="modificationSettings.autoApplyLowRiskModifications" name="autoApplyLowRiskModifications" /> Low risk auto apply</label>
                <label><input type="checkbox" [(ngModel)]="modificationSettings.autoApplyMediumRiskModifications" name="autoApplyMediumRiskModifications" /> Medium risk auto apply</label>
                <label><input type="checkbox" [(ngModel)]="modificationSettings.autoApplyHighRiskModifications" name="autoApplyHighRiskModifications" /> High risk auto apply</label>
                <label><input type="checkbox" [(ngModel)]="modificationSettings.requireApprovalForDateChange" name="requireApprovalForDateChange" /> Date change approval</label>
                <label><input type="checkbox" [(ngModel)]="modificationSettings.requireApprovalForRoomTypeChange" name="requireApprovalForRoomTypeChange" /> Room type approval</label>
                <label><input type="checkbox" [(ngModel)]="modificationSettings.requireApprovalForPriceChange" name="requireApprovalForPriceChange" /> Price approval</label>
                <label><input type="checkbox" [(ngModel)]="modificationSettings.requireApprovalForCheckedInBooking" name="requireApprovalForCheckedInBooking" /> Checked-in booking approval</label>
              </section>
              <label>
                <span>Amount tolerance</span>
                <input type="number" min="0" [(ngModel)]="modificationSettings.modificationPriceToleranceAmount" name="modificationPriceToleranceAmount" />
              </label>
              <label>
                <span>Percent tolerance</span>
                <input type="number" min="0" max="100" [(ngModel)]="modificationSettings.modificationPriceTolerancePercentage" name="modificationPriceTolerancePercentage" />
              </label>
              <footer class="ota-form-actions">
                <button type="button" class="ota-button primary" (click)="saveModificationSettings()">Save Modification Policy</button>
              </footer>
            </section>
          </section>
        </section>

        <section class="ota-panel">
          <section class="ota-list-heading">
            <h2>Connections</h2>
            <button type="button" class="ota-button" (click)="loadConnections()">Refresh</button>
          </section>
          <section class="ota-table-wrap">
            <table class="ota-table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Channel</th>
                  <th>Status</th>
                  <th>Flags</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let connection of connections">
                  <td>
                    <strong>{{ connection.connectionName }}</strong>
                    <span>{{ connection.externalHotelCode }}</span>
                  </td>
                  <td>{{ connection.channelName }}</td>
                  <td><span class="ota-badge">{{ connection.status }}</span></td>
                  <td>{{ flags(connection) }}</td>
                  <td class="ota-actions-cell">
                    <button type="button" class="ota-row-button" (click)="edit(connection)">Edit</button>
                    <button type="button" class="ota-row-button" (click)="test(connection)">Test</button>
                  </td>
                </tr>
              </tbody>
            </table>
          </section>
          <p *ngIf="connections.length === 0" class="ota-empty">No OTA connections found.</p>
        </section>
      </section>
    </section>
  `,
  styles: [
    `
      .ota-page {
        display: grid;
        gap: 16px;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-panel {
        border: 1px solid #d7e1ec;
        border-radius: 8px;
        background: #fff;
        padding: 16px;
      }

      .ota-toolbar,
      .ota-list-heading,
      .ota-form-actions {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 10px;
      }

      h1,
      h2,
      p {
        margin: 0;
      }

      h1 {
        font-size: 22px;
      }

      h2 {
        margin-bottom: 12px;
        font-size: 16px;
      }

      p,
      td span {
        color: #66768a;
        font-size: 12px;
      }

      .ota-layout {
        display: grid;
        grid-template-columns: minmax(320px, 420px) minmax(0, 1fr);
        gap: 16px;
      }

      .ota-form {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 12px;
      }

      label {
        display: grid;
        gap: 5px;
        min-width: 0;
        color: #52657c;
        font-size: 12px;
        font-weight: 800;
      }

      input,
      select {
        width: 100%;
        min-height: 36px;
        min-width: 0;
        border: 1px solid #bfd0df;
        border-radius: 6px;
        padding: 7px 9px;
      }

      .ota-switches,
      .ota-form-actions {
        grid-column: 1 / -1;
      }

      .ota-switches {
        display: grid;
        gap: 7px;
      }

      .ota-switches label {
        display: flex;
        align-items: center;
        gap: 8px;
      }

      .ota-switches input {
        width: 16px;
        min-height: 16px;
      }

      .ota-button,
      .ota-row-button {
        min-height: 34px;
        border: 1px solid #b9c9da;
        border-radius: 6px;
        background: #fff;
        color: #18324a;
        font-weight: 800;
        padding: 7px 11px;
        cursor: pointer;
      }

      .ota-button.primary {
        border-color: #0f6b73;
        background: #0f6b73;
        color: #fff;
      }

      .ota-table-wrap {
        overflow-x: auto;
      }

      .ota-table {
        width: 100%;
        min-width: 760px;
        border-collapse: collapse;
      }

      th,
      td {
        border-bottom: 1px solid #e3ebf3;
        padding: 10px;
        text-align: left;
        vertical-align: top;
      }

      th {
        color: #52657c;
        font-size: 12px;
        text-transform: uppercase;
      }

      td strong {
        display: block;
      }

      .ota-badge {
        display: inline-flex;
        min-height: 24px;
        align-items: center;
        border: 1px solid #b7d8de;
        background: #f2fbfc;
        color: #0f6b73;
        padding: 2px 8px;
        font-weight: 900;
      }

      .ota-actions-cell {
        display: flex;
        gap: 6px;
      }

      .ota-message {
        margin-top: 12px;
        color: #0f6b73;
        font-weight: 800;
      }

      .ota-empty {
        margin-top: 12px;
      }

      .ota-settings {
        margin-top: 18px;
        border-top: 1px solid #e3ebf3;
        padding-top: 16px;
      }

      .agoda-products {
        display: grid;
        gap: 8px;
        margin-top: 12px;
      }

      .agoda-product {
        display: grid;
        grid-template-columns: minmax(150px, 1fr) minmax(120px, 0.8fr) minmax(120px, 1fr);
        gap: 8px;
        border: 1px solid #e3ebf3;
        border-radius: 6px;
        padding: 8px;
        font-size: 12px;
      }

      .agoda-product span {
        min-width: 0;
        overflow-wrap: anywhere;
        color: #66768a;
      }

      @media (max-width: 980px) {
        .ota-layout {
          grid-template-columns: 1fr;
        }
      }

      @media (max-width: 640px) {
        .ota-toolbar,
        .ota-list-heading,
        .ota-form-actions {
          display: grid;
          justify-content: stretch;
        }

        .ota-form {
          grid-template-columns: 1fr;
        }

        .agoda-product {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class OtaConnectionsPageComponent implements OnInit {
  private readonly ota = inject(OtaIntegrationService);

  channels: OtaChannel[] = [];
  connections: OtaConnection[] = [];
  editingId = '';
  message = '';
  form: OtaConnectionSaveRequest = this.emptyForm();
  ariSettings: OtaAriSettingsRequest = this.emptyAriSettings();
  modificationSettings: OtaModificationSettingsRequest = this.emptyModificationSettings();
  agodaSettings: AgodaConnectionSettingsRequest = this.emptyAgodaSettings();
  agodaTokenStatus = 'Missing';
  agodaProducts: AgodaProductCandidate[] = [];
  expediaSettings: ExpediaConnectionSettingsRequest = this.emptyExpediaSettings();
  expediaCredentialStatus = 'Missing';
  expediaProducts: ExpediaProductCandidate[] = [];
  goMmtSettings: GoMmtConnectionSettingsRequest = this.emptyGoMmtSettings();
  goMmtTokenStatus = 'Missing';
  goMmtRooms: GoMmtRoomCandidate[] = [];
  goMmtRatePlans: GoMmtRatePlanCandidate[] = [];
  goMmtPackages: GoMmtPackageCandidate[] = [];

  ngOnInit() {
    this.ota.channels().subscribe(channels => {
      this.channels = channels;
      if (!this.form.otaChannelId && channels[0]) this.form.otaChannelId = channels[0].otaChannelId;
    });
    this.loadConnections();
  }

  loadConnections() {
    this.ota.connections({ pageSize: 100 }).subscribe(result => (this.connections = result.items));
  }

  save() {
    const request = { ...this.form, retryMaxAttempts: Number(this.form.retryMaxAttempts || 3) };
    const call = this.editingId
      ? this.ota.updateConnection(this.editingId, request)
      : this.ota.createConnection(request);
    call.subscribe({
      next: result => {
        this.message = result.message || 'Connection saved.';
        this.loadConnections();
        if (result.success) this.resetForm();
      },
      error: error => (this.message = error?.error?.message || 'Connection could not be saved.'),
    });
  }

  edit(connection: OtaConnection) {
    this.editingId = connection.otaConnectionId;
    this.form = {
      hotelId: connection.hotelId,
      otaChannelId: connection.otaChannelId,
      externalHotelCode: connection.externalHotelCode,
      environment: connection.environment,
      connectionName: connection.connectionName,
      credentialReference: connection.credentialReference === 'configured' ? '' : connection.credentialReference || '',
      webhookSecretReference: connection.webhookSecretReference === 'configured' ? '' : connection.webhookSecretReference || '',
      certificateReference: connection.certificateReference === 'configured' ? '' : connection.certificateReference || '',
      autoConfirmOtaBookings: connection.autoConfirmOtaBookings,
      autoApplyOtaModifications: connection.autoApplyOtaModifications,
      autoCancelOnOtaCancellation: connection.autoCancelOnOtaCancellation,
      isAriSyncEnabled: connection.isAriSyncEnabled,
      isReservationImportEnabled: connection.isReservationImportEnabled,
      autoApplyLowRiskModifications: connection.autoApplyLowRiskModifications,
      autoApplyMediumRiskModifications: connection.autoApplyMediumRiskModifications,
      autoApplyHighRiskModifications: connection.autoApplyHighRiskModifications,
      modificationPriceToleranceAmount: connection.modificationPriceToleranceAmount,
      modificationPriceTolerancePercentage: connection.modificationPriceTolerancePercentage,
      requireApprovalForDateChange: connection.requireApprovalForDateChange,
      requireApprovalForRoomTypeChange: connection.requireApprovalForRoomTypeChange,
      requireApprovalForPriceChange: connection.requireApprovalForPriceChange,
      requireApprovalForCheckedInBooking: connection.requireApprovalForCheckedInBooking,
      retryMaxAttempts: connection.retryMaxAttempts,
      status: connection.status,
    };
    this.ota.ariSettings(connection.otaConnectionId).subscribe(settings => {
      this.ariSettings = {
        autoSyncAvailability: settings.autoSyncAvailability,
        autoSyncRates: settings.autoSyncRates,
        autoSyncRestrictions: settings.autoSyncRestrictions,
        syncDelaySeconds: settings.syncDelaySeconds,
        syncHorizonDays: settings.syncHorizonDays,
        fullRefreshSchedule: settings.fullRefreshSchedule,
        retryMaxAttempts: settings.retryMaxAttempts,
        rateSyncMode: settings.rateSyncMode,
        restrictionSyncMode: settings.restrictionSyncMode,
        skipSourceOtaAfterOtaBookingImport: settings.skipSourceOtaAfterOtaBookingImport,
        emergencyDisableAriSync: settings.emergencyDisableAriSync,
        rowVersion: settings.rowVersion,
      };
    });
    this.ota.modificationSettings(connection.otaConnectionId).subscribe(settings => {
      this.modificationSettings = {
        autoApplyLowRiskModifications: settings.autoApplyLowRiskModifications,
        autoApplyMediumRiskModifications: settings.autoApplyMediumRiskModifications,
        autoApplyHighRiskModifications: settings.autoApplyHighRiskModifications,
        modificationPriceToleranceAmount: settings.modificationPriceToleranceAmount,
        modificationPriceTolerancePercentage: settings.modificationPriceTolerancePercentage,
        requireApprovalForDateChange: settings.requireApprovalForDateChange,
        requireApprovalForRoomTypeChange: settings.requireApprovalForRoomTypeChange,
        requireApprovalForPriceChange: settings.requireApprovalForPriceChange,
        requireApprovalForCheckedInBooking: settings.requireApprovalForCheckedInBooking,
        rowVersion: settings.rowVersion,
      };
    });
    if (connection.channelCode === 'AGODA') {
      this.ota.agodaSettings(connection.otaConnectionId).subscribe(settings => {
        this.agodaSettings = {
          providerMode: settings.providerMode,
          agodaApiVersion: settings.agodaApiVersion,
          externalHotelCode: settings.externalHotelCode,
          apiBaseUrl: settings.apiBaseUrl,
          oauthClientIdReference: settings.oauthClientIdReference === 'configured' ? '' : settings.oauthClientIdReference || '',
          oauthClientSecretReference: settings.oauthClientSecretReference === 'configured' ? '' : settings.oauthClientSecretReference || '',
          accessTokenCacheKey: settings.accessTokenCacheKey === 'configured' ? '' : settings.accessTokenCacheKey || '',
          whitelistedIpNotes: settings.whitelistedIpNotes,
          availabilitySyncEnabled: settings.availabilitySyncEnabled,
          rateSyncEnabled: settings.rateSyncEnabled,
          restrictionSyncEnabled: settings.restrictionSyncEnabled,
          bookingImportEnabled: settings.bookingImportEnabled,
          cancellationImportEnabled: settings.cancellationImportEnabled,
          modificationImportEnabled: false,
          autoConfirmAgodaBookings: settings.autoConfirmAgodaBookings,
          autoCancelOnAgodaCancellation: settings.autoCancelOnAgodaCancellation,
          autoApplyAgodaModifications: false,
          bookingPollingIntervalMinutes: settings.bookingPollingIntervalMinutes,
          maxRequestsPerHour: settings.maxRequestsPerHour,
          maxRequestsPerDay: settings.maxRequestsPerDay,
          ariBatchSizeLimitBytes: settings.ariBatchSizeLimitBytes,
          rowVersion: settings.rowVersion,
        };
        this.agodaTokenStatus = settings.tokenStatus?.status || 'Missing';
      });
    } else {
      this.agodaSettings = this.emptyAgodaSettings();
      this.agodaTokenStatus = 'Missing';
      this.agodaProducts = [];
    }
    if (connection.channelCode === 'EXPEDIA') {
      this.ota.expediaSettings(connection.otaConnectionId).subscribe(settings => {
        this.expediaSettings = {
          providerMode: settings.providerMode,
          reservationManagementMode: settings.reservationManagementMode,
          externalHotelCode: settings.externalHotelCode,
          apiBaseUrl: settings.apiBaseUrl,
          credentialReference: settings.credentialReference === 'configured' ? '' : settings.credentialReference || '',
          webhookSecretReference: settings.webhookSecretReference === 'configured' ? '' : settings.webhookSecretReference || '',
          productApiEnabled: settings.productApiEnabled,
          availabilitySyncEnabled: settings.availabilitySyncEnabled,
          rateSyncEnabled: settings.rateSyncEnabled,
          restrictionSyncEnabled: settings.restrictionSyncEnabled,
          bookingImportEnabled: settings.bookingImportEnabled,
          cancellationImportEnabled: settings.cancellationImportEnabled,
          modificationImportEnabled: settings.modificationImportEnabled,
          autoConfirmExpediaBookings: settings.autoConfirmExpediaBookings,
          autoCancelOnExpediaCancellation: settings.autoCancelOnExpediaCancellation,
          autoApplyExpediaModifications: settings.autoApplyExpediaModifications,
          rateTransmissionType: settings.rateTransmissionType,
          bookingPollingIntervalMinutes: settings.bookingPollingIntervalMinutes,
          maxRequestsPerHour: settings.maxRequestsPerHour,
          maxRequestsPerDay: settings.maxRequestsPerDay,
          ariBatchSizeLimitBytes: settings.ariBatchSizeLimitBytes,
          rowVersion: settings.rowVersion,
        };
        this.expediaCredentialStatus = settings.credentialStatus?.status || 'Missing';
      });
    } else {
      this.expediaSettings = this.emptyExpediaSettings();
      this.expediaCredentialStatus = 'Missing';
      this.expediaProducts = [];
    }
    if (connection.channelCode === 'GO_MMT') {
      this.ota.goMmtSettings(connection.otaConnectionId).subscribe(settings => {
        this.goMmtSettings = {
          providerMode: settings.providerMode,
          brandMappingMode: settings.brandMappingMode,
          externalHotelCode: settings.externalHotelCode,
          externalHotelName: settings.externalHotelName,
          apiBaseUrl: settings.apiBaseUrl,
          accessTokenReference: settings.accessTokenReference === 'configured' ? '' : settings.accessTokenReference || '',
          webhookSecretReference: settings.webhookSecretReference === 'configured' ? '' : settings.webhookSecretReference || '',
          approvedApiContractVersion: settings.approvedApiContractVersion,
          enableMakeMyTrip: settings.enableMakeMyTrip,
          enableGoibibo: settings.enableGoibibo,
          pushAvailabilityEnabled: settings.pushAvailabilityEnabled,
          pushRatesEnabled: settings.pushRatesEnabled,
          pushRestrictionsEnabled: settings.pushRestrictionsEnabled,
          bookingImportEnabled: settings.bookingImportEnabled,
          cancellationImportEnabled: settings.cancellationImportEnabled,
          modificationImportEnabled: settings.modificationImportEnabled,
          paymentStatusImportEnabled: settings.paymentStatusImportEnabled,
          settlementImportEnabled: settings.settlementImportEnabled,
          gstInvoiceUploadEnabled: settings.gstInvoiceUploadEnabled,
          manualGstTrackingEnabled: settings.manualGstTrackingEnabled,
          autoCancelOnOtaCancellation: settings.autoCancelOnOtaCancellation,
          autoApplyOtaModifications: settings.autoApplyOtaModifications,
          bookingPollingIntervalMinutes: settings.bookingPollingIntervalMinutes,
          ariBatchSizeLimitBytes: settings.ariBatchSizeLimitBytes,
          rowVersion: settings.rowVersion,
        };
        this.goMmtTokenStatus = settings.tokenValidationStatus?.status || 'Missing';
      });
    } else {
      this.goMmtSettings = this.emptyGoMmtSettings();
      this.goMmtTokenStatus = 'Missing';
      this.goMmtRooms = [];
      this.goMmtRatePlans = [];
      this.goMmtPackages = [];
    }
  }

  saveAgodaSettings() {
    if (!this.editingId) return;
    this.ota.updateAgodaSettings(this.editingId, {
      ...this.agodaSettings,
      externalHotelCode: this.agodaSettings.externalHotelCode || this.form.externalHotelCode,
      bookingPollingIntervalMinutes: Number(this.agodaSettings.bookingPollingIntervalMinutes || 5),
      maxRequestsPerHour: this.agodaSettings.maxRequestsPerHour === null ? null : Number(this.agodaSettings.maxRequestsPerHour || 0),
      maxRequestsPerDay: this.agodaSettings.maxRequestsPerDay === null ? null : Number(this.agodaSettings.maxRequestsPerDay || 0),
      ariBatchSizeLimitBytes: Number(this.agodaSettings.ariBatchSizeLimitBytes || 1000000),
      modificationImportEnabled: false,
      autoApplyAgodaModifications: false,
    }).subscribe({
      next: result => {
        this.message = result.message || 'Agoda settings saved.';
        this.agodaTokenStatus = result.data?.tokenStatus?.status || this.agodaTokenStatus;
      },
      error: error => (this.message = error?.error?.message || 'Agoda settings could not be saved.'),
    });
  }

  refreshAgodaToken() {
    if (!this.editingId) return;
    this.ota.refreshAgodaToken(this.editingId, { forceRefresh: true, reason: 'Manual refresh from connection page' }).subscribe({
      next: result => {
        this.message = result.message || 'Agoda token refreshed.';
        this.agodaTokenStatus = result.data?.status || this.agodaTokenStatus;
      },
      error: error => (this.message = error?.error?.message || 'Agoda token refresh failed.'),
    });
  }

  fetchAgodaProducts() {
    if (!this.editingId) return;
    this.ota.fetchAgodaProducts(this.editingId, { refreshFromProvider: true }).subscribe({
      next: result => {
        this.agodaProducts = result.data?.items || [];
        this.message = result.message || 'Agoda products fetched.';
      },
      error: error => (this.message = error?.error?.message || 'Agoda product fetch failed.'),
    });
  }

  pullAgodaBookings() {
    if (!this.editingId) return;
    const toUtc = new Date();
    const fromUtc = new Date(toUtc.getTime() - 60 * 60 * 1000);
    this.ota.pullAgodaBookings(this.editingId, {
      fromUtc: fromUtc.toISOString(),
      toUtc: toUtc.toISOString(),
      includeDetails: true,
      reason: 'Manual pull from connection page',
    }).subscribe({
      next: result => (this.message = `${result.message || 'Agoda bookings pulled.'} ${result.data?.fetchedCount || 0} item(s).`),
      error: error => (this.message = error?.error?.message || 'Agoda booking pull failed.'),
    });
  }

  saveExpediaSettings() {
    if (!this.editingId) return;
    this.ota.updateExpediaSettings(this.editingId, {
      ...this.expediaSettings,
      externalHotelCode: this.expediaSettings.externalHotelCode || this.form.externalHotelCode,
      bookingPollingIntervalMinutes: Number(this.expediaSettings.bookingPollingIntervalMinutes || 5),
      maxRequestsPerHour: this.expediaSettings.maxRequestsPerHour === null ? null : Number(this.expediaSettings.maxRequestsPerHour || 0),
      maxRequestsPerDay: this.expediaSettings.maxRequestsPerDay === null ? null : Number(this.expediaSettings.maxRequestsPerDay || 0),
      ariBatchSizeLimitBytes: Number(this.expediaSettings.ariBatchSizeLimitBytes || 1000000),
    }).subscribe({
      next: result => {
        this.message = result.message || 'Expedia settings saved.';
        this.expediaCredentialStatus = result.data?.credentialStatus?.status || this.expediaCredentialStatus;
      },
      error: error => (this.message = error?.error?.message || 'Expedia settings could not be saved.'),
    });
  }

  fetchExpediaProducts() {
    if (!this.editingId) return;
    this.ota.fetchExpediaProducts(this.editingId, { refreshFromProvider: true }).subscribe({
      next: result => {
        this.expediaProducts = result.data?.items || [];
        this.message = result.message || 'Expedia products fetched.';
      },
      error: error => (this.message = error?.error?.message || 'Expedia product fetch failed.'),
    });
  }

  pullExpediaReservations() {
    if (!this.editingId) return;
    const toUtc = new Date();
    const fromUtc = new Date(toUtc.getTime() - 60 * 60 * 1000);
    this.ota.pullExpediaReservations(this.editingId, {
      fromUtc: fromUtc.toISOString(),
      toUtc: toUtc.toISOString(),
      includeDetails: true,
      reason: 'Manual pull from connection page',
    }).subscribe({
      next: result => (this.message = `${result.message || 'Expedia reservations pulled.'} ${result.data?.fetchedCount || 0} item(s), ${result.data?.duplicateCount || 0} duplicate(s).`),
      error: error => (this.message = error?.error?.message || 'Expedia reservation pull failed.'),
    });
  }

  saveGoMmtSettings() {
    if (!this.editingId) return;
    this.ota.updateGoMmtSettings(this.editingId, {
      ...this.goMmtSettings,
      externalHotelCode: this.goMmtSettings.externalHotelCode || this.form.externalHotelCode,
      bookingPollingIntervalMinutes: Number(this.goMmtSettings.bookingPollingIntervalMinutes || 5),
      ariBatchSizeLimitBytes: Number(this.goMmtSettings.ariBatchSizeLimitBytes || 1000000),
    }).subscribe({
      next: result => {
        this.message = result.message || 'Go-MMT settings saved.';
        this.goMmtTokenStatus = result.data?.tokenValidationStatus?.status || this.goMmtTokenStatus;
      },
      error: error => (this.message = error?.error?.message || 'Go-MMT settings could not be saved.'),
    });
  }

  validateGoMmtToken() {
    if (!this.editingId) return;
    this.ota.validateGoMmtToken(this.editingId, { forceRefresh: true, reason: 'Manual validation from connection page' }).subscribe({
      next: result => {
        this.message = result.message || 'Go-MMT token validation completed.';
        this.goMmtTokenStatus = result.data?.status || this.goMmtTokenStatus;
      },
      error: error => (this.message = error?.error?.message || 'Go-MMT token validation failed.'),
    });
  }

  fetchGoMmtProducts() {
    if (!this.editingId) return;
    this.ota.fetchGoMmtProducts(this.editingId, {
      refreshFromProvider: true,
      includeRooms: true,
      includeRatePlans: true,
      includePackages: true,
    }).subscribe({
      next: result => {
        this.goMmtRooms = result.data?.rooms || [];
        this.goMmtRatePlans = result.data?.ratePlans || [];
        this.goMmtPackages = result.data?.packages || [];
        this.message = result.message || 'Go-MMT products fetched.';
      },
      error: error => (this.message = error?.error?.message || 'Go-MMT product fetch failed.'),
    });
  }

  pullGoMmtBookings() {
    if (!this.editingId) return;
    const toUtc = new Date();
    const fromUtc = new Date(toUtc.getTime() - 60 * 60 * 1000);
    this.ota.pullGoMmtBookings(this.editingId, {
      fromUtc: fromUtc.toISOString(),
      toUtc: toUtc.toISOString(),
      brand: null,
      includeCancellations: true,
      includeModifications: true,
      reason: 'Manual pull from connection page',
    }).subscribe({
      next: result => (this.message = `${result.message || 'Go-MMT bookings pulled.'} ${result.data?.processedCount || 0} item(s).`),
      error: error => (this.message = error?.error?.message || 'Go-MMT booking pull failed.'),
    });
  }

  pullGoMmtPayments() {
    if (!this.editingId) return;
    const toDate = new Date();
    const fromDate = new Date(toDate.getTime() - 24 * 60 * 60 * 1000);
    this.ota.pullGoMmtPayments(this.editingId, {
      fromDate: fromDate.toISOString().slice(0, 10),
      toDate: toDate.toISOString().slice(0, 10),
      brand: null,
    }).subscribe({
      next: result => (this.message = `${result.message || 'Go-MMT payments pulled.'} ${result.data?.paymentRecordsUpdated || 0} payment(s).`),
      error: error => (this.message = error?.error?.message || 'Go-MMT payment pull failed.'),
    });
  }

  saveAriSettings() {
    if (!this.editingId) return;
    this.ota.updateAriSettings(this.editingId, {
      ...this.ariSettings,
      syncDelaySeconds: Number(this.ariSettings.syncDelaySeconds || 0),
      syncHorizonDays: Number(this.ariSettings.syncHorizonDays || 365),
      retryMaxAttempts: Number(this.ariSettings.retryMaxAttempts || 3),
    }).subscribe({
      next: result => (this.message = result.message || 'ARI settings saved.'),
      error: error => (this.message = error?.error?.message || 'ARI settings could not be saved.'),
    });
  }

  saveModificationSettings() {
    if (!this.editingId) return;
    this.ota.updateModificationSettings(this.editingId, {
      ...this.modificationSettings,
      modificationPriceToleranceAmount: this.modificationSettings.modificationPriceToleranceAmount === null ? null : Number(this.modificationSettings.modificationPriceToleranceAmount || 0),
      modificationPriceTolerancePercentage: this.modificationSettings.modificationPriceTolerancePercentage === null ? null : Number(this.modificationSettings.modificationPriceTolerancePercentage || 0),
    }).subscribe({
      next: result => (this.message = result.message || 'Modification policy saved.'),
      error: error => (this.message = error?.error?.message || 'Modification policy could not be saved.'),
    });
  }


  test(connection: OtaConnection) {
    this.ota.testConnection(connection.otaConnectionId).subscribe({
      next: result => (this.message = `${connection.connectionName}: ${result.message}`),
      error: () => (this.message = 'Connection test failed.'),
    });
  }

  resetForm() {
    this.editingId = '';
    this.form = this.emptyForm();
    this.ariSettings = this.emptyAriSettings();
    this.modificationSettings = this.emptyModificationSettings();
    this.agodaSettings = this.emptyAgodaSettings();
    this.agodaTokenStatus = 'Missing';
    this.agodaProducts = [];
    this.expediaSettings = this.emptyExpediaSettings();
    this.expediaCredentialStatus = 'Missing';
    this.expediaProducts = [];
    this.goMmtSettings = this.emptyGoMmtSettings();
    this.goMmtTokenStatus = 'Missing';
    this.goMmtRooms = [];
    this.goMmtRatePlans = [];
    this.goMmtPackages = [];
    if (this.channels[0]) this.form.otaChannelId = this.channels[0].otaChannelId;
  }

  flags(connection: OtaConnection) {
    return [
      connection.isAriSyncEnabled ? 'ARI' : '',
      connection.isReservationImportEnabled ? 'Import' : '',
      connection.autoConfirmOtaBookings ? 'Auto confirm' : '',
      connection.autoApplyLowRiskModifications ? 'Low-risk modify' : '',
      connection.autoCancelOnOtaCancellation ? 'Auto cancel' : '',
    ].filter(Boolean).join(', ') || '-';
  }

  private emptyForm(): OtaConnectionSaveRequest {
    return {
      hotelId: '',
      otaChannelId: 0,
      externalHotelCode: '',
      environment: 'Sandbox',
      connectionName: '',
      credentialReference: '',
      webhookSecretReference: '',
      certificateReference: '',
      autoConfirmOtaBookings: false,
      autoApplyOtaModifications: false,
      autoCancelOnOtaCancellation: false,
      isAriSyncEnabled: false,
      isReservationImportEnabled: false,
      autoApplyLowRiskModifications: true,
      autoApplyMediumRiskModifications: false,
      autoApplyHighRiskModifications: false,
      modificationPriceToleranceAmount: null,
      modificationPriceTolerancePercentage: null,
      requireApprovalForDateChange: true,
      requireApprovalForRoomTypeChange: true,
      requireApprovalForPriceChange: true,
      requireApprovalForCheckedInBooking: true,
      retryMaxAttempts: 3,
      status: 'Draft',
    };
  }

  private emptyAriSettings(): OtaAriSettingsRequest {
    return {
      autoSyncAvailability: true,
      autoSyncRates: true,
      autoSyncRestrictions: true,
      syncDelaySeconds: 30,
      syncHorizonDays: 365,
      fullRefreshSchedule: '',
      retryMaxAttempts: 3,
      rateSyncMode: 'SellRate',
      restrictionSyncMode: 'ProviderSupportedOnly',
      skipSourceOtaAfterOtaBookingImport: false,
      emergencyDisableAriSync: false,
    };
  }

  isAgodaSelected() {
    return this.channels.find(channel => channel.otaChannelId === this.form.otaChannelId)?.channelCode === 'AGODA';
  }

  isExpediaSelected() {
    return this.channels.find(channel => channel.otaChannelId === this.form.otaChannelId)?.channelCode === 'EXPEDIA';
  }

  isGoMmtSelected() {
    return this.channels.find(channel => channel.otaChannelId === this.form.otaChannelId)?.channelCode === 'GO_MMT';
  }

  private emptyAgodaSettings(): AgodaConnectionSettingsRequest {
    return {
      providerMode: 'YCS',
      agodaApiVersion: 'YCS5',
      externalHotelCode: '',
      apiBaseUrl: '',
      oauthClientIdReference: '',
      oauthClientSecretReference: '',
      accessTokenCacheKey: '',
      whitelistedIpNotes: '',
      availabilitySyncEnabled: false,
      rateSyncEnabled: false,
      restrictionSyncEnabled: false,
      bookingImportEnabled: false,
      cancellationImportEnabled: false,
      modificationImportEnabled: false,
      autoConfirmAgodaBookings: false,
      autoCancelOnAgodaCancellation: false,
      autoApplyAgodaModifications: false,
      bookingPollingIntervalMinutes: 5,
      maxRequestsPerHour: 500,
      maxRequestsPerDay: 5000,
      ariBatchSizeLimitBytes: 1000000,
    };
  }

  private emptyExpediaSettings(): ExpediaConnectionSettingsRequest {
    return {
      providerMode: 'EXPEDIA_CONNECT',
      reservationManagementMode: 'BookingNotification',
      externalHotelCode: '',
      apiBaseUrl: '',
      credentialReference: '',
      webhookSecretReference: '',
      productApiEnabled: true,
      availabilitySyncEnabled: false,
      rateSyncEnabled: false,
      restrictionSyncEnabled: false,
      bookingImportEnabled: false,
      cancellationImportEnabled: false,
      modificationImportEnabled: false,
      autoConfirmExpediaBookings: false,
      autoCancelOnExpediaCancellation: false,
      autoApplyExpediaModifications: false,
      rateTransmissionType: 'SellRate',
      bookingPollingIntervalMinutes: 5,
      maxRequestsPerHour: 500,
      maxRequestsPerDay: 5000,
      ariBatchSizeLimitBytes: 1000000,
    };
  }

  private emptyGoMmtSettings(): GoMmtConnectionSettingsRequest {
    return {
      providerMode: 'Manual',
      brandMappingMode: 'PayloadBrand',
      externalHotelCode: '',
      externalHotelName: '',
      apiBaseUrl: '',
      accessTokenReference: '',
      webhookSecretReference: '',
      approvedApiContractVersion: '',
      enableMakeMyTrip: true,
      enableGoibibo: true,
      pushAvailabilityEnabled: false,
      pushRatesEnabled: false,
      pushRestrictionsEnabled: false,
      bookingImportEnabled: false,
      cancellationImportEnabled: false,
      modificationImportEnabled: false,
      paymentStatusImportEnabled: false,
      settlementImportEnabled: false,
      gstInvoiceUploadEnabled: false,
      manualGstTrackingEnabled: true,
      autoCancelOnOtaCancellation: false,
      autoApplyOtaModifications: false,
      bookingPollingIntervalMinutes: 5,
      ariBatchSizeLimitBytes: 1000000,
    };
  }

  private emptyModificationSettings(): OtaModificationSettingsRequest {
    return {
      autoApplyLowRiskModifications: true,
      autoApplyMediumRiskModifications: false,
      autoApplyHighRiskModifications: false,
      modificationPriceToleranceAmount: null,
      modificationPriceTolerancePercentage: null,
      requireApprovalForDateChange: true,
      requireApprovalForRoomTypeChange: true,
      requireApprovalForPriceChange: true,
      requireApprovalForCheckedInBooking: true,
    };
  }
}
