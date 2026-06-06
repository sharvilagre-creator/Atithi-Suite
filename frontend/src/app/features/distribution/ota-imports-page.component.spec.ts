import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaImportsPageComponent } from './ota-imports-page.component';

describe('OtaImportsPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      connections: vi.fn(),
      reservationImports: vi.fn(),
      needsReview: vi.fn(),
      pullExpediaReservations: vi.fn(),
      pullGoMmtBookings: vi.fn(),
      confirmExpediaReservation: vi.fn(),
      retryReservationImport: vi.fn(),
      resolveReservationImport: vi.fn(),
      resolveNeedsReview: vi.fn(),
    };
    ota.connections.mockReturnValue(
      of({
        items: [
          { otaConnectionId: 'expedia-1', channelCode: 'EXPEDIA', connectionName: 'Expedia' },
          { otaConnectionId: 'go-mmt-1', channelCode: 'GO_MMT', connectionName: 'Go-MMT' },
        ],
        totalCount: 2,
      } as any)
    );
    ota.reservationImports.mockReturnValue(
      of({
        items: [
          {
            otaReservationImportId: 'import-1',
            channelCode: 'GO_MMT',
            reservationAction: 'Create',
            externalReservationId: 'MMT-1',
            guestName: 'Asha',
            currencyCode: 'INR',
            importStatus: 'NeedsReview',
            providerConfirmationStatus: 'NotRequired',
            otaBookingBrandCode: 'MAKEMYTRIP',
            goMmtPaymentStatus: 'Paid',
            goMmtInvoiceStatus: 'Pending',
            goMmtBookingVoucherUrl: 'https://voucher.example/MMT-1',
          },
          {
            otaReservationImportId: 'import-2',
            channelCode: 'EXPEDIA',
            reservationAction: 'Create',
            externalReservationId: 'EXP-1',
            guestName: 'Nikhil',
            currencyCode: 'INR',
            importStatus: 'Processed',
            providerConfirmationStatus: 'Pending',
          },
        ],
        totalCount: 2,
      } as any)
    );
    ota.needsReview.mockReturnValue(of({ items: [], totalCount: 0 } as any));
    ota.pullGoMmtBookings.mockReturnValue(of({ success: true, message: 'Go-MMT bookings pulled.', data: { processedCount: 1, duplicateCount: 0 } } as any));
    ota.pullExpediaReservations.mockReturnValue(of({ success: true, data: { fetchedCount: 1, duplicateCount: 0 } } as any));
    ota.confirmExpediaReservation.mockReturnValue(of({ success: true, message: 'Expedia confirmation saved.' } as any));
    ota.retryReservationImport.mockReturnValue(of({ success: true, message: 'Import retry queued.' } as any));
    ota.resolveReservationImport.mockReturnValue(of({ success: true, message: 'Import resolved.' } as any));
    ota.resolveNeedsReview.mockReturnValue(of({ success: true, message: 'NeedsReview resolved.' } as any));

    await TestBed.configureTestingModule({
      imports: [OtaImportsPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: ota }],
    }).compileComponents();
  });

  it('renders Go-MMT filters, voucher metadata, and filters client-side by brand/payment/invoice', () => {
    const fixture = TestBed.createComponent(OtaImportsPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    const root: HTMLElement = fixture.nativeElement;

    expect(root.textContent).toContain('All Go-MMT brands');
    expect(root.textContent).toContain('Voucher');

    component.channelCode = 'GO_MMT';
    component.goMmtBrandCode = 'MAKEMYTRIP';
    component.paymentStatus = 'Paid';
    component.invoiceStatus = 'Pending';
    component.load();

    expect(ota.reservationImports).toHaveBeenCalledWith(
      expect.objectContaining({
        channelCode: 'GO_MMT',
        brandCode: 'MAKEMYTRIP',
        paymentStatus: 'Paid',
        invoiceStatus: 'Pending',
      })
    );
    expect(component.imports.length).toBe(1);
    expect(component.imports[0].externalReservationId).toBe('MMT-1');
  });

  it('pulls Go-MMT bookings using the selected connection and brand', () => {
    const fixture = TestBed.createComponent(OtaImportsPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.goMmtConnectionId = 'go-mmt-1';
    component.goMmtBrandCode = 'GOIBIBO';
    component.pullGoMmt();

    expect(ota.pullGoMmtBookings).toHaveBeenCalledWith(
      'go-mmt-1',
      expect.objectContaining({
        brand: 'GOIBIBO',
        includeCancellations: true,
        includeModifications: true,
      })
    );
    expect(component.message).toContain('Go-MMT bookings pulled.');
  });
});
