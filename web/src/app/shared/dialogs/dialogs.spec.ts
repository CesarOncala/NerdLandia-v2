import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of, throwError } from 'rxjs';
import { listSummary } from '../../../testing/fixtures';
import { ListsService } from '../../core/api/lists.service';
import { ConfirmDialog, openConfirm } from './confirm-dialog';
import { ListFormDialog } from './list-form-dialog';

describe('dialogs', () => {
  it('ConfirmDialog shows the message and confirm label', async () => {
    await render(ConfirmDialog, {
      providers: [
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            title: 'Excluir?',
            message: 'Sem volta.',
            confirmLabel: 'Excluir',
            danger: true,
          },
        },
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
      ],
    });
    expect(screen.getByRole('heading', { name: 'Excluir?' })).toBeTruthy();
    expect(screen.getByText('Sem volta.')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Excluir' }).classList.contains('danger')).toBe(true);
  });

  it('openConfirm opens the dialog and returns afterClosed', () => {
    const afterClosed = of(true);
    const dialog = {
      open: vi.fn(() => ({ afterClosed: () => afterClosed })),
    } as unknown as MatDialog;
    expect(openConfirm(dialog, { title: 't', message: 'm' })).toBe(afterClosed);
    expect(dialog.open).toHaveBeenCalledWith(
      ConfirmDialog,
      expect.objectContaining({ data: { title: 't', message: 'm' } }),
    );
  });

  describe('ListFormDialog', () => {
    async function setup(data: unknown, lists: Partial<ListsService>) {
      const close = vi.fn();
      await render(ListFormDialog, {
        providers: [
          { provide: MAT_DIALOG_DATA, useValue: data },
          { provide: MatDialogRef, useValue: { close } },
          { provide: ListsService, useValue: lists },
        ],
      });
      return { close, user: userEvent.setup() };
    }

    it('validates the name and creates a list', async () => {
      const saved = listSummary({ id: 'n', name: 'Animes', kind: 'custom' });
      const create = vi.fn(() => of(saved));
      const { close, user } = await setup(null, { create });
      expect(screen.getByRole('heading', { name: 'Nova lista' })).toBeTruthy();
      await user.click(screen.getByRole('button', { name: 'Criar lista' }));
      expect(create).not.toHaveBeenCalled();
      expect(screen.getByText('Dê um nome para a lista.')).toBeTruthy();

      await user.type(screen.getByLabelText('Nome'), '  Animes  ');
      await user.click(screen.getByRole('button', { name: 'Criar lista' }));
      expect(create).toHaveBeenCalledWith({ name: 'Animes', description: null });
      expect(close).toHaveBeenCalledWith(saved);
    });

    it('renames an existing list and shows a 409 inline', async () => {
      const update = vi.fn(() =>
        throwError(
          () =>
            new HttpErrorResponse({
              status: 409,
              error: {
                detail: 'Você já tem uma lista com esse nome.',
                errors: { name: ['Você já tem uma lista com esse nome.'] },
              },
            }),
        ),
      );
      const { close, user } = await setup(
        { list: { id: 'l1', name: 'Fila', description: 'x' } },
        { update },
      );
      expect(screen.getByRole('heading', { name: 'Editar lista' })).toBeTruthy();
      expect((screen.getByLabelText('Nome') as HTMLInputElement).value).toBe('Fila');
      await user.click(screen.getByRole('button', { name: 'Salvar' }));
      expect(update).toHaveBeenCalledWith('l1', { name: 'Fila', description: 'x' });
      expect(close).not.toHaveBeenCalled();
      expect(await screen.findByText('Você já tem uma lista com esse nome.')).toBeTruthy();
    });

    it('shows a generic error when the API fails without field errors', async () => {
      const create = vi.fn(() => throwError(() => new HttpErrorResponse({ status: 500 })));
      const { user } = await setup(null, { create });
      await user.type(screen.getByLabelText('Nome'), 'X');
      await user.click(screen.getByRole('button', { name: 'Criar lista' }));
      expect((await screen.findByRole('alert')).textContent).toContain('Algo deu errado');
      expect(TestBed.inject(ListsService)).toBeTruthy();
    });
  });
});
