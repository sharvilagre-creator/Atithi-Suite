import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuthService } from '../../../core/auth/auth.service';
import { LanguageService } from '../../../core/services/language.service';
import { LanguageSelectorComponent } from './language-selector.component';

describe('LanguageSelectorComponent', () => {
  let fixture: ComponentFixture<LanguageSelectorComponent>;
  let http: HttpTestingController;
  let authState: { authenticated: boolean; customer: boolean };

  beforeEach(async () => {
    localStorage.removeItem('atithi.language');
    authState = { authenticated: false, customer: false };

    await TestBed.configureTestingModule({
      imports: [LanguageSelectorComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            isAuthenticated: () => authState.authenticated,
            isCustomer: () => authState.customer,
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(LanguageSelectorComponent);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('renders supported languages and updates the active selection locally', () => {
    fixture.detectChanges();

    const buttons = fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>;
    expect(buttons.length).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('English');

    buttons[1].click();
    fixture.detectChanges();

    expect(TestBed.inject(LanguageService).currentLanguage).toBe('mr-IN');
    expect(buttons[1].getAttribute('aria-pressed')).toBe('true');
  });

  it('loads and saves staff language preference', () => {
    authState = { authenticated: true, customer: false };
    fixture.detectChanges();

    http.expectOne('/api/v1/users/me/language').flush({ languageCode: 'mr-IN' });
    fixture.detectChanges();

    const english = fixture.nativeElement.querySelectorAll('button')[0] as HTMLButtonElement;
    english.click();

    const save = http.expectOne('/api/v1/users/me/language');
    expect(save.request.method).toBe('PUT');
    expect(save.request.body).toEqual({ languageCode: 'en-IN' });
    save.flush({ languageCode: 'en-IN' });
  });

  it('reads customer language preference from the customer API envelope', () => {
    authState = { authenticated: true, customer: true };
    fixture.detectChanges();

    http.expectOne('/api/v1/customer/me/language').flush({ data: { languageCode: 'mr-IN' } });
    fixture.detectChanges();

    expect(TestBed.inject(LanguageService).currentLanguage).toBe('mr-IN');
  });
});
