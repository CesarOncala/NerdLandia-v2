import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { authResponse } from '../../../testing/fixtures';
import { NotificationService } from '../notify/notification.service';
import { AuthSessionService } from './auth-session.service';
import { AuthStore } from './auth.store';

describe('AuthSessionService', () => {
  let notifications: { info: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    localStorage.clear();
    notifications = { info: vi.fn() };
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: NotificationService, useValue: notifications }],
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => vi.useRealTimers());

  it('logs out and goes home', () => {
    const store = TestBed.inject(AuthStore);
    store.signIn(authResponse());
    TestBed.inject(AuthSessionService).logout();
    expect(store.isAuthenticated()).toBe(false);
    expect(router.navigateByUrl).toHaveBeenCalledWith('/');
    expect(notifications.info).toHaveBeenCalled();
  });

  it('redirects to login keeping the current url when the session is lost', () => {
    vi.spyOn(router, 'url', 'get').mockReturnValue('/listas/abc');
    TestBed.inject(AuthStore).signIn(authResponse());
    TestBed.inject(AuthSessionService).sessionLost();
    expect(router.navigate).toHaveBeenCalledWith(['/entrar'], {
      queryParams: { voltar: '/listas/abc' },
    });
  });

  it('reacts to local expiry once initialized', () => {
    vi.useFakeTimers();
    const session = TestBed.inject(AuthSessionService);
    session.init();
    session.init();
    TestBed.inject(AuthStore).signIn(authResponse(30_000));
    vi.advanceTimersByTime(30_000);
    expect(router.navigate).toHaveBeenCalledTimes(1);
    expect(notifications.info).toHaveBeenCalledWith('Sua sessão expirou. Entre novamente.');
  });
});
