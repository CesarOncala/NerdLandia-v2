import { Router, provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of, throwError } from 'rxjs';
import { catalogItem } from '../../../testing/fixtures';
import { CatalogService } from '../../core/api/catalog.service';
import { SearchPage, normalizeType } from './search-page';

const page = (n: number, hasMore: boolean) => ({
  items: Array.from({ length: 2 }, (_, i) =>
    catalogItem({ id: `movie:${n}${i}`, sourceId: Number(`${n}${i}`), title: `Filme ${n}-${i}` }),
  ),
  page: n,
  hasMore,
});

describe('SearchPage', () => {
  async function setup(inputs: { q?: string; tipo?: string }, catalog: Partial<CatalogService>) {
    const result = await render(SearchPage, {
      inputs,
      providers: [provideRouter([]), { provide: CatalogService, useValue: catalog }],
    });
    await result.fixture.whenStable();
    return result;
  }

  it('normalizes the type filter', () => {
    expect(normalizeType('game')).toBe('game');
    expect(normalizeType('x')).toBe('all');
    expect(normalizeType(undefined)).toBe('all');
  });

  it('shows trending of the selected type when there is no query', async () => {
    const trending = vi.fn(() =>
      of([catalogItem({ type: 'tv', id: 'tv:1', sourceId: 1, title: 'Série X' })]),
    );
    await setup({ tipo: 'tv' }, { trending, search: vi.fn() });
    expect(trending).toHaveBeenCalledWith('tv');
    expect(screen.getByRole('heading', { name: 'Em alta agora' })).toBeTruthy();
    expect(screen.getByText('Série X')).toBeTruthy();
    expect(screen.getByRole('tab', { name: 'Séries' }).classList.contains('mdc-tab--active')).toBe(
      true,
    );
  });

  it('searches and loads more pages with "Carregar mais"', async () => {
    const user = userEvent.setup();
    const search = vi.fn((_q: string, _t?: string, n = 1) => of(page(n, n < 2)));
    const { fixture } = await setup(
      { q: 'dark', tipo: 'movie' },
      { search, trending: vi.fn(() => of([])) },
    );
    expect(search).toHaveBeenCalledWith('dark', 'movie', 1);
    expect(screen.getByRole('heading', { level: 1 }).textContent).toContain(
      'Resultados para “dark”',
    );
    expect(screen.getAllByRole('link', { name: /Filme 1-/ }).length).toBe(2);

    await user.click(screen.getByRole('button', { name: 'Carregar mais' }));
    await fixture.whenStable();
    expect(search).toHaveBeenLastCalledWith('dark', 'movie', 2);
    expect(screen.getAllByRole('link', { name: /Filme \d-/ }).length).toBe(4);
    expect(screen.getByText('Você chegou ao fim dos resultados.')).toBeTruthy();
  });

  it('shows an empty state with no results', async () => {
    await setup(
      { q: 'zzz' },
      { search: vi.fn(() => of({ items: [], page: 1, hasMore: false })), trending: vi.fn() },
    );
    expect(screen.getByRole('heading', { name: 'Nenhum resultado' })).toBeTruthy();
  });

  it('shows an error with retry', async () => {
    const user = userEvent.setup();
    const search = vi
      .fn()
      .mockReturnValueOnce(throwError(() => new Error('x')))
      .mockReturnValue(of(page(1, false)));
    const { fixture } = await setup({ q: 'dark' }, { search, trending: vi.fn() });
    expect(screen.getByRole('heading', { name: 'A busca falhou' })).toBeTruthy();
    await user.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    await fixture.whenStable();
    expect(screen.getAllByRole('link', { name: /Filme 1-/ }).length).toBe(2);
  });

  it('starts over when the query changes', async () => {
    const search = vi.fn((_q: string, _t?: string, n = 1) => of(page(n, true)));
    const { fixture, rerender } = await setup(
      { q: 'dark' },
      { search, trending: vi.fn(() => of([])) },
    );
    await rerender({ inputs: { q: 'light' }, partialUpdate: true });
    await fixture.whenStable();
    expect(search).toHaveBeenLastCalledWith('light', 'all', 1);
  });

  it('updates the URL after typing (debounced)', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    try {
      const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime });
      const { fixture } = await setup(
        {},
        { search: vi.fn(() => of(page(1, false))), trending: vi.fn(() => of([])) },
      );
      const router = fixture.debugElement.injector.get(Router);
      const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
      await user.type(
        screen.getByRole('searchbox', { name: 'Buscar por título ou gênero' }),
        'zelda',
      );
      vi.advanceTimersByTime(450);
      expect(navigate).toHaveBeenCalledWith(
        [],
        expect.objectContaining({ queryParams: { q: 'zelda' } }),
      );
    } finally {
      vi.useRealTimers();
    }
  });
});
