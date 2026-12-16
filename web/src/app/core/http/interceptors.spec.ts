import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { authResponse } from '../../../testing/fixtures';
import { AuthSessionService } from '../auth/auth-session.service';
import { AuthStore } from '../auth/auth.store';
import { NotificationService } from '../notify/notification.service';
import { authInterceptor, isApiRequest } from './auth.interceptor';
import { errorInterceptor } from './error.interceptor';
import { silentErrors } from './http-context';

describe('HTTP interceptors', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let notifications: { error: ReturnType<typeof vi.fn> };
  let session: { sessionLost: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    localStorage.clear();
    notifications = { error: vi.fn() };
    session = { sessionLost: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
        provideHttpClientTesting(),
        { provide: NotificationService, useValue: notifications },
        { provide: AuthSessionService, useValue: session },
      ],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  describe('authInterceptor', () => {
    it('adds the bearer token to API calls when signed in', () => {
      TestBed.inject(AuthStore).signIn(authResponse());
      http.get('/api/lists').subscribe();
      expect(controller.expectOne('/api/lists').request.headers.get('Authorization')).toBe(
        'Bearer token-123',
      );
    });

    it('does not send the token to other hosts or when anonymous', () => {
      http.get('/api/lists').subscribe();
      expect(controller.expectOne('/api/lists').request.headers.has('Authorization')).toBe(false);

      TestBed.inject(AuthStore).signIn(authResponse());
      http.get('https://image.tmdb.org/t/p/w500/a.jpg').subscribe();
      expect(
        controller
          .expectOne('https://image.tmdb.org/t/p/w500/a.jpg')
          .request.headers.has('Authorization'),
      ).toBe(false);
    });

    it('matches only the API base path', () => {
      expect(isApiRequest('/api', '/api')).toBe(true);
      expect(isApiRequest('/api/me', '/api')).toBe(true);
      expect(isApiRequest('/apix', '/api')).toBe(false);
    });
  });

  describe('errorInterceptor', () => {
    it('shows the ProblemDetails message and re-throws', () => {
      let status = 0;
      http.get('/api/lists').subscribe({ error: (e: { status: number }) => (status = e.status) });
      controller
        .expectOne('/api/lists')
        .flush(
          { title: 'Conflito', detail: 'Nome repetido.' },
          { status: 409, statusText: 'Conflict' },
        );
      expect(notifications.error).toHaveBeenCalledWith('Nome repetido.');
      expect(status).toBe(409);
    });

    it('stays silent when the caller handles the error', () => {
      http.get('/api/x', { context: silentErrors([404]) }).subscribe({ error: () => undefined });
      controller.expectOne('/api/x').flush(null, { status: 404, statusText: 'Not Found' });
      http.get('/api/y', { context: silentErrors() }).subscribe({ error: () => undefined });
      controller.expectOne('/api/y').flush(null, { status: 500, statusText: 'Error' });
      expect(notifications.error).not.toHaveBeenCalled();

      http.get('/api/z', { context: silentErrors([404]) }).subscribe({ error: () => undefined });
      controller.expectOne('/api/z').flush(null, { status: 500, statusText: 'Error' });
      expect(notifications.error).toHaveBeenCalledTimes(1);
    });

    it('ends the session on 401 for authenticated requests', () => {
      TestBed.inject(AuthStore).signIn(authResponse());
      http.get('/api/lists').subscribe({ error: () => undefined });
      controller.expectOne('/api/lists').flush(null, { status: 401, statusText: 'Unauthorized' });
      expect(session.sessionLost).toHaveBeenCalled();
      expect(notifications.error).not.toHaveBeenCalled();
    });

    it('treats 401 without a token as a normal error', () => {
      http.get('/api/lists').subscribe({ error: () => undefined });
      controller.expectOne('/api/lists').flush(null, { status: 401, statusText: 'Unauthorized' });
      expect(session.sessionLost).not.toHaveBeenCalled();
      expect(notifications.error).toHaveBeenCalled();
    });
  });
});
