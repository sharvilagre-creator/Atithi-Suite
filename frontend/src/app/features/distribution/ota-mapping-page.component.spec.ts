import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { OtaMappingPageComponent } from './ota-mapping-page.component';

describe('OtaMappingPageComponent', () => {
  let ota: any;

  beforeEach(async () => {
    ota = {
      connections: vi.fn(),
      roomMappings: vi.fn(),
      rateMappings: vi.fn(),
      saveRoomMappings: vi.fn(),
      saveRateMappings: vi.fn(),
      fetchAgodaProducts: vi.fn(),
      fetchExpediaProducts: vi.fn(),
      fetchGoMmtProducts: vi.fn(),
    };
    ota.connections.mockReturnValue(
      of({
        items: [
          {
            otaConnectionId: 'go-mmt-1',
            connectionName: 'Go-MMT Direct',
            channelName: 'Go-MMT',
            channelCode: 'GO_MMT',
          },
        ],
        totalCount: 1,
      } as any)
    );
    ota.roomMappings.mockReturnValue(of([]));
    ota.rateMappings.mockReturnValue(of([]));
    ota.saveRoomMappings.mockReturnValue(of({ success: true, message: 'Room mappings saved.' } as any));
    ota.saveRateMappings.mockReturnValue(of({ success: true, message: 'Rate mappings saved.' } as any));
    ota.fetchGoMmtProducts.mockReturnValue(
      of({
        success: true,
        data: {
          rooms: [
            {
              externalRoomTypeCode: 'DLX',
              externalRoomTypeName: 'Deluxe',
              sellable: true,
              suggestedRoomTypeId: 'room-1',
            },
          ],
          ratePlans: [
            {
              externalRoomTypeCode: 'DLX',
              externalRatePlanCode: 'BAR',
              externalRatePlanName: 'Best Available',
              pricingMode: 'SellRate',
              suggestedRatePlanId: 'rate-1',
            },
          ],
          packages: [
            {
              externalPackageCode: 'PKG-BF',
              externalPackageName: 'Breakfast',
              externalRatePlanCode: 'BAR',
              externalMealPlanCode: 'CP',
              externalInclusionCode: 'BF',
              linkedRate: true,
            },
          ],
        },
      } as any)
    );

    await TestBed.configureTestingModule({
      imports: [OtaMappingPageComponent],
      providers: [
        { provide: OtaIntegrationService, useValue: ota },
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({ connectionId: 'go-mmt-1' }) } } },
      ],
    }).compileComponents();
  });

  it('fetches Go-MMT products and exposes package mapping controls', () => {
    const fixture = TestBed.createComponent(OtaMappingPageComponent);
    fixture.detectChanges();

    const root: HTMLElement = fixture.nativeElement;
    expect(root.textContent).toContain('Fetch Go-MMT Products');

    fixture.componentInstance.fetchGoMmtProducts();
    fixture.detectChanges();

    expect(ota.fetchGoMmtProducts).toHaveBeenCalledWith(
      'go-mmt-1',
      expect.objectContaining({ includeRooms: true, includeRatePlans: true, includePackages: true })
    );
    expect(root.textContent).toContain('Package code');
    expect(root.textContent).toContain('Meal');
    expect(root.textContent).toContain('Inclusion');
    expect(fixture.componentInstance.rateRows.some(row => row.externalPackageCode === 'PKG-BF' && row.isLinkedRate)).toBe(true);
  });

  it('saves Go-MMT rate package, meal, inclusion, and linked-rate fields', () => {
    const fixture = TestBed.createComponent(OtaMappingPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.rateRows = [
      {
        externalRoomTypeCode: 'DLX',
        externalRatePlanCode: 'BAR',
        externalRatePlanName: 'Best Available',
        externalProductCode: '',
        externalProductName: '',
        externalPackageCode: 'PKG-BF',
        externalPackageName: 'Breakfast',
        externalMealPlanCode: 'CP',
        externalInclusionCode: 'BF',
        isLinkedRate: true,
        linkedRateRuleJson: '{"offset":10}',
        ratePlanId: 'rate-1',
        pricingMode: 'SellRate',
        isActive: true,
      },
    ];

    fixture.componentInstance.saveRates();

    expect(ota.saveRateMappings).toHaveBeenCalledWith(
      'go-mmt-1',
      {
        mappings: [
          expect.objectContaining({
            externalPackageCode: 'PKG-BF',
            externalPackageName: 'Breakfast',
            externalMealPlanCode: 'CP',
            externalInclusionCode: 'BF',
            isLinkedRate: true,
            linkedRateRuleJson: '{"offset":10}',
          }),
        ],
      }
    );
  });

  it('shows validation errors and allows product fetch retry from mapping page', () => {
    const fixture = TestBed.createComponent(OtaMappingPageComponent);
    fixture.detectChanges();

    ota.saveRateMappings.mockReturnValueOnce(throwError(() => ({ error: { message: 'GO_MMT_PACKAGE_MAPPING_MISSING' } })));
    fixture.componentInstance.rateRows = [
      {
        externalRoomTypeCode: 'DLX',
        externalRatePlanCode: 'BAR',
        externalRatePlanName: '',
        externalProductCode: '',
        externalProductName: '',
        externalPackageCode: '',
        externalPackageName: '',
        externalMealPlanCode: '',
        externalInclusionCode: '',
        isLinkedRate: false,
        linkedRateRuleJson: '',
        ratePlanId: 'rate-1',
        pricingMode: 'SellRate',
        isActive: true,
      },
    ];

    fixture.componentInstance.saveRates();
    expect(fixture.componentInstance.message).toBe('GO_MMT_PACKAGE_MAPPING_MISSING');

    fixture.componentInstance.fetchGoMmtProducts();
    fixture.componentInstance.fetchGoMmtProducts();

    expect(fixture.componentInstance.message).toContain('Go-MMT product candidate');
    expect(ota.fetchGoMmtProducts).toHaveBeenCalledTimes(2);
    expect(ota.saveRateMappings).toHaveBeenCalled();
  });
});
