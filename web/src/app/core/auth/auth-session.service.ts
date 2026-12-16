import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { NotificationService } from '../notify/notification.service';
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
    const current = this.router.url;
    const voltar = current.startsWith('/entrar') ? undefined : current;
    void this.router.navigate(['/entrar'], { queryParams: voltar ? { voltar } : {} });
  }
}
