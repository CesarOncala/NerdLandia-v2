import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { AccountService } from '../../core/api/account.service';
import { AuthStore } from '../../core/auth/auth.store';
import { applyProblemToForm, errorStatus, problemMessage } from '../../core/http/problem-details';
import { NotificationService } from '../../core/notify/notification.service';
import { BrandLogo } from '../../shared/components/brand-logo/brand-logo';
import { passwordRule, passwordsMatch, safeRedirect } from './auth-validators';

@Component({
  selector: 'nl-register-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    BrandLogo,
  ],
  templateUrl: './register-page.html',
  styleUrl: './auth-card.scss',
})
export class RegisterPage {
  readonly voltar = input<string | undefined>();

  private readonly account = inject(AccountService);
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly showPassword = signal(false);

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      displayName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(60)]],
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, passwordRule]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: passwordsMatch },
  );

  private readonly password = toSignal(this.form.controls.password.valueChanges, {
    initialValue: '',
  });
  protected readonly rules = computed(() => {
    const value = this.password();
    return [
      { label: '8+ caracteres', ok: value.length >= 8 },
      { label: 'uma letra', ok: /[A-Za-z]/.test(value) },
      { label: 'um número', ok: /\d/.test(value) },
    ];
  });

  protected submit(): void {
    const displayName = this.form.controls.displayName.value.trim();
    this.form.controls.displayName.setValue(displayName);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    const { email, password } = this.form.getRawValue();
    this.account.register({ displayName, email: email.trim(), password }).subscribe({
      next: (response) => {
        this.store.signIn(response);
        this.notifications.success(`Conta criada! Sua lista "Favoritos" já está pronta.`);
        void this.router.navigateByUrl(safeRedirect(this.voltar()));
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        if (errorStatus(error) === 409) {
          this.form.controls.email.setErrors({ server: 'Já existe uma conta com este e-mail.' });
          this.form.controls.email.markAsTouched();
          return;
        }
        const unmatched = applyProblemToForm(this.form, error);
        if (unmatched.length || errorStatus(error) !== 400) this.error.set(problemMessage(error));
      },
    });
  }
}
