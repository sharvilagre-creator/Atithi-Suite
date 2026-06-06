import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { OtaSettlementFinanceService } from '../../core/services/ota-settlement-finance.service';
import { OtaSettlementImportPageComponent } from './ota-settlement-import-page.component';

describe('OtaSettlementImportPageComponent', () => {
  let settlements: any;

  beforeEach(async () => {
    settlements = { importFile: vi.fn().mockReturnValue(of({ success: true, message: 'Imported', data: importResult() })) };
    await TestBed.configureTestingModule({
      imports: [OtaSettlementImportPageComponent],
      providers: [{ provide: OtaSettlementFinanceService, useValue: settlements }],
    }).compileComponents();
  });

  it('requires a file before import', () => {
    const fixture = TestBed.createComponent(OtaSettlementImportPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.import();

    expect(fixture.componentInstance.error).toContain('Select');
    expect(settlements.importFile).not.toHaveBeenCalled();
  });

  it('submits selected file and displays validation result', () => {
    const fixture = TestBed.createComponent(OtaSettlementImportPageComponent);
    const component = fixture.componentInstance;
    Object.assign(component, {
      hotelId: 'hotel-1',
      otaConnectionId: 'connection-1',
      batchNumber: 'SETTLE-1',
      settlementPeriodFrom: '2026-06-01',
      settlementPeriodTo: '2026-06-07',
      grossAmount: 1000,
      commissionAmount: 80,
      taxAmount: 20,
      netAmount: 900,
      file: new File(['csv'], 'settlement.csv', { type: 'text/csv' }),
    });

    component.import();
    fixture.detectChanges();

    expect(settlements.importFile).toHaveBeenCalledWith(expect.objectContaining({ file: component.file, batchNumber: 'SETTLE-1' }));
    expect(component.message).toBe('Imported');
    expect(fixture.nativeElement.textContent).toContain('SETTLE-1');
  });

  it('shows service errors', () => {
    settlements.importFile.mockReturnValueOnce(throwError(() => ({ error: { message: 'Upload failed' } })));
    const fixture = TestBed.createComponent(OtaSettlementImportPageComponent);
    fixture.componentInstance.file = new File(['csv'], 'settlement.csv');

    fixture.componentInstance.import();

    expect(fixture.componentInstance.error).toBe('Upload failed');
  });

  function importResult() {
    return {
      batch: { batchNumber: 'SETTLE-1' },
      validation: {
        isValid: true,
        lineCount: 1,
        errorCount: 0,
        headerNetAmount: 900,
        calculatedNetAmount: 900,
        differenceAmount: 0,
        issues: [],
      },
    };
  }
});
