import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { environment } from '../../../environments/environment';
import { AccountService } from '../../core/api/account.service';
import { AuthStore } from '../../core/auth/auth.store';
import { errorStatus, problemMessage } from '../../core/http/problem-details';
import { NotificationService } from '../../core/notify/notification.service';
import { BrandLogo } from '../../shared/components/brand-logo/brand-logo';
import { safeRedirect } from './auth-validators';

@Component({
  selector: 'nl-login-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    BrandLogo,
  ],
  templateUrl: './login-page.html',
  styleUrl: './auth-card.scss',
})
export class LoginPage {
  /** Where to go after signing in (`?voltar=/listas`). */
  readonly voltar = input<string | undefined>();

  private readonly account = inject(AccountService);
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  protected readonly isMock = environment.useMock;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly showPassword = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  protected fillDemo(): void {
    this.form.setValue({ email: 'demo@nerdlandia.dev', password: 'nerd1234' });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    const { email, password } = this.form.getRawValue();
    this.account.login({ email: email.trim(), password }).subscribe({
      next: (response) => {
        this.store.signIn(response);
        this.notifications.success(`Bem-vindo de volta, ${response.user.displayName}!`);
        void this.router.navigateByUrl(safeRedirect(this.voltar()));
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.error.set(
          errorStatus(error) === 401 ? 'E-mail ou senha incorretos.' : problemMessage(error),
        );
      },
    });
  }
}
