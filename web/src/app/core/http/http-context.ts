import { HttpContext, HttpContextToken } from '@angular/common/http';

/**
 * Tells the error interceptor not to show a snackbar for these statuses because the caller
 * renders the error itself. `true` silences every status.
 */
export const SILENT_ERRORS = new HttpContextToken<boolean | readonly number[]>(() => false);

export function silentErrors(statuses: boolean | readonly number[] = true): HttpContext {
  return new HttpContext().set(SILENT_ERRORS, statuses);
}
