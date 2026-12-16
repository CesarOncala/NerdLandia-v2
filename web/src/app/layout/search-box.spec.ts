import { Router, provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of } from 'rxjs';
import { CatalogService } from '../core/api/catalog.service';
import { SearchBox } from './search-box';

describe('SearchBox', () => {
  async function setup() {
    const search = vi.fn(() =>
      of({ items: [], page: 1, totalPages: 0, totalResults: 0, hasMore: false }),
    );
    const result = await render(SearchBox, {
      providers: [provideRouter([]), { provide: CatalogService, useValue: { search } }],
    });
    const router = result.fixture.debugElement.injector.get(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    return { ...result, navigate };
  }

  it('goes to the search page on Enter without a native form submit', async () => {
    const { navigate, container } = await setup();
    const submitted: Event[] = [];
    container.querySelector('form')?.addEventListener('submit', (e) => submitted.push(e));
    await userEvent.type(
      screen.getByRole('combobox', { name: 'Buscar no catálogo' }),
      ' zelda {Enter}',
    );
    expect(navigate).toHaveBeenCalledWith(['/buscar'], { queryParams: { q: 'zelda' } });
    expect(submitted).toHaveLength(1);
    expect(submitted[0].defaultPrevented).toBe(true);
  });

  it('ignores Enter with fewer than two characters', async () => {
    const { navigate } = await setup();
    await userEvent.type(screen.getByRole('combobox', { name: 'Buscar no catálogo' }), 'z{Enter}');
    expect(navigate).not.toHaveBeenCalled();
  });
});
