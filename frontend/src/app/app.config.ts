import { ApplicationConfig, ErrorHandler, provideZoneChangeDetection, provideBrowserGlobalErrorListeners } from '@angular/core';
import {
  provideRouter,
  withViewTransitions,
  withComponentInputBinding,
} from '@angular/router';
import { provideHttpClient, withInterceptors, withFetch } from '@angular/common/http';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { languageInterceptor } from './core/http/language.interceptor';
import { refreshInterceptor } from './core/http/refresh.interceptor';
import { textRepairInterceptor } from './core/http/text-repair.interceptor';
import { headerOperationNotificationInterceptor } from './core/http/header-operation-notification.interceptor';
import { AppErrorHandler } from './core/error-handler';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes, withViewTransitions(), withComponentInputBinding()),
    provideHttpClient(
      withFetch(),
      withInterceptors([
        languageInterceptor,
        authInterceptor,
        headerOperationNotificationInterceptor,
        refreshInterceptor,
        textRepairInterceptor,
      ])
    ),
    provideAnimationsAsync(),
    { provide: ErrorHandler, useClass: AppErrorHandler },
  ],
};
