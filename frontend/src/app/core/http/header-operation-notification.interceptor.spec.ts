import { Component } from '@angular/core';
import { HttpClient, HttpContext, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { HeaderOperationNotificationService } from '../../shared/components/header-operation-notification.service';
import {
  headerOperationNotificationInterceptor,
  SUPPRESS_HEADER_OPERATION_NOTIFICATION,
} from './header-operation-notification.interceptor';

@Component({
  standalone: true,
  template: '',
})
class TestRouteComponent {}

describe('headerOperationNotificationInterceptor', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;
  let notifications: HeaderOperationNotificationService;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'admin/front-office/bookings', component: TestRouteComponent },
          { path: 'login', component: TestRouteComponent },
        ]),
        provideHttpClient(withInterceptors([headerOperationNotificationInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    notifications = TestBed.inject(HeaderOperationNotificationService);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    notifications.clear();
    http.verify();
  });

  it('shows a green header notification for successful PMS operations', async () => {
    await router.navigateByUrl('/admin/front-office/bookings');

    const responsePromise = firstValueFrom(
      httpClient.post('/api/v1/bookings/save', { bookingId: 'booking-1' })
    );

    const request = http.expectOne('/api/v1/bookings/save');
    request.flush({ success: true, message: 'Booking saved successfully.' });

    await responsePromise;

    expect(notifications.notification()).toEqual(expect.objectContaining({
      message: 'Booking saved successfully.',
      type: 'success',
    }));
  });

  it('uses a short success fallback when the PMS operation response has no message', async () => {
    await router.navigateByUrl('/admin/front-office/bookings');

    const responsePromise = firstValueFrom(
      httpClient.post('/api/v1/bookings/save', { bookingId: 'booking-1' })
    );

    const request = http.expectOne('/api/v1/bookings/save');
    request.flush({ success: true });

    await responsePromise;

    expect(notifications.notification()).toEqual(expect.objectContaining({
      message: 'Success',
      type: 'success',
    }));
  });

  it('shows a red header notification for failed PMS operations', async () => {
    await router.navigateByUrl('/admin/front-office/bookings');

    const responsePromise = firstValueFrom(
      httpClient.put('/api/v1/bookings/save', { bookingId: 'booking-1' })
    );

    const request = http.expectOne('/api/v1/bookings/save');
    request.flush(
      { message: 'Unable to save booking.' },
      { status: 400, statusText: 'Bad Request' }
    );

    await expect(responsePromise).rejects.toBeTruthy();

    expect(notifications.notification()).toEqual(expect.objectContaining({
      message: 'Unable to save booking.',
      type: 'error',
    }));
  });

  it('uses a short error fallback when the PMS operation failure has no message', async () => {
    await router.navigateByUrl('/admin/front-office/bookings');

    const responsePromise = firstValueFrom(
      httpClient.put('/api/v1/bookings/save', { bookingId: 'booking-1' })
    );

    const request = http.expectOne('/api/v1/bookings/save');
    request.flush(null, { status: 500, statusText: 'Server Error' });

    await expect(responsePromise).rejects.toBeTruthy();

    expect(notifications.notification()).toEqual(expect.objectContaining({
      message: 'Error',
      type: 'error',
    }));
  });

  it('does not show notifications for PMS reads', async () => {
    await router.navigateByUrl('/admin/front-office/bookings');

    const responsePromise = firstValueFrom(
      httpClient.get('/api/v1/bookings')
    );

    const request = http.expectOne('/api/v1/bookings');
    request.flush({ success: true, message: 'Bookings loaded.' });

    await responsePromise;

    expect(notifications.notification()).toBeNull();
  });

  it('does not show notifications outside the PMS shell', async () => {
    await router.navigateByUrl('/login');

    const responsePromise = firstValueFrom(
      httpClient.post('/api/v1/bookings/save', { bookingId: 'booking-1' })
    );

    const request = http.expectOne('/api/v1/bookings/save');
    request.flush({ success: true, message: 'Booking saved successfully.' });

    await responsePromise;

    expect(notifications.notification()).toBeNull();
  });

  it('allows a request to suppress the automatic header notification', async () => {
    await router.navigateByUrl('/admin/front-office/bookings');

    const responsePromise = firstValueFrom(
      httpClient.post(
        '/api/v1/bookings/save',
        { bookingId: 'booking-1' },
        { context: new HttpContext().set(SUPPRESS_HEADER_OPERATION_NOTIFICATION, true) }
      )
    );

    const request = http.expectOne('/api/v1/bookings/save');
    request.flush({ success: true, message: 'Booking saved successfully.' });

    await responsePromise;

    expect(notifications.notification()).toBeNull();
  });
});
