import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { catalogItem } from '../../../../testing/fixtures';
import { MediaRail } from './media-rail';

describe('MediaRail', () => {
  it('renders a labelled section with cards and a "see all" link', async () => {
    await render(MediaRail, {
      inputs: {
        heading: 'Filmes em alta',
        items: [catalogItem(), catalogItem({ id: 'movie:1', sourceId: 1, title: 'Outro' })],
        moreLink: '/buscar',
        moreQueryParams: { tipo: 'movie' },
      },
      providers: [provideRouter([])],
    });
    expect(screen.getByRole('region', { name: 'Filmes em alta' })).toBeTruthy();
    expect(screen.getAllByRole('listitem').length).toBe(2);
    expect(screen.getByRole('link', { name: 'Ver todos' }).getAttribute('href')).toBe(
      '/buscar?tipo=movie',
    );
    expect(screen.getByRole('button', { name: 'Rolar para a esquerda' })).toBeTruthy();
  });

  it('shows skeletons while loading and an empty message otherwise', async () => {
    const { container, rerender } = await render(MediaRail, {
      inputs: { heading: 'Jogos', loading: true },
      providers: [provideRouter([])],
    });
    expect(container.querySelectorAll('nl-skeleton').length).toBe(8);
    await rerender({
      inputs: { heading: 'Jogos', loading: false, items: [] },
      partialUpdate: true,
    });
    expect(screen.getByText('Nada por aqui no momento.')).toBeTruthy();
  });

  it('scrolls the track with the arrow buttons', async () => {
    const { container, fixture } = await render(MediaRail, {
      inputs: { heading: 'Séries', items: [catalogItem()] },
      providers: [provideRouter([])],
    });
    const track = container.querySelector('.track') as HTMLElement;
    track.scrollBy = vi.fn();
    screen.getByRole('button', { name: 'Rolar para a direita' }).click();
    expect(track.scrollBy).toHaveBeenCalledWith(expect.objectContaining({ behavior: 'smooth' }));
    track.dispatchEvent(new Event('scroll'));
    await fixture.whenStable();
    expect(
      (screen.getByRole('button', { name: 'Rolar para a esquerda' }) as HTMLButtonElement).disabled,
    ).toBe(true);
  });
});
