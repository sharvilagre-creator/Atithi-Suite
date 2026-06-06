import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaConnectionsPageComponent } from './ota-connections-page.component';

describe('OtaConnectionsPageComponent', () => {
  const connection = {
    otaConnectionId: 'connection-1',
    hotelId: 'hotel-1',
    otaChannelId: 1,
    channelName: 'Booking.com',
    externalHotelCode: 'H100',
    environment: 'Sandbox',
    connectionName: 'Booking sandbox',
    credentialReference: 'configured',
    webhookSecretReference: 'configured',
    certificateReference: null,
    autoConfirmOtaBookings: true,
    autoApplyOtaModifications: false,
    autoCancelOnOtaCancellation: true,
    isAriSyncEnabled: true,
    isReservationImportEnabled: true,
    retryMaxAttempts: 3,
    status: 'Active',
  } as any;

  let ota: any;

  beforeEach(async () => {
    ota = {
      channels: vi.fn(),
      connections: vi.fn(),
      ariSettings: vi.fn(),
      updateAriSettings: vi.fn(),
      modificationSettings: vi.fn(),
      updateModificationSettings: vi.fn(),
      createConnection: vi.fn(),
      updateConnection: vi.fn(),
      testConnection: vi.fn(),
      goMmtSettings: vi.fn(),
      updateGoMmtSettings: vi.fn(),
      validateGoMmtToken: vi.fn(),
      fetchGoMmtProducts: vi.fn(),
      pullGoMmtBookings: vi.fn(),
      pullGoMmtPayments: vi.fn(),
    } as unknown as any;
    ota.channels.mockReturnValue(
      of([
        { otaChannelId: 1, channelCode: 'BOOKING_COM', channelName: 'Booking.com' } as any,
        { otaChannelId: 4, channelCode: 'GO_MMT', channelName: 'Go-MMT' } as any,
      ])
    );
    ota.connections.mockReturnValue(of({ items: [connection], totalCount: 1, page: 1, pageSize: 100 } as any));
    ota.ariSettings.mockReturnValue(
      of({
        connectionId: 'connection-1',
        hotelId: 'hotel-1',
        otaChannelId: 1,
        channelCode: 'BOOKING_COM',
        status: 'Active',
        autoSyncAvailability: true,
        autoSyncRates: false,
        autoSyncRestrictions: true,
        syncDelaySeconds: 45,
        syncHorizonDays: 180,
        retryMaxAttempts: 5,
        rateSyncMode: 'SellRate',
        restrictionSyncMode: 'ProviderSupportedOnly',
        skipSourceOtaAfterOtaBookingImport: true,
        emergencyDisableAriSync: false,
      } as any)
    );
    ota.updateAriSettings.mockReturnValue(of({ success: true, message: 'ARI settings saved.' } as any));
    ota.modificationSettings.mockReturnValue(
      of({
        connectionId: 'connection-1',
        autoApplyLowRiskModifications: true,
        autoApplyMediumRiskModifications: false,
        autoApplyHighRiskModifications: false,
        modificationPriceToleranceAmount: 0,
        modificationPriceTolerancePercentage: 0,
        requireApprovalForDateChange: true,
        requireApprovalForRoomTypeChange: true,
        requireApprovalForPriceChange: true,
        requireApprovalForCheckedInBooking: true,
        rowVersion: 'rv-mod',
      } as any)
    );
    ota.updateModificationSettings.mockReturnValue(of({ success: true, message: 'Modification policy saved.' } as any));
    ota.goMmtSettings.mockReturnValue(
      of({
        connectionId: 'go-mmt-1',
        providerMode: 'Hybrid',
        brandMappingMode: 'PayloadBrand',
        externalHotelCode: 'GOMMT100',
        externalHotelName: 'Hotel Shiv Sai',
        apiBaseUrl: 'https://partner.example',
        accessTokenReference: 'configured',
        webhookSecretReference: 'configured',
        approvedApiContractVersion: '2026-05',
        enableMakeMyTrip: true,
        enableGoibibo: true,
        pushAvailabilityEnabled: true,
        pushRatesEnabled: true,
        pushRestrictionsEnabled: false,
        bookingImportEnabled: true,
        cancellationImportEnabled: true,
        modificationImportEnabled: true,
        paymentStatusImportEnabled: true,
        settlementImportEnabled: true,
        gstInvoiceUploadEnabled: false,
        manualGstTrackingEnabled: true,
        autoCancelOnOtaCancellation: true,
        autoApplyOtaModifications: false,
        bookingPollingIntervalMinutes: 10,
        ariBatchSizeLimitBytes: 500000,
        tokenValidationStatus: { status: 'Configured' },
        rowVersion: 'rv-go-mmt',
      } as any)
    );
    ota.updateGoMmtSettings.mockReturnValue(of({ success: true, message: 'Go-MMT settings saved.', data: { tokenValidationStatus: { status: 'Configured' } } } as any));
    ota.validateGoMmtToken.mockReturnValue(of({ success: true, message: 'Go-MMT token valid.', data: { status: 'Valid' } } as any));
    ota.fetchGoMmtProducts.mockReturnValue(
      of({
        success: true,
        message: 'Go-MMT products fetched.',
        data: {
          rooms: [{ externalRoomTypeCode: 'DLX', externalRoomTypeName: 'Deluxe', sellable: true }],
          ratePlans: [{ externalRatePlanCode: 'BAR', externalRoomTypeCode: 'DLX', pricingMode: 'SellRate' }],
          packages: [{ externalPackageCode: 'PKG1', externalPackageName: 'Breakfast', linkedRate: true }],
        },
      } as any)
    );
    ota.pullGoMmtBookings.mockReturnValue(of({ success: true, message: 'Go-MMT bookings pulled.', data: { processedCount: 2 } } as any));
    ota.pullGoMmtPayments.mockReturnValue(of({ success: true, message: 'Go-MMT payments pulled.', data: { paymentRecordsUpdated: 1 } } as any));

    await TestBed.configureTestingModule({
      imports: [OtaConnectionsPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: ota }],
    }).compileComponents();
  });

  it('renders ARI settings toggles, numeric controls, save state, and validation bounds', () => {
    const fixture = TestBed.createComponent(OtaConnectionsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.edit(connection);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.querySelector('input[name="autoSyncAvailability"]')).toBeTruthy();
    expect(root.querySelector('input[name="autoSyncRates"]')).toBeTruthy();
    expect(root.querySelector('input[name="autoSyncRestrictions"]')).toBeTruthy();
    expect(root.querySelector('input[name="skipSourceOtaAfterOtaBookingImport"]')).toBeTruthy();
    expect(root.querySelector<HTMLInputElement>('input[name="syncDelaySeconds"]')?.max).toBe('300');
    expect(root.querySelector<HTMLInputElement>('input[name="syncHorizonDays"]')?.max).toBe('365');
    expect(root.querySelector<HTMLInputElement>('input[name="ariRetryMaxAttempts"]')?.max).toBe('10');
    expect(root.textContent).toContain('Save ARI Settings');
  });

  it('saves ARI settings with normalized numeric values and shows the save message', () => {
    const fixture = TestBed.createComponent(OtaConnectionsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.edit(connection);
    fixture.componentInstance.ariSettings.syncDelaySeconds = '60' as any;
    fixture.componentInstance.ariSettings.syncHorizonDays = '90' as any;
    fixture.componentInstance.ariSettings.retryMaxAttempts = '4' as any;

    fixture.componentInstance.saveAriSettings();

    expect(ota.updateAriSettings).toHaveBeenCalledWith(
      'connection-1',
      expect.objectContaining({ syncDelaySeconds: 60, syncHorizonDays: 90, retryMaxAttempts: 4 })
    );
    expect(fixture.componentInstance.message).toBe('ARI settings saved.');
  });

  it('renders and saves modification policy controls with validation bounds', () => {
    const fixture = TestBed.createComponent(OtaConnectionsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.edit(connection);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.querySelector('input[name="autoApplyLowRiskModifications"]')).toBeTruthy();
    expect(root.querySelector('input[name="autoApplyMediumRiskModifications"]')).toBeTruthy();
    expect(root.querySelector('input[name="autoApplyHighRiskModifications"]')).toBeTruthy();
    expect(root.querySelector('input[name="requireApprovalForDateChange"]')).toBeTruthy();
    expect(root.querySelector<HTMLInputElement>('input[name="modificationPriceToleranceAmount"]')?.min).toBe('0');
    expect(root.querySelector<HTMLInputElement>('input[name="modificationPriceTolerancePercentage"]')?.max).toBe('100');

    fixture.componentInstance.modificationSettings.modificationPriceToleranceAmount = '250' as any;
    fixture.componentInstance.modificationSettings.modificationPriceTolerancePercentage = '5' as any;
    fixture.componentInstance.saveModificationSettings();

    expect(ota.updateModificationSettings).toHaveBeenCalledWith(
      'connection-1',
      expect.objectContaining({ modificationPriceToleranceAmount: 250, modificationPriceTolerancePercentage: 5, rowVersion: 'rv-mod' })
    );
    expect(fixture.componentInstance.message).toBe('Modification policy saved.');
  });

  it('renders Go-MMT settings with masked token references and saves normalized controls', () => {
    const fixture = TestBed.createComponent(OtaConnectionsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.edit({
      ...connection,
      otaConnectionId: 'go-mmt-1',
      otaChannelId: 4,
      channelCode: 'GO_MMT',
      channelName: 'Go-MMT',
      connectionName: 'Go-MMT direct',
    } as any);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.textContent).toContain('Go-MMT Settings');
    expect(root.querySelector<HTMLInputElement>('input[name="goMmtAccessTokenReference"]')?.value).toBe('');
    expect(root.querySelector('input[name="goMmtEnableMakeMyTrip"]')).toBeTruthy();
    expect(root.querySelector('input[name="goMmtEnableGoibibo"]')).toBeTruthy();
    expect(root.querySelector('input[name="goMmtPushAvailabilityEnabled"]')).toBeTruthy();
    expect(root.querySelector('input[name="goMmtGstInvoiceUploadEnabled"]')).toBeTruthy();

    fixture.componentInstance.goMmtSettings.bookingPollingIntervalMinutes = '15' as any;
    fixture.componentInstance.goMmtSettings.ariBatchSizeLimitBytes = '600000' as any;
    fixture.componentInstance.saveGoMmtSettings();

    expect(ota.updateGoMmtSettings).toHaveBeenCalledWith(
      'go-mmt-1',
      expect.objectContaining({
        externalHotelCode: 'GOMMT100',
        bookingPollingIntervalMinutes: 15,
        ariBatchSizeLimitBytes: 600000,
        rowVersion: 'rv-go-mmt',
      })
    );
    expect(fixture.componentInstance.message).toBe('Go-MMT settings saved.');
  });

  it('validates Go-MMT token, fetches products, and pulls booking/payment windows', () => {
    const fixture = TestBed.createComponent(OtaConnectionsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.edit({
      ...connection,
      otaConnectionId: 'go-mmt-1',
      otaChannelId: 4,
      channelCode: 'GO_MMT',
      channelName: 'Go-MMT',
    } as any);

    fixture.componentInstance.validateGoMmtToken();
    fixture.componentInstance.fetchGoMmtProducts();
    fixture.componentInstance.pullGoMmtBookings();
    fixture.componentInstance.pullGoMmtPayments();

    expect(ota.validateGoMmtToken).toHaveBeenCalledWith(
      'go-mmt-1',
      expect.objectContaining({ forceRefresh: true })
    );
    expect(ota.fetchGoMmtProducts).toHaveBeenCalledWith(
      'go-mmt-1',
      expect.objectContaining({ includeRooms: true, includeRatePlans: true, includePackages: true })
    );
    expect(ota.pullGoMmtBookings).toHaveBeenCalledWith(
      'go-mmt-1',
      expect.objectContaining({ includeCancellations: true, includeModifications: true })
    );
    expect(ota.pullGoMmtPayments).toHaveBeenCalledWith(
      'go-mmt-1',
      expect.objectContaining({ brand: null })
    );
    expect(fixture.componentInstance.goMmtRooms.length).toBe(1);
    expect(fixture.componentInstance.goMmtPackages[0].externalPackageCode).toBe('PKG1');
  });
});
