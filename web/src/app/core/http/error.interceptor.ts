import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthSessionService } from '../auth/auth-session.service';
import { NotificationService } from '../notify/notification.service';
import { SILENT_ERRORS } from './http-context';
import { problemMessage } from './problem-details';

/**
 * Central HTTP error handling:
 * - 401 on an authenticated request: the session is gone, so log out and go to login;
 * - anything else: show the ProblemDetails message in a snackbar, unless the caller
 *   asked to handle that status itself (see `silentErrors`).
 * The error is always re-thrown so callers can still react.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notifications = inject(NotificationService);
  const session = inject(AuthSessionService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const silent = req.context.get(SILENT_ERRORS);
        const isSilent =
          silent === true || (Array.isArray(silent) && silent.includes(error.status));
        if (error.status === 401 && req.headers.has('Authorization')) {
          session.sessionLost();
        } else if (!isSilent) {
          notifications.error(problemMessage(error));
        }
      }
      return throwError(() => error);
    }),
  );
};
