import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CustomerProfileService } from './customer-profile.service';

describe('CustomerProfileService', () => {
  let service: CustomerProfileService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CustomerProfileService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads and updates only customer profile route', () => {
    service.getProfile().subscribe();
    const get = http.expectOne('/api/v1/customer/profile');
    expect(get.request.method).toBe('GET');
    get.flush({});

    service.updateProfile({
      firstName: ' Asha ',
      lastName: ' Patel ',
      email: ' asha@example.com ',
      mobileNumber: ' +919876543210 ',
      preferredCurrency: ' inr ',
      address: { city: ' Mumbai ', state: ' Maharashtra ', country: ' India ', postalCode: ' 400001 ' },
    }).subscribe();

    const update = http.expectOne('/api/v1/customer/profile');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body.firstName).toBe('Asha');
    expect(update.request.body.preferredCurrency).toBe('INR');
    expect(update.request.body.address.city).toBe('Mumbai');
    update.flush({});
  });
});
