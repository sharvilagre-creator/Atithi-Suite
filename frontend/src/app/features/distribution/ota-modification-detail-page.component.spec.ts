import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaModificationDetailPageComponent } from './ota-modification-detail-page.component';

describe('OtaModificationDetailPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      modification: vi.fn(),
      validateModification: vi.fn(),
      approveModification: vi.fn(),
      applyModification: vi.fn(),
      ignoreModification: vi.fn(),
      retryModification: vi.fn(),
      rejectModification: vi.fn(),
    };
    ota.modification.mockReturnValue(of(detail()));
    ota.validateModification.mockReturnValue(of({ success: true, message: 'Validated' }));
    ota.approveModification.mockReturnValue(of({ success: true, message: 'Approved' }));
    ota.applyModification.mockReturnValue(of({ success: true, message: 'Applied' }));
    ota.ignoreModification.mockReturnValue(of({ success: true, message: 'Ignored' }));
    ota.retryModification.mockReturnValue(of({ success: true, message: 'Retried' }));
    ota.rejectModification.mockReturnValue(of({ success: true, message: 'Rejected' }));

    await TestBed.configureTestingModule({
      imports: [OtaModificationDetailPageComponent],
      providers: [
        provideRouter([]),
        { provide: OtaIntegrationService, useValue: ota },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ reviewId: 'review-1' }) } } },
      ],
    }).compileComponents();
  });

  it('renders side-by-side comparison, severity text, validation errors, impact, and command buttons', () => {
    const fixture = TestBed.createComponent(OtaModificationDetailPageComponent);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.textContent).toContain('Current PMS');
    expect(root.textContent).toContain('OTA Modified');
    expect(root.textContent).toContain('CheckoutDate');
    expect(root.textContent).toContain('High');
    expect(root.textContent).toContain('ROOM_MAPPING_MISSING');
    expect(root.textContent).toContain('Old/new ARI range queued');
    expect(root.textContent).toContain('Status History');
    expect(root.querySelectorAll('button').length).toBeGreaterThanOrEqual(6);
  });

  it('runs validate, approve, apply, retry, reject, ignore, and reloads detail', () => {
    const fixture = TestBed.createComponent(OtaModificationDetailPageComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;
    component.decisionNote = 'Operations reviewed.';

    component.validate();
    component.approve();
    component.apply();
    component.retry();
    component.reject();
    component.ignore();

    expect(ota.validateModification).toHaveBeenCalledWith('review-1');
    expect(ota.approveModification).toHaveBeenCalledWith('review-1', expect.objectContaining({ remarks: 'Operations reviewed.' }));
    expect(ota.applyModification).toHaveBeenCalledWith('review-1', expect.objectContaining({ remarks: 'Operations reviewed.' }));
    expect(ota.retryModification).toHaveBeenCalledWith('review-1');
    expect(ota.rejectModification).toHaveBeenCalledWith('review-1', expect.objectContaining({ remarks: 'Operations reviewed.' }));
    expect(ota.ignoreModification).toHaveBeenCalledWith('review-1', expect.objectContaining({ remarks: 'Operations reviewed.' }));
  });

  it('shows Expedia payment risk fields and blocks critical apply until approval', () => {
    ota.modification.mockReturnValueOnce(of({
      ...detail(),
      otaChannelName: 'Expedia',
      riskLevel: 'Critical',
      reviewStatus: 'NeedsReview',
      validationStatus: 'Valid',
      externalModifiedOnUtc: '2026-06-02T08:00:00Z',
      otaModifiedSnapshot: {
        ...detail().otaModifiedSnapshot,
        paymentCollectType: 'HotelCollect',
        expediaBusinessModel: 'Agency',
        virtualCardStatus: 'Active',
        providerConfirmationStatus: 'Pending',
      },
    }));
    const fixture = TestBed.createComponent(OtaModificationDetailPageComponent);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.textContent).toContain('Expedia Review');
    expect(root.textContent).toContain('Virtual card');
    expect(fixture.componentInstance.canApply()).toBe(false);
  });

  it('shows Go-MMT package, GST, corporate fields and requires audit note before ignore', () => {
    ota.modification.mockReturnValueOnce(of({
      ...detail(),
      otaChannelName: 'MakeMyTrip / Goibibo',
      riskLevel: 'High',
      reviewStatus: 'NeedsReview',
      validationStatus: 'Valid',
      canAutoApply: false,
      requiresApproval: true,
      otaModifiedSnapshot: {
        ...detail().otaModifiedSnapshot,
        externalPackageCode: 'DLX-BAR-BF',
        paymentCollectType: 'OTACollect',
        goMmtPaymentStatus: 'Paid',
        goMmtInvoiceStatus: 'Pending',
        isMyBizBooking: true,
        cancellationPolicyCode: 'FLEX',
      },
      changes: [
        { changeGroup: 'Package', fieldName: 'ExternalPackageCode', oldValue: 'OLD', newValue: 'DLX-BAR-BF', changeSeverity: 'High' },
        { changeGroup: 'GST', fieldName: 'GoMmtInvoiceStatus', oldValue: 'NotRequired', newValue: 'Pending', changeSeverity: 'High' },
      ],
    }));
    const fixture = TestBed.createComponent(OtaModificationDetailPageComponent);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.textContent).toContain('Go-MMT Review');
    expect(root.textContent).toContain('DLX-BAR-BF');
    expect(root.textContent).toContain('GST invoice');
    expect(root.textContent).toContain('MyBiz');
    expect(fixture.componentInstance.canApply()).toBe(false);

    fixture.componentInstance.ignore();
    expect(ota.ignoreModification).not.toHaveBeenCalled();
    expect(fixture.componentInstance.message).toContain('Enter an audit note');

    fixture.componentInstance.decisionNote = 'Duplicate provider change.';
    fixture.componentInstance.ignore();
    expect(ota.ignoreModification).toHaveBeenCalledWith('review-1', expect.objectContaining({ remarks: 'Duplicate provider change.' }));
  });

  it('loads masked raw payload only through the explicit raw payload action', () => {
    ota.modification.mockReturnValueOnce(of(detail())).mockReturnValueOnce(of({ ...detail(), rawPayloadJson: '{"card_number":"***","cvv":"***"}' }));
    const fixture = TestBed.createComponent(OtaModificationDetailPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.loadRawPayload();
    fixture.detectChanges();

    expect(ota.modification).toHaveBeenLastCalledWith('review-1', true);
    expect(fixture.nativeElement.textContent).toContain('"card_number":"***"');
    expect(fixture.nativeElement.textContent).not.toContain('4111111111111111');
  });

  it('shows an error message when detail loading fails', () => {
    ota.modification.mockReturnValueOnce(throwError(() => new Error('failed')));
    const fixture = TestBed.createComponent(OtaModificationDetailPageComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.message).toBe('OTA modification could not be loaded.');
  });

  function detail() {
    return {
      otaModificationReviewId: 'review-1',
      externalReservationId: 'res-1',
      modificationType: 'StayDates',
      riskLevel: 'High',
      reviewStatus: 'NeedsReview',
      validationStatus: 'Invalid',
      canAutoApply: false,
      requiresApproval: true,
      currentBookingSnapshot: {
        checkInDate: '2026-06-01',
        checkoutDate: '2026-06-03',
        roomTypeName: 'Deluxe',
        guestName: 'Ada Lovelace',
        totalAmount: 12000,
        currencyCode: 'INR',
      },
      otaModifiedSnapshot: {
        checkInDate: '2026-06-02',
        checkoutDate: '2026-06-04',
        roomTypeName: 'Suite',
        guestName: 'Ada Lovelace',
        totalAmount: 13500,
        currencyCode: 'INR',
      },
      changes: [
        {
          changeGroup: 'Stay',
          fieldName: 'CheckoutDate',
          oldValue: '2026-06-03',
          newValue: '2026-06-04',
          changeSeverity: 'High',
        },
      ],
      validationErrors: [{ code: 'ROOM_MAPPING_MISSING', message: 'Map Suite.', severity: 'Critical' }],
      impactSummary: { summaryText: 'Old/new ARI range queued', ariImpact: true, inventoryImpact: true, amountDifference: 1500 },
      statusHistory: [{ newStatus: 'NeedsReview', reason: 'Compared' }],
    } as any;
  }
});
