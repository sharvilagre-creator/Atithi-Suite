import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { textRepairInterceptor } from './text-repair.interceptor';
import { HttpClient } from '@angular/common/http';

describe('textRepairInterceptor', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([textRepairInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('repairs mojibake strings inside json payloads', async () => {
    const responsePromise = firstValueFrom(
      httpClient.get<{ label: string; items: Array<{ name: string }> }>('/api/test/labels')
    );

    const request = http.expectOne('/api/test/labels');
    request.flush({
      label: '\u00e0\u00a4\u0096\u00e0\u00a5\u008b\u00e0\u00a4\u00b2\u00e0\u00a5\u0080 \u00e0\u00a4\u00aa\u00e0\u00a5\u008d\u00e0\u00a4\u00b0\u00e0\u00a4\u0095\u00e0\u00a4\u00be\u00e0\u00a4\u00b0',
      items: [{ name: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae' }],
    });

    const response = await responsePromise;

    expect(response.label).toBe('\u0916\u094b\u0932\u0940 \u092a\u094d\u0930\u0915\u093e\u0930');
    expect(response.items[0].name).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
  });

  it('repairs double-encoded mojibake strings inside json payloads', async () => {
    const responsePromise = firstValueFrom(
      httpClient.get<{ label: string; items: Array<{ name: string }> }>('/api/test/double-encoded')
    );

    const request = http.expectOne('/api/test/double-encoded');
    request.flush({
      label: '\u00c3\u00a0\u00c2\u00a4\u00c2\u0096\u00c3\u00a0\u00c2\u00a5\u00c2\u008b\u00c3\u00a0\u00c2\u00a4\u00c2\u00b2\u00c3\u00a0\u00c2\u00a5\u00c2\u0080\u0020\u00c3\u00a0\u00c2\u00a4\u00c2\u00aa\u00c3\u00a0\u00c2\u00a5\u00c2\u008d\u00c3\u00a0\u00c2\u00a4\u00c2\u00b0\u00c3\u00a0\u00c2\u00a4\u00c2\u0095\u00c3\u00a0\u00c2\u00a4\u00c2\u00be\u00c3\u00a0\u00c2\u00a4\u00c2\u00b0',
      items: [{ name: '\u00c3\u00a0\u00c2\u00a4\u00c2\u00a1\u00c3\u00a0\u00c2\u00a4\u00c2\u00bf\u00c3\u00a0\u00c2\u00a4\u00c2\u00b2\u00c3\u00a0\u00c2\u00a4\u00c2\u0095\u00c3\u00a0\u00c2\u00a5\u00c2\u008d\u00c3\u00a0\u00c2\u00a4\u00c2\u00b8\u0020\u00c3\u00a0\u00c2\u00a4\u00c2\u00b0\u00c3\u00a0\u00c2\u00a5\u00c2\u0082\u00c3\u00a0\u00c2\u00a4\u00c2\u00ae' }],
    });

    const response = await responsePromise;

    expect(response.label).toBe('\u0916\u094b\u0932\u0940 \u092a\u094d\u0930\u0915\u093e\u0930');
    expect(response.items[0].name).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
  });

  it('leaves non-suspicious text responses untouched', async () => {
    const responsePromise = firstValueFrom(
      httpClient.get('/api/test/plain', { responseType: 'text' })
    );

    const request = http.expectOne('/api/test/plain');
    request.flush('Normal text response');

    await expect(responsePromise).resolves.toBe('Normal text response');
  });
});
