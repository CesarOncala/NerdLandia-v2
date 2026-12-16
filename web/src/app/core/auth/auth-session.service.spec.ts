import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { authResponse } from '../../../testing/fixtures';
import { NotificationService } from '../notify/notification.service';
import { AuthSessionService } from './auth-session.service';
import { authGuard } from './auth.guard';
import { AuthStore } from './auth.store';

@Component({ template: '' })
class BlankPage {}

describe('AuthSessionService', () => {
  let notifications: { info: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    localStorage.clear();
    notifications = { info: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: '', component: BlankPage },
          { path: 'listas/:listId', canActivate: [authGuard], component: BlankPage },
        ]),
        { provide: NotificationService, useValue: notifications },
      ],
    });
    router = TestBed.inject(Router);
  });

  afterEach(() => vi.useRealTimers());

  /** Navigates for real (so the guard sees the session), then spies on later navigation. */
  async function openAndSpy(url: string): Promise<void> {
    await router.navigateByUrl(url);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  }

  it('logs out and goes home', async () => {
    const store = TestBed.inject(AuthStore);
    store.signIn(authResponse());
    await openAndSpy('/');
    TestBed.inject(AuthSessionService).logout();
    expect(store.isAuthenticated()).toBe(false);
    expect(router.navigateByUrl).toHaveBeenCalledWith('/');
    expect(notifications.info).toHaveBeenCalled();
  });

  it('redirects to login keeping the current url when the session is lost on a private page', async () => {
    TestBed.inject(AuthStore).signIn(authResponse());
    await openAndSpy('/listas/abc');
    TestBed.inject(AuthSessionService).sessionLost();
    expect(router.navigate).toHaveBeenCalledWith(['/entrar'], {
      queryParams: { voltar: '/listas/abc' },
    });
  });

  it('stays on a public page when the session is lost, only signing out and notifying', async () => {
    const store = TestBed.inject(AuthStore);
    store.signIn(authResponse());
    await openAndSpy('/');
    TestBed.inject(AuthSessionService).sessionLost();
    expect(store.isAuthenticated()).toBe(false);
    expect(router.navigate).not.toHaveBeenCalled();
    expect(notifications.info).toHaveBeenCalledWith('Sua sessão expirou. Entre novamente.');
  });

  it('reacts to local expiry once initialized', async () => {
    TestBed.inject(AuthStore).signIn(authResponse(30_000));
    await openAndSpy('/listas/abc');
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
