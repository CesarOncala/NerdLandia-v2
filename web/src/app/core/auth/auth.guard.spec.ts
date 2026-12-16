import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { authResponse } from '../../../testing/fixtures';
import { authGuard, guestGuard } from './auth.guard';
import { AuthStore } from './auth.store';

describe('auth guards', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
  });

  const run = (guard: typeof authGuard, url = '/listas') =>
    TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );

  it('sends anonymous users to login with the return url', () => {
    const result = run(authGuard) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(result)).toBe('/entrar?voltar=%2Flistas');
  });

  it('lets signed-in users through private routes', () => {
    TestBed.inject(AuthStore).signIn(authResponse());
    expect(run(authGuard)).toBe(true);
  });

  it('keeps signed-in users away from login/register', () => {
    expect(run(guestGuard)).toBe(true);
    TestBed.inject(AuthStore).signIn(authResponse());
    expect(TestBed.inject(Router).serializeUrl(run(guestGuard) as UrlTree)).toBe('/');
  });
});
