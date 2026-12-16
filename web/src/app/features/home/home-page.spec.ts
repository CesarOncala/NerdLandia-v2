import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { of } from 'rxjs';
import { catalogItem } from '../../../testing/fixtures';
import { CatalogService } from '../../core/api/catalog.service';
import { HomePage, pickHero } from './home-page';

const items = [
  catalogItem({ id: 'movie:1', sourceId: 1, title: 'Filme A' }),
  catalogItem({ id: 'tv:2', sourceId: 2, type: 'tv', title: 'Série B' }),
  catalogItem({ id: 'game:3', sourceId: 3, type: 'game', title: 'Jogo C', backdropUrl: null }),
];

describe('HomePage', () => {
  it('picks hero slides that have a banner', () => {
    expect(pickHero(items).map((i) => i.id)).toEqual(['movie:1', 'tv:2']);
    expect(pickHero(items, 1).length).toBe(1);
  });

  it('renders the hero and one rail per type from a single request', async () => {
    const user = userEvent.setup();
    const trending = vi.fn(() => of(items));
    const { fixture, container } = await render(HomePage, {
      providers: [
        provideRouter([]),
        { provide: CatalogService, useValue: { trending, membership: vi.fn() } },
      ],
    });
    await fixture.whenStable();
    expect(trending).toHaveBeenCalledTimes(1);
    expect(screen.getByRole('region', { name: 'Destaques da semana' })).toBeTruthy();
    expect(screen.getByRole('heading', { name: 'Filme A', level: 2 })).toBeTruthy();
    expect(screen.getByRole('region', { name: 'Jogos em alta' })).toBeTruthy();

    const slide2 = container.querySelectorAll('.slide')[1] as HTMLElement;
    expect(slide2.getAttribute('aria-label')).toBe('2 de 2: Série B');
    expect(slide2.getAttribute('aria-hidden')).toBe('true');
    await user.click(screen.getByRole('button', { name: 'Próximo destaque' }));
    expect(slide2.getAttribute('aria-hidden')).toBe('false');
    await user.click(screen.getByRole('button', { name: 'Pausar rotação automática' }));
    expect(screen.getByRole('button', { name: 'Retomar rotação automática' })).toBeTruthy();
    await user.click(screen.getByRole('button', { name: /Ir para o destaque 1/ }));
    await user.click(screen.getByRole('button', { name: 'Destaque anterior' }));
    expect(slide2.getAttribute('aria-hidden')).toBe('false');
  });
});
