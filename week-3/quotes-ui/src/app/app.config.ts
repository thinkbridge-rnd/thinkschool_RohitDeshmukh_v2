import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';

import { routes } from './app.routes';
import { apiInterceptors } from './http/api-interceptors';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // Zoneless: no zone.js. Angular re-renders when a signal read by a template changes (or an event/async pipe
    // marks the view dirty), instead of re-checking everything after every setTimeout/XHR/click.
    provideZonelessChangeDetection(),
    provideHttpClient(withFetch(), withInterceptors(apiInterceptors)),
    provideRouter(routes, withComponentInputBinding()), // query params arrive as component inputs
  ],
};
