import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { provideRouter, withComponentInputBinding, withNavigationErrorHandler, withViewTransitions } from '@angular/router';

import { routes } from './app.routes';
import { finishMicrosoftLogin } from './finish-microsoft-login';
import { apiInterceptors } from './http/api-interceptors';
import { NoticeService } from './notice.service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // Zoneless: no zone.js. Angular re-renders when a signal read by a template changes (or an event/async pipe
    // marks the view dirty), instead of re-checking everything after every setTimeout/XHR/click.
    provideZonelessChangeDetection(),
    provideHttpClient(withFetch(), withInterceptors(apiInterceptors)),
    provideAppInitializer(() => finishMicrosoftLogin()),
    provideRouter(
      routes,
      withComponentInputBinding(), // route and query params arrive as component inputs
      withViewTransitions({ skipInitialTransition: true }), // animate page changes, where the browser can
      // A lazy page that cannot be downloaded (offline, or a new deploy replaced the files) must not fail silently.
      withNavigationErrorHandler(() => inject(NoticeService).show('That page could not be loaded. Reload and try again.')),
    ),
  ],
};
