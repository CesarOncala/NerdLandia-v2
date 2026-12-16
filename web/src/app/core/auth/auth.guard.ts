import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from './auth.store';

/** Private routes: anonymous users go to the login page and come back afterwards. */
export const authGuard: CanActivateFn = (_route, state) => {
  const store = inject(AuthStore);
  if (store.validToken()) return true;
  return inject(Router).createUrlTree(['/entrar'], { queryParams: { voltar: state.url } });
};

/** Login/register pages: signed-in users are sent home. */
export const guestGuard: CanActivateFn = () => {
  const store = inject(AuthStore);
  return store.validToken() ? inject(Router).createUrlTree(['/']) : true;
};
