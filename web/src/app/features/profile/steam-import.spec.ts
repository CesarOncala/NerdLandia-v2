import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { Subject, of, throwError } from 'rxjs';
import { SteamService } from '../../core/api/steam.service';
import type { SteamImportResult } from '../../core/models/api.models';
import { LAST_STEAM_PROFILE_KEY, SteamImport, describeImportError } from './steam-import';

const result: SteamImportResult = {
  listId: 'steam-list',
  steamId: '76561198000000001',
  totalGames: 12,
  imported: 9,
  updated: 0,
  unmatched: 3,
};

const httpError = (status: number, body: object = {}) =>
  new HttpErrorResponse({ status, error: { status, ...body } });

describe('SteamImport', () => {
  beforeEach(() => localStorage.clear());

  async function setup(importLibrary: ReturnType<typeof vi.fn>) {
    const imported = vi.fn();
    const view = await render(SteamImport, {
      providers: [provideRouter([]), { provide: SteamService, useValue: { importLibrary } }],
      on: { imported },
    });
    const user = userEvent.setup();
    const input = screen.getByLabelText(/Perfil da Steam/);
    const submit = () => user.click(screen.getByRole('button', { name: /Importar/ }));
    return { ...view, user, input, submit, imported };
  }

  it('explains what to type and requires a value', async () => {
    const importLibrary = vi.fn();
    const { submit } = await setup(importLibrary);
    expect(screen.getByText(/precisam estar públicos/)).toBeTruthy();
    await submit();
    expect(importLibrary).not.toHaveBeenCalled();
    expect(screen.getByText('Informe seu perfil da Steam.')).toBeTruthy();
  });

  it('shows a loading state, then the summary with a link to the list', async () => {
    const response = new Subject<SteamImportResult>();
    const importLibrary = vi.fn(() => response);
    const { user, input, submit, imported, fixture } = await setup(importLibrary);
    await user.type(input, '  https://steamcommunity.com/id/nerd  ');
    await submit();
    expect(importLibrary).toHaveBeenCalledWith('https://steamcommunity.com/id/nerd');
    const busy = screen.getByRole('button', { name: 'Importando…' }) as HTMLButtonElement;
    expect(busy.disabled).toBe(true);

    response.next(result);
    response.complete();
    await fixture.whenStable();
    const status = screen.getByRole('status');
    expect(status.textContent).toContain('Biblioteca importada');
    expect(status.textContent?.replace(/\s+/g, ' ')).toContain('9 novos');
    expect(status.textContent?.replace(/\s+/g, ' ')).toContain('3 sem correspondência');
    expect(status.textContent).toContain('76561198000000001');
    expect(screen.getByRole('link', { name: /Abrir Biblioteca Steam/ }).getAttribute('href')).toBe(
      '/listas/steam-list',
    );
    expect(imported).toHaveBeenCalledWith(result);
    expect(localStorage.getItem(LAST_STEAM_PROFILE_KEY)).toBe('76561198000000001');
    expect((input as HTMLInputElement).value).toBe('76561198000000001');
  });

  it('prefills the last imported account', async () => {
    localStorage.setItem(LAST_STEAM_PROFILE_KEY, '76561198000000001');
    const importLibrary = vi.fn(() => of(result));
    const { input } = await setup(importLibrary);
    expect((input as HTMLInputElement).value).toBe('76561198000000001');
  });

  it('puts 400 and 404 errors on the field', async () => {
    const importLibrary = vi
      .fn()
      .mockReturnValueOnce(
        throwError(() => httpError(400, { errors: { Profile: ['Perfil inválido.'] } })),
      )
      .mockReturnValueOnce(throwError(() => httpError(404)));
    const { user, input, submit } = await setup(importLibrary);
    await user.type(input, 'x y');
    await submit();
    expect(screen.getByText('Perfil inválido.')).toBeTruthy();

    await user.clear(input);
    await user.type(input, 'ninguem');
    await submit();
    expect(screen.getByText(/Não encontramos esse perfil na Steam/)).toBeTruthy();
  });

  it('explains how to make a private profile public', async () => {
    const importLibrary = vi.fn(() =>
      throwError(() => httpError(409, { code: 'steam_profile_private' })),
    );
    const { user, input, submit } = await setup(importLibrary);
    await user.type(input, 'privado');
    await submit();
    const alert = screen.getByRole('alert');
    expect(alert.textContent).toContain('Seu perfil da Steam está privado');
    expect(alert.textContent).toContain('Detalhes dos jogos');
  });

  it('says when the server has no Steam key', async () => {
    const importLibrary = vi.fn(() =>
      throwError(() => httpError(503, { code: 'steam_not_configured' })),
    );
    const { user, input, submit } = await setup(importLibrary);
    await user.type(input, 'nerd');
    await submit();
    expect(screen.getByRole('alert').textContent).toContain(
      'Importação da Steam indisponível neste servidor.',
    );
  });
});

describe('describeImportError', () => {
  it('classifies the contract errors', () => {
    expect(describeImportError(httpError(409, { code: 'steam_profile_private' }))).toEqual({
      kind: 'private',
    });
    expect(describeImportError(httpError(503))).toEqual({ kind: 'unavailable' });
    expect(describeImportError(httpError(400))).toBeNull();
    expect(describeImportError(httpError(404))).toBeNull();
    expect(describeImportError(httpError(409, { detail: 'Outro conflito.' }))).toEqual({
      kind: 'other',
      message: 'Outro conflito.',
    });
    expect(describeImportError(new Error('offline'))).toEqual({
      kind: 'other',
      message: expect.stringContaining('conexão'),
    });
  });
});
