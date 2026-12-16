import { HttpErrorResponse } from '@angular/common/http';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter } from '@angular/router';
import { render, screen, within } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of, throwError } from 'rxjs';
import { listDetails, listItem } from '../../../testing/fixtures';
import { ListsService } from '../../core/api/lists.service';
import type { ListItem } from '../../core/models/api.models';
import { NotificationService } from '../../core/notify/notification.service';
import { ListDetailPage, filterAndSort } from './list-detail-page';

const items: ListItem[] = [
  listItem({
    id: 'a',
    title: 'Zelda',
    type: 'game',
    catalogId: 'game:7346',
    status: 'inProgress',
    rating: 5,
    releaseYear: 2017,
    addedAt: '2026-12-01T00:00:00Z',
    updatedAt: '2026-12-10T00:00:00Z',
    progress: 40,
  }),
  listItem({
    id: 'b',
    title: 'Arcane',
    type: 'tv',
    catalogId: 'tv:94605',
    status: 'completed',
    rating: 4,
    releaseYear: 2021,
    addedAt: '2026-12-05T00:00:00Z',
    updatedAt: '2026-12-06T00:00:00Z',
  }),
  listItem({
    id: 'c',
    title: 'Duna',
    type: 'movie',
    catalogId: 'movie:693134',
    status: 'planned',
    rating: null,
    releaseYear: 2024,
    addedAt: '2026-12-03T00:00:00Z',
    updatedAt: '2026-12-03T00:00:00Z',
    review: 'Quero ver no cinema.',
  }),
];

describe('filterAndSort', () => {
  it('filters by status and type', () => {
    expect(filterAndSort(items, 'completed', 'all', 'added').map((i) => i.id)).toEqual(['b']);
    expect(filterAndSort(items, 'all', 'game', 'added').map((i) => i.id)).toEqual(['a']);
    expect(filterAndSort(items, 'planned', 'game', 'added')).toEqual([]);
  });

  it('sorts by every key without mutating the input', () => {
    const copy = [...items];
    expect(filterAndSort(items, 'all', 'all', 'added').map((i) => i.id)).toEqual(['b', 'c', 'a']);
    expect(filterAndSort(items, 'all', 'all', 'updated').map((i) => i.id)).toEqual(['a', 'b', 'c']);
    expect(filterAndSort(items, 'all', 'all', 'title').map((i) => i.title)).toEqual([
      'Arcane',
      'Duna',
      'Zelda',
    ]);
    expect(filterAndSort(items, 'all', 'all', 'year').map((i) => i.id)).toEqual(['c', 'b', 'a']);
    expect(filterAndSort(items, 'all', 'all', 'rating').map((i) => i.id)).toEqual(['a', 'b', 'c']);
    expect(items).toEqual(copy);
  });
});

describe('ListDetailPage', () => {
  let api: Record<string, ReturnType<typeof vi.fn>>;
  let notifications: { success: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    api = {
      get: vi.fn(() => of(listDetails(items, { name: 'Minha fila', description: 'Coisas boas' }))),
      updateItem: vi.fn((_l: string, id: string, body: Partial<ListItem>) =>
        of({ ...items.find((i) => i.id === id), ...body }),
      ),
      removeItem: vi.fn(() => of(undefined)),
      delete: vi.fn(() => of(undefined)),
    };
    notifications = { success: vi.fn() };
  });

  async function setup() {
    const result = await render(ListDetailPage, {
      inputs: { listId: 'l1' },
      providers: [
        provideRouter([]),
        { provide: ListsService, useValue: api },
        { provide: NotificationService, useValue: notifications },
      ],
    });
    await result.fixture.whenStable();
    return { ...result, user: userEvent.setup() };
  }

  const titles = () =>
    screen.getAllByRole('heading', { level: 2 }).map((h) => h.textContent?.trim());

  it('renders the list with its items', async () => {
    await setup();
    expect(api['get']).toHaveBeenCalledWith('l1');
    expect(screen.getByRole('heading', { level: 1 }).textContent).toContain('Minha fila');
    expect(screen.getByText('Coisas boas')).toBeTruthy();
    expect(titles()).toEqual(['Arcane', 'Duna', 'Zelda']);
    expect(screen.getByText(/Horas jogadas: 40/)).toBeTruthy();
    expect(screen.getByText('Quero ver no cinema.')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Excluir lista' })).toBeTruthy();
  });

  it('filters by status chips', async () => {
    const { user } = await setup();
    const group = screen.getByRole('group', { name: 'Filtrar por status' });
    await user.click(within(group).getByRole('button', { name: /Concluído/ }));
    expect(titles()).toEqual(['Arcane']);
    await user.click(within(group).getByRole('button', { name: /Abandonado/ }));
    expect(screen.getByRole('heading', { name: 'Nenhum item com esses filtros' })).toBeTruthy();
    await user.click(screen.getByRole('button', { name: 'Limpar filtros' }));
    expect(titles().length).toBe(3);
  });

  it('saves a rating inline (optimistic) and rolls back on error', async () => {
    const { user, fixture } = await setup();
    const arcaneGroup = screen.getByRole('group', { name: 'Sua nota para Arcane' });
    await user.click(within(arcaneGroup).getByRole('button', { name: '3 estrelas' }));
    expect(api['updateItem']).toHaveBeenCalledWith('l1', 'b', { rating: 3 });
    expect(notifications.success).toHaveBeenCalledWith('Nota 3 salva.');

    api['updateItem'].mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));
    const dunaGroup = screen.getByRole('group', { name: 'Sua nota para Duna' });
    await user.click(within(dunaGroup).getByRole('button', { name: '5 estrelas' }));
    await fixture.whenStable();
    expect(
      within(dunaGroup).getByRole('button', { name: '5 estrelas' }).getAttribute('aria-pressed'),
    ).toBe('false');
  });

  it('removes an item after confirmation', async () => {
    const { user, fixture } = await setup();
    const dialog = fixture.debugElement.injector.get(MatDialog);
    vi.spyOn(dialog, 'open').mockReturnValue({ afterClosed: () => of(true) } as never);
    await user.click(screen.getByRole('button', { name: 'Remover Duna da lista' }));
    expect(api['removeItem']).toHaveBeenCalledWith('l1', 'c');
    expect(titles()).toEqual(['Arcane', 'Zelda']);
  });

  it('edits progress and review through the dialog', async () => {
    const { user, fixture } = await setup();
    const dialog = fixture.debugElement.injector.get(MatDialog);
    vi.spyOn(dialog, 'open').mockReturnValue({
      afterClosed: () => of({ status: 'completed', rating: 5, review: 'Top', progress: 60 }),
    } as never);
    await user.click(screen.getByRole('button', { name: 'Editar detalhes de Zelda' }));
    expect(api['updateItem']).toHaveBeenCalledWith('l1', 'a', {
      status: 'completed',
      rating: 5,
      review: 'Top',
      progress: 60,
    });
    expect(notifications.success).toHaveBeenCalledWith('Alterações salvas.');
  });

  it('shows not found for 404', async () => {
    api['get'].mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    await setup();
    expect(screen.getByRole('heading', { name: 'Lista não encontrada' })).toBeTruthy();
  });

  it('shows an empty state and hides delete for Favoritos', async () => {
    api['get'].mockReturnValue(of(listDetails([], { kind: 'favorites', name: 'Favoritos' })));
    await setup();
    expect(screen.getByRole('heading', { name: 'Esta lista está vazia' })).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Excluir lista' })).toBeNull();
  });

  it('marks Steam lists with a badge and still lets them be deleted', async () => {
    api['get'].mockReturnValue(of(listDetails(items, { kind: 'steam', name: 'Biblioteca Steam' })));
    await setup();
    const heading = screen.getByRole('heading', { level: 1 });
    expect(heading.textContent).toContain('Biblioteca Steam');
    expect(within(heading).getByText('Steam')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Excluir lista' })).toBeTruthy();
  });
});
