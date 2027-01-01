import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';

import { AuthService } from '../auth.service';

/** Adds the access token to calls to our own API. If it has expired, gets a new one and sends the call again. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);

  // Only our own API, which is always a relative /api/ address. A token sent to another site is a leaked token.
  // Login, refresh and logout need no token, and a 401 from them must not start another refresh.
  if (!auth.token() || !request.url.startsWith('/api/') || request.url.startsWith('/api/auth/')) return next(request);

  // Reads the token each time, so the second try carries the new one.
  const send = () => next(request.clone({ setHeaders: { Authorization: `Bearer ${auth.token()}` } }));

  return send().pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status !== 401) return throwError(() => error);
      return auth.refresh().pipe(
        // No new token: hand back the first 401, so the page asks the user to log in again.
        catchError(() => throwError(() => error)),
        switchMap(send),
      );
    }),
  );
};
