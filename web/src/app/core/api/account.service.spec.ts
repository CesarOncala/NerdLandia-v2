import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { authResponse, user } from '../../../testing/fixtures';
import { SILENT_ERRORS } from '../http/http-context';
import { AccountService } from './account.service';

describe('AccountService', () => {
  let service: AccountService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AccountService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('logs in and registers without global error toasts', () => {
    service.login({ email: 'a@b.com', password: 'x' }).subscribe();
    const login = http.expectOne({ method: 'POST', url: '/api/auth/login' });
    expect(login.request.context.get(SILENT_ERRORS)).toBe(true);
    login.flush(authResponse());

    service.register({ displayName: 'Ana', email: 'a@b.com', password: 'abc12345' }).subscribe();
    const register = http.expectOne({ method: 'POST', url: '/api/auth/register' });
    expect(register.request.body).toEqual({
      displayName: 'Ana',
      email: 'a@b.com',
      password: 'abc12345',
    });
    register.flush(authResponse());
  });

  it('reads and updates the profile and stats', () => {
    service.me().subscribe();
    http.expectOne({ method: 'GET', url: '/api/me' }).flush(user);
    service.updateMe({ displayName: 'Ana', avatarUrl: null }).subscribe();
    http.expectOne({ method: 'PUT', url: '/api/me' }).flush(user);
    service.stats().subscribe();
    http.expectOne({ method: 'GET', url: '/api/me/stats' }).flush({});
  });
});
