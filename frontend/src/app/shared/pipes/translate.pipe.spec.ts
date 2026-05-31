import { TestBed } from '@angular/core/testing';
import { TranslationService } from '../../core/services/translation.service';
import { TranslatePipe } from './translate.pipe';

describe('TranslatePipe', () => {
  it('delegates key and params to the translation service', () => {
    const translations = {
      translate: vi.fn((key: string, params?: Record<string, string | number>) =>
        params ? `${key}:${params['name']}` : `translated:${key}`
      ),
    };

    TestBed.configureTestingModule({
      providers: [{ provide: TranslationService, useValue: translations }],
    });

    const pipe = TestBed.runInInjectionContext(() => new TranslatePipe());

    expect(pipe.transform('layout.logout')).toBe('translated:layout.logout');
    expect(pipe.transform('welcome.message', { name: 'Asha' })).toBe('welcome.message:Asha');
    expect(translations.translate).toHaveBeenCalledWith('welcome.message', { name: 'Asha' });
  });
});
