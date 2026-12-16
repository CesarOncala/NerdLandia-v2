import { BreakpointObserver } from '@angular/cdk/layout';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of } from 'rxjs';
import { authResponse } from '../../testing/fixtures';
import { CatalogService } from '../core/api/catalog.service';
import { AuthSessionService } from '../core/auth/auth-session.service';
import { AuthStore } from '../core/auth/auth.store';
import { Shell } from './shell';

describe('Shell', () => {
  beforeEach(() => localStorage.clear());

  const providers = (logout = vi.fn()) => [
    provideRouter([]),
    {
      provide: CatalogService,
      useValue: { search: vi.fn(() => of({ items: [], page: 1, hasMore: false })) },
    },
    { provide: AuthSessionService, useValue: { logout } },
    {
      provide: BreakpointObserver,
      useValue: { observe: () => of({ matches: false, breakpoints: {} }) },
    },
  ];

  it('shows navigation, search and the login links for visitors', async () => {
    await render(Shell, { providers: providers() });
    expect(screen.getByRole('link', { name: 'Pular para o conteúdo' })).toBeTruthy();
    expect(screen.getByRole('search')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Entrar' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /Jogos/ }).getAttribute('href')).toBe(
      '/buscar?tipo=game',
    );
    expect(screen.getByText('Desenvolvido por', { exact: false })).toBeTruthy();
  });

  it('opens the drawer and exposes the account menu when signed in', async () => {
    const logout = vi.fn();
    const user = userEvent.setup();
    const { container } = await render(Shell, {
      providers: providers(logout),
      configureTestBed: () => TestBed.inject(AuthStore).signIn(authResponse()),
    });
    const toggle = container.querySelector<HTMLButtonElement>(
      'button[aria-controls="menu-lateral"]',
    )!;
    await user.click(toggle);
    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    await user.click(
      container.querySelector<HTMLButtonElement>('button[aria-label="Fechar menu"]')!,
    );
    expect(toggle.getAttribute('aria-expanded')).toBe('false');

    await user.click(screen.getByRole('button', { name: 'Conta de Ana Nerd' }));
    await user.click(await screen.findByRole('menuitem', { name: /Sair/ }));
    expect(logout).toHaveBeenCalled();
  });
});
