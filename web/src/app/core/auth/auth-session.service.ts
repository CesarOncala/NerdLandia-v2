import { Injectable, inject } from '@angular/core';
import { ActivatedRouteSnapshot, Router } from '@angular/router';
import { NotificationService } from '../notify/notification.service';
import { authGuard } from './auth.guard';
import { AuthStore } from './auth.store';

/** Glue between the session store and the UI: logout, expiry and redirects. */
@Injectable({ providedIn: 'root' })
export class AuthSessionService {
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private initialized = false;

  init(): void {
    if (this.initialized) return;
    this.initialized = true;
    this.store.onExpired(() => this.redirectToLogin('Sua sessão expirou. Entre novamente.'));
  }

  logout(): void {
    this.store.signOut();
    this.notifications.info('Você saiu da sua conta.');
    void this.router.navigateByUrl('/');
  }

  /** Called when the API rejects the token (401) or it expires locally. */
  sessionLost(): void {
    this.store.signOut();
    this.redirectToLogin('Sua sessão expirou. Entre novamente.');
  }

  private redirectToLogin(message: string): void {
    this.notifications.info(message);
    // Public pages (home, search, details) keep working anonymously: only leave private ones.
    if (!this.onPrivateRoute()) return;
    const current = this.router.url;
    const voltar = current.startsWith('/entrar') ? undefined : current;
    void this.router.navigate(['/entrar'], { queryParams: voltar ? { voltar } : {} });
  }

  /** True when any route in the active branch is protected by authGuard. */
  private onPrivateRoute(): boolean {
    let route: ActivatedRouteSnapshot | null = this.router.routerState.snapshot.root;
    while (route) {
      if (route.routeConfig?.canActivate?.includes(authGuard)) return true;
      route = route.firstChild;
    }
    return false;
  }
}
