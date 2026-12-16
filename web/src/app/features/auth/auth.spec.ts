import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { Router, provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of, throwError } from 'rxjs';
import { authResponse } from '../../../testing/fixtures';
import { AccountService } from '../../core/api/account.service';
import { AuthStore } from '../../core/auth/auth.store';
import { NotificationService } from '../../core/notify/notification.service';
import { passwordRule, passwordsMatch, safeRedirect } from './auth-validators';
import { LoginPage } from './login-page';
import { RegisterPage } from './register-page';

describe('auth validators', () => {
  it('enforces the contract password rule', () => {
    const check = (value: string) => passwordRule(new FormControl(value));
    expect(check('')).toBeNull();
    expect(check('abc12345')).toBeNull();
    expect(check('abc1')).toEqual({ passwordLength: true });
    expect(check('abcdefgh')).toEqual({ passwordNumber: true });
    expect(check('12345678')).toEqual({ passwordLetter: true });
  });

  it('flags mismatching confirmation and clears it again', () => {
    const form = new FormGroup(
      { password: new FormControl('abc12345'), confirmPassword: new FormControl('x') },
      { validators: passwordsMatch },
    );
    expect(form.controls.confirmPassword.hasError('mismatch')).toBe(true);
    form.controls.confirmPassword.setValue('abc12345');
    expect(form.controls.confirmPassword.errors).toBeNull();
  });

  it('only allows safe relative redirects', () => {
    expect(safeRedirect('/listas/1')).toBe('/listas/1');
    expect(safeRedirect('https://evil.com')).toBe('/');
    expect(safeRedirect('//evil.com')).toBe('/');
    expect(safeRedirect('/\\evil.com')).toBe('/');
    expect(safeRedirect('/entrar')).toBe('/');
    expect(safeRedirect(undefined)).toBe('/');
  });
});

describe('LoginPage and RegisterPage', () => {
  let account: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(() => {
    localStorage.clear();
    account = { login: vi.fn(() => of(authResponse())), register: vi.fn(() => of(authResponse())) };
  });

  async function setup<T>(component: new (...args: never[]) => T, voltar?: string) {
    const result = await render(component as never, {
      inputs: voltar ? { voltar } : {},
      providers: [
        provideRouter([]),
        { provide: AccountService, useValue: account },
        { provide: NotificationService, useValue: { success: vi.fn(), info: vi.fn() } },
      ],
    });
    const router = result.fixture.debugElement.injector.get(Router);
    const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    return { ...result, navigate, user: userEvent.setup() };
  }

  it('validates and logs in, returning to the requested page', async () => {
    const { user, navigate, fixture } = await setup(LoginPage, '/listas');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));
    expect(screen.getByText('Informe seu e-mail.')).toBeTruthy();
    expect(account['login']).not.toHaveBeenCalled();

    await user.type(screen.getByLabelText(/E-mail/), 'ana@example.com');
    await user.type(screen.getByLabelText(/^Senha/), 'segredo1');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));
    expect(account['login']).toHaveBeenCalledWith({
      email: 'ana@example.com',
      password: 'segredo1',
    });
    expect(fixture.debugElement.injector.get(AuthStore).isAuthenticated()).toBe(true);
    expect(navigate).toHaveBeenCalledWith('/listas');
  });

  it('shows a friendly message for wrong credentials', async () => {
    account['login'].mockReturnValue(throwError(() => new HttpErrorResponse({ status: 401 })));
    const { user } = await setup(LoginPage);
    await user.type(screen.getByLabelText(/E-mail/), 'ana@example.com');
    await user.type(screen.getByLabelText(/^Senha/), 'errada12');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));
    expect((await screen.findByRole('alert')).textContent).toContain('E-mail ou senha incorretos.');
  });

  it('toggles password visibility', async () => {
    const { user } = await setup(LoginPage);
    const input = screen.getByLabelText(/^Senha/) as HTMLInputElement;
    expect(input.type).toBe('password');
    await user.click(screen.getByRole('button', { name: 'Mostrar senha' }));
    expect(input.type).toBe('text');
  });

  it('registers with validation that mirrors the contract', async () => {
    const { user, navigate } = await setup(RegisterPage);
    await user.type(screen.getByLabelText(/Nome de exibição/), 'A');
    await user.type(screen.getByLabelText(/E-mail/), 'ana@example.com');
    await user.type(screen.getByLabelText(/^Senha/), 'abcdefgh');
    await user.type(screen.getByLabelText(/Confirme a senha/), 'abcdefgx');
    await user.click(screen.getByRole('button', { name: 'Criar conta' }));
    expect(account['register']).not.toHaveBeenCalled();
    expect(screen.getByText('O nome deve ter pelo menos 2 caracteres.')).toBeTruthy();
    expect(screen.getByText('A senha precisa de 8 caracteres, com letras e números.')).toBeTruthy();
    expect(screen.getByText('As senhas não conferem.')).toBeTruthy();

    await user.type(screen.getByLabelText(/Nome de exibição/), 'na');
    await user.clear(screen.getByLabelText(/^Senha/));
    await user.type(screen.getByLabelText(/^Senha/), 'abc12345');
    await user.clear(screen.getByLabelText(/Confirme a senha/));
    await user.type(screen.getByLabelText(/Confirme a senha/), 'abc12345');
    await user.click(screen.getByRole('button', { name: 'Criar conta' }));
    expect(account['register']).toHaveBeenCalledWith({
      displayName: 'Ana',
      email: 'ana@example.com',
      password: 'abc12345',
    });
    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('marks the e-mail when it is already registered (409)', async () => {
    account['register'].mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409 })));
    const { user } = await setup(RegisterPage);
    await user.type(screen.getByLabelText(/Nome de exibição/), 'Ana');
    await user.type(screen.getByLabelText(/E-mail/), 'ana@example.com');
    await user.type(screen.getByLabelText(/^Senha/), 'abc12345');
    await user.type(screen.getByLabelText(/Confirme a senha/), 'abc12345');
    await user.click(screen.getByRole('button', { name: 'Criar conta' }));
    expect(await screen.findByText('Já existe uma conta com este e-mail.')).toBeTruthy();
  });
});
