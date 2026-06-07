import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { linenPageProviders } from './linen-component-test-support.test-support';
import { LinenLocationMasterPageComponent } from './linen-location-master-page.component';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LinenLocationMasterPageComponent', () => {
  it('loads stock locations and renders the location master page', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.locations).toHaveLength(1);
    expect(service['locations']).toHaveBeenCalledWith('hotel-1', {
      search: '',
      locationType: '',
      pageSize: 200,
    });
    expect(text(fixture)).toContain('Linen Locations');
    expect(text(fixture)).toContain('Main Store');
  });

  it('saves location and par-level payloads', async () => {
    const { component, service } = await createComponent();
    const locationRequest = {
      locationCode: 'PANTRY-2',
      locationName: 'Second Floor Pantry',
      locationType: 'FloorPantry',
      roomId: null,
      floorId: 2,
      vendorId: null,
      isStockHolding: true,
      status: 'Active',
    };
    const parRequest = {
      linenLocationId: 'loc-1',
      linenItemId: 'item-1',
      minimumStockQty: 10,
      maximumStockQty: 25,
      reorderQty: 12,
      status: 'Active',
    };

    component.form = locationRequest;
    component.parForm = parRequest;
    component.saveLocation();
    component.saveParLevel();

    expect(service['saveLocation']).toHaveBeenCalledWith('hotel-1', locationRequest, null);
    expect(service['saveParLevel']).toHaveBeenCalledWith('hotel-1', parRequest);
  });

  it('supports editing an existing location', async () => {
    const { component } = await createComponent();

    component.editLocation(component.locations[0]);

    expect(component.editingLocationId).toBe('loc-1');
    expect(component.form.locationCode).toBe('MAIN');
    expect(component.form.isStockHolding).toBe(true);
  });

  it('shows inactive stock-holding validation errors returned by the API', async () => {
    const { fixture, component } = await createComponent({
      saveParLevel: vi.fn(() => throwError(() => ({ error: { message: 'Location must be active stock holding.' } }))),
    });

    component.parForm = {
      linenLocationId: 'inactive-location',
      linenItemId: 'item-1',
      minimumStockQty: 10,
      maximumStockQty: null,
      reorderQty: null,
      status: 'Active',
    };
    component.saveParLevel();
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Location must be active stock holding.');
    expect(text(fixture)).toContain('Location must be active stock holding.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LinenLocationMasterPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LinenLocationMasterPageComponent);
  fixture.detectChanges();

  return {
    fixture,
    component: fixture.componentInstance,
    service: TestBed.inject(LinenLaundryService) as unknown as ServiceSpy,
  };
}

function text(fixture: { nativeElement: HTMLElement }) {
  return fixture.nativeElement.textContent ?? '';
}
