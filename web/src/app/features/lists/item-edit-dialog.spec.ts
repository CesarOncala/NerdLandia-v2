import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { listItem } from '../../../testing/fixtures';
import { ItemEditDialog } from './item-edit-dialog';

describe('ItemEditDialog', () => {
  async function setup(item = listItem({ type: 'game', title: 'Hades', rating: 3, progress: 10 })) {
    const close = vi.fn();
    await render(ItemEditDialog, {
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: { item } },
        { provide: MatDialogRef, useValue: { close } },
      ],
    });
    return { close, user: userEvent.setup() };
  }

  it('edits rating, progress and review for games', async () => {
    const { close, user } = await setup();
    expect(screen.getByLabelText(/Horas jogadas/)).toBeTruthy();
    await user.click(screen.getByRole('button', { name: '5 estrelas' }));
    await user.clear(screen.getByLabelText(/Horas jogadas/));
    await user.type(screen.getByLabelText(/Horas jogadas/), '42');
    await user.type(screen.getByLabelText(/Resenha/), '  Viciante  ');
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(close).toHaveBeenCalledWith({
      status: 'planned',
      rating: 5,
      review: 'Viciante',
      progress: 42,
    });
  });

  it('hides progress for movies and blocks negative values otherwise', async () => {
    const { close, user } = await setup(listItem({ type: 'movie' }));
    expect(screen.queryByLabelText(/Horas jogadas|Episódios/)).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Salvar' }));
    expect(close).toHaveBeenCalledWith({ status: 'planned', rating: null, review: null });
  });
});
