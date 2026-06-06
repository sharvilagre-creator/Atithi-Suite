import { CommonModule } from '@angular/common';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterLink } from '@angular/router';
import { of } from 'rxjs';
import { OtaIntegrationService } from '../../core/services/ota-integration.service';
import { ExpediaHealthPageComponent } from './expedia-health-page.component';

describe('ExpediaHealthPageComponent', () => {
  let fixture: ComponentFixture<ExpediaHealthPageComponent>;
  let service: { expediaHealth: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    service = {
      expediaHealth: vi.fn(() =>
      of({
        totalCount: 1,
        items: [
          {
            connectionId: 'connection-1',
            hotelId: 'hotel-1',
            connectionStatus: 'Active',
            providerMode: 'EXPEDIA_CONNECT',
            reservationManagementMode: 'BookingNotification',
            credentialStatus: 'Configured',
            mappingStatus: 'Complete',
            pendingSyncCount: 2,
            failedSyncCount: 1,
            reservationsImportedToday: 3,
            confirmationFailureCount: 1,
            needsReviewCount: 4,
          },
        ],
      })
      ),
    };

    await TestBed.configureTestingModule({
      imports: [CommonModule, RouterLink, ExpediaHealthPageComponent],
      providers: [{ provide: OtaIntegrationService, useValue: service }, provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(ExpediaHealthPageComponent);
    fixture.detectChanges();
  });

  it('loads Expedia health rows and totals', () => {
    const component = fixture.componentInstance;

    expect(service.expediaHealth).toHaveBeenCalledWith({ pageSize: 100 });
    expect(component.rows.length).toBe(1);
    expect(component.totals.failedSync).toBe(1);
    expect(component.totals.confirmationFailures).toBe(1);
    expect(component.totals.needsReview).toBe(4);
  });
});
