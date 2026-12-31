import { HttpErrorResponse } from '@angular/common/http';

export type ErrorKind = 'validation' | 'unauthorized' | 'forbidden' | 'notFound' | 'conflict' | 'network' | 'server' | 'other';

/** The one error type the app sees. `message` is safe to show to a person. */
export class AppError extends Error {
  constructor(
    readonly kind: ErrorKind,
    readonly status: number,
    message: string,
    /** From ValidationProblemDetails, with lower-cased names: { "Author": ["..."] } becomes { author: "..." }. */
    readonly fieldErrors: Readonly<Record<string, string>> = {},
  ) {
    super(message);
    this.name = 'AppError';
  }
}

export function toAppError(error: HttpErrorResponse): AppError {
  const { status } = error;
  const body: unknown = error.error;

  if (status === 0) return new AppError('network', status, 'Cannot reach the API. Check that it is running.');
  if (status === 400) {
    return new AppError('validation', status, 'Some of what you sent is not valid. Check the fields.', fieldErrors(body));
  }
  // The login endpoint explains itself in the ProblemDetails title; a missing token answers with an empty body.
  if (status === 401) return new AppError('unauthorized', status, text(body, 'title') ?? 'Please log in.');
  if (status === 403) return new AppError('forbidden', status, 'Your account is not allowed to do this.');
  if (status === 404) return new AppError('notFound', status, 'That was not found. It may have been deleted.');
  // The API says exactly what is wrong here: already in the collection, or the collection is full.
  if (status === 409) return new AppError('conflict', status, text(body, 'detail') ?? 'Someone else changed this. Reload and try again.');
  if (status >= 500) return new AppError('server', status, `The server had a problem (HTTP ${status}). Try again in a moment.`);
  return new AppError('other', status, `The request failed (HTTP ${status}).`);
}

/** One text field of a ProblemDetails body, if it is there. */
function text(body: unknown, field: 'title' | 'detail'): string | null {
  const value = (body as Record<string, unknown> | null)?.[field];
  return typeof value === 'string' ? value : null;
}

function fieldErrors(body: unknown): Readonly<Record<string, string>> {
  if (typeof body !== 'object' || body === null || !('errors' in body)) return {};
  const errors: unknown = body.errors;
  if (typeof errors !== 'object' || errors === null) return {};

  return Object.fromEntries(
    Object.entries(errors).map(([field, messages]) => [
      field.toLowerCase(),
      Array.isArray(messages) ? messages.join(' ') : String(messages),
    ]),
  );
}
