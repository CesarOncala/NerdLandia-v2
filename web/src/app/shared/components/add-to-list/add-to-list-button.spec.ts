import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of } from 'rxjs';
import { authResponse, catalogItem, listItem, listSummary } from '../../../../testing/fixtures';
import { CatalogService } from '../../../core/api/catalog.service';
import { ListsService } from '../../../core/api/lists.service';
import { AuthStore } from '../../../core/auth/auth.store';
import type { Membership } from '../../../core/models/api.models';
import { NotificationService } from '../../../core/notify/notification.service';
import { AddToListButton } from './add-to-list-button';

describe('AddToListButton', () => {
  let memberships: Membership[];
  let catalog: { membership: ReturnType<typeof vi.fn> };
  let lists: Record<string, ReturnType<typeof vi.fn>>;
  let notifications: { success: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    localStorage.clear();
    memberships = [{ listId: 'fav', listName: 'Favoritos', itemId: 'i9', status: 'completed' }];
    catalog = { membership: vi.fn(() => of(memberships)) };
    lists = {
      getAll: vi.fn(() =>
        of([
          listSummary({ id: 'fav', name: 'Favoritos' }),
          listSummary({ id: 'fila', name: 'Fila', kind: 'custom' }),
        ]),
      ),
      addItem: vi.fn(() => of(listItem())),
      updateItem: vi.fn(() => of(listItem())),
      removeItem: vi.fn(() => of(undefined)),
    };
    notifications = { success: vi.fn() };
  });

  async function setup(signedIn = true) {
    const result = await render(AddToListButton, {
      inputs: { item: catalogItem() },
      providers: [
        provideRouter([]),
        { provide: CatalogService, useValue: catalog },
        { provide: ListsService, useValue: lists },
        { provide: NotificationService, useValue: notifications },
      ],
      configureTestBed: () => {
        if (signedIn) TestBed.inject(AuthStore).signIn(authResponse());
      },
    });
    await result.fixture.whenStable();
    return result;
  }

  it('asks anonymous users to sign in', async () => {
    await setup(false);
    const link = screen.getByRole('link', { name: /Adicionar à lista/ });
    expect(link.getAttribute('href')).toContain('/entrar');
    expect(catalog.membership).not.toHaveBeenCalled();
  });

  it('shows how many lists already contain the title', async () => {
    await setup();
    expect(catalog.membership).toHaveBeenCalledWith('movie', 155);
    expect(screen.getByRole('button', { name: /Em 1 lista/ })).toBeTruthy();
  });

  it('lists the user lists marking memberships, and adds with a status', async () => {
    const user = userEvent.setup();
    await setup();
    await user.click(screen.getByRole('button', { name: /Em 1 lista/ }));
    await waitFor(() => expect(screen.getByRole('menuitem', { name: /Fila/ })).toBeTruthy());
    expect(screen.getByRole('menuitem', { name: /Favoritos.*já está nesta lista/ })).toBeTruthy();

    await user.click(screen.getByRole('menuitem', { name: /Fila/ }));
    await user.click(await screen.findByRole('menuitem', { name: 'Assistindo' }));
    expect(lists['addItem']).toHaveBeenCalledWith('fila', {
      catalogId: 'movie:155',
      status: 'inProgress',
    });
    expect(notifications.success).toHaveBeenCalledWith(
      '"Batman: O Cavaleiro das Trevas" adicionado a Fila.',
    );
  });

  it('changes the status or removes when the title is already in the list', async () => {
    const user = userEvent.setup();
    await setup();
    await user.click(screen.getByRole('button', { name: /Em 1 lista/ }));
    await user.click(await screen.findByRole('menuitem', { name: /Favoritos/ }));
    await user.click(await screen.findByRole('menuitem', { name: 'Quero assistir' }));
    expect(lists['updateItem']).toHaveBeenCalledWith('fav', 'i9', { status: 'planned' });

    await user.click(screen.getByRole('button', { name: /Em 1 lista/ }));
    await user.click(await screen.findByRole('menuitem', { name: /Favoritos/ }));
    await user.click(await screen.findByRole('menuitem', { name: 'Remover de Favoritos' }));
    expect(lists['removeItem']).toHaveBeenCalledWith('fav', 'i9');
  });

  it('creates a new list and adds the title to it', async () => {
    const user = userEvent.setup();
    const { fixture } = await setup();
    const dialog = fixture.debugElement.injector.get(MatDialog);
    vi.spyOn(dialog, 'open').mockReturnValue({
      afterClosed: () => of(listSummary({ id: 'nova', name: 'Nova', kind: 'custom' })),
    } as never);
    await user.click(screen.getByRole('button', { name: /Em 1 lista/ }));
    await user.click(await screen.findByRole('menuitem', { name: /Nova lista/ }));
    expect(lists['addItem']).toHaveBeenCalledWith('nova', { catalogId: 'movie:155' });
    expect(notifications.success).toHaveBeenCalledWith(
      'Lista "Nova" criada com "Batman: O Cavaleiro das Trevas".',
    );
  });
});
