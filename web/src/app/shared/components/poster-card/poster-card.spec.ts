import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { catalogItem } from '../../../../testing/fixtures';
import { IMAGE_PLACEHOLDERS } from '../../../core/util/image';
import { PosterCard } from './poster-card';

describe('PosterCard', () => {
  it('links to the details page with an accessible label', async () => {
    await render(PosterCard, {
      inputs: { item: catalogItem() },
      providers: [provideRouter([])],
    });
    const link = screen.getByRole('link', {
      name: 'Batman: O Cavaleiro das Trevas, Filme, 2008, nota 8,5',
    });
    expect(link.getAttribute('href')).toBe('/titulo/movie/155');
    expect(screen.getByText('Batman: O Cavaleiro das Trevas')).toBeTruthy();
    expect(screen.getByText('8,5')).toBeTruthy();
  });

  it('shows the placeholder when there is no poster and hides missing scores', async () => {
    const { container } = await render(PosterCard, {
      inputs: {
        item: catalogItem({
          posterUrl: null,
          rating: null,
          releaseYear: null,
          type: 'game',
          sourceId: 7,
        }),
      },
      providers: [provideRouter([])],
    });
    const img = container.querySelector('img') as HTMLImageElement;
    expect(img.getAttribute('src')).toBe(IMAGE_PLACEHOLDERS.poster);
    expect(container.querySelector('.score')).toBeNull();
    expect(screen.getByRole('link').getAttribute('href')).toBe('/titulo/game/7');
  });
});
