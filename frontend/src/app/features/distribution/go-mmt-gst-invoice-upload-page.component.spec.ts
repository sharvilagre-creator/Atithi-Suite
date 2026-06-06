import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { GoMmtGstInvoiceUploadPageComponent } from './go-mmt-gst-invoice-upload-page.component';

describe('GoMmtGstInvoiceUploadPageComponent', () => {
  let service: any;

  beforeEach(async () => {
    service = {
      goMmtInvoiceUploads: vi.fn(),
      uploadGoMmtInvoice: vi.fn(),
    };
    service.goMmtInvoiceUploads.mockReturnValue(
      of({
        totalCount: 1,
        items: [
          {
            invoiceUploadRecordId: 'invoice-upload-1',
            hotelId: 'hotel-1',
            otaConnectionId: 'go-mmt-1',
            otaChannelId: 4,
            brandCode: 'GOIBIBO',
            bookingId: 'booking-1',
            invoiceId: 'invoice-1',
            externalReservationId: 'GO-1',
            uploadStatus: 'Pending',
            providerReferenceNumber: 'GSTREF1',
            errorMessage: 'Rejected by provider',
            manualTracking: false,
            createdOnUtc: '2026-06-02T00:00:00Z',
          },
        ],
      } as any)
    );
    service.uploadGoMmtInvoice.mockReturnValue(of({ success: true, message: 'Invoice upload record updated.' } as any));

    await TestBed.configureTestingModule({
      imports: [GoMmtGstInvoiceUploadPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: service }],
    }).compileComponents();
  });

  it('loads pending invoice uploads and sends manual/retry actions', () => {
    const fixture = TestBed.createComponent(GoMmtGstInvoiceUploadPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    expect(service.goMmtInvoiceUploads).toHaveBeenCalledWith(
      expect.objectContaining({ status: 'Pending', pageSize: 100 })
    );

    component.update(component.rows[0], 'MarkManual');
    component.update(component.rows[0], 'Retry');

    expect(service.uploadGoMmtInvoice).toHaveBeenCalledWith(
      'invoice-upload-1',
      expect.objectContaining({
        action: 'MarkManual',
        invoiceId: 'invoice-1',
        providerReferenceNumber: 'GSTREF1',
      })
    );
    expect(service.uploadGoMmtInvoice).toHaveBeenCalledWith(
      'invoice-upload-1',
      expect.objectContaining({ action: 'Retry' })
    );
    expect(component.message).toBe('Invoice upload record updated.');
  });
});
