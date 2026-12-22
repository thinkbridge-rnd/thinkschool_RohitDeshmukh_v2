import { HttpErrorResponse } from '@angular/common/http';

/**
 * The "errors" of an ASP.NET ValidationProblemDetails, with lower-cased field names:
 * { "Author": ["..."] } becomes { author: "..." }. Empty when the body is not that shape.
 */
export function fieldErrors(error: HttpErrorResponse): Readonly<Record<string, string>> {
  const body: unknown = error.error;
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
