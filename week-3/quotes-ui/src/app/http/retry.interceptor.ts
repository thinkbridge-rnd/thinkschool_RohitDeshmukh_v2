import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { InjectionToken, inject } from '@angular/core';
import { retry, throwError, timer } from 'rxjs';

/** Failures that may pass by themselves. A 400, 401, 403 or 404 will answer the same way again. */
const TEMPORARY = new Set([0, 408, 500, 502, 503, 504]);

export const RETRIES = 2;

/** The first wait; the second is twice as long. A token, so tests can make it 0. */
export const RETRY_DELAY_MS = new InjectionToken<number>('RETRY_DELAY_MS', { providedIn: 'root', factory: () => 500 });

/** Retries GET only: reading twice is harmless, but sending a POST twice can create two quotes. */
export const retryInterceptor: HttpInterceptorFn = (request, next) => {
  if (request.method !== 'GET') return next(request);
  const firstDelay = inject(RETRY_DELAY_MS);

  return next(request).pipe(
    retry({
      count: RETRIES,
      delay: (error: unknown, attempt) =>
        error instanceof HttpErrorResponse && TEMPORARY.has(error.status)
          ? timer(firstDelay * 2 ** (attempt - 1))
          : throwError(() => error),
    }),
  );
};
