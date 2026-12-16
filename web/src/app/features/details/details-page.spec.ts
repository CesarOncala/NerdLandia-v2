import { HttpErrorResponse } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { render, screen, within } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { Observable, of, throwError } from 'rxjs';
import { catalogDetails } from '../../../testing/fixtures';
import { CatalogService } from '../../core/api/catalog.service';
import type { CatalogDetails } from '../../core/models/api.models';
import { DetailsPage } from './details-page';
import { youtubeEmbedUrl } from './trailer-player';

describe('DetailsPage', () => {
  async function setup(
    response: Observable<CatalogDetails>,
    params: { type: string; sourceId: string } = { type: 'movie', sourceId: '155' },
  ) {
    const details = vi.fn(() => response);
    const result = await render(DetailsPage, {
      inputs: params,
      providers: [
        provideRouter([]),
        { provide: CatalogService, useValue: { details, membership: vi.fn(() => of([])) } },
      ],
    });
    await result.fixture.whenStable();
    return { ...result, details };
  }

  it('renders banner, metadata, synopsis, companies, trailers, gallery and links', async () => {
    await setup(of(catalogDetails()));
    expect(
      screen.getByRole('heading', { level: 1, name: 'Batman: O Cavaleiro das Trevas' }),
    ).toBeTruthy();
    expect(screen.getByText('Bem-vindo a um mundo sem regras.')).toBeTruthy();
    expect(screen.getByText('2h 32min', { selector: '.meta span' })).toBeTruthy();
    expect(screen.getByText('Lançado', { selector: '.meta span' })).toBeTruthy();
    expect(screen.getByLabelText('Nota 8,5 de 10')).toBeTruthy();
    expect(
      within(screen.getByRole('list', { name: 'Gêneros' })).getAllByRole('listitem').length,
    ).toBe(2);
    expect(screen.getByText('Batman enfrenta o Coringa.')).toBeTruthy();
    expect(screen.queryByText('(em inglês)')).toBeNull();
    expect(screen.getByText('16 de julho de 2008')).toBeTruthy();
    expect(screen.getByRole('heading', { name: 'Produtora' })).toBeTruthy();
    expect(screen.getByText('Warner Bros. Pictures')).toBeTruthy();
    expect(screen.getByText('S', { selector: '.logo-initials' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Assistir: Trailer oficial' })).toBeTruthy();
    expect(screen.getByRole('tab', { name: 'Banners (2)' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /IMDb/ }).getAttribute('target')).toBe('_blank');
    expect(screen.getByRole('region', { name: 'Títulos semelhantes' })).toBeTruthy();
    expect(document.title).toBe('Batman: O Cavaleiro das Trevas · NerdLândia');
  });

  it('flags a synopsis shown in English when the translation failed', async () => {
    await setup(
      of(catalogDetails({ overview: 'Batman faces the Joker.', overviewLanguage: 'en' })),
    );
    expect(screen.getByRole('heading', { name: 'Sinopse (em inglês)' })).toBeTruthy();
    expect(screen.getByText('Batman faces the Joker.').getAttribute('lang')).toBe('en');
  });

  it('shows the Steam card and a sale chip for discounted games', async () => {
    const { container } = await setup(
      of(
        catalogDetails({
          type: 'game',
          source: 'igdb',
          steam: {
            appId: 292030,
            storeUrl: 'https://store.steampowered.com/app/292030/',
            isFree: false,
            price: { currency: 'BRL', initial: 129.99, final: 25.99, discountPercent: 80 },
            reviews: null,
            currentPlayers: null,
          },
        }),
      ),
      { type: 'game', sourceId: '1942' },
    );
    expect(container.querySelector('nl-steam-card')).toBeTruthy();
    const chip = container.querySelector('.steam-deal');
    expect(chip?.textContent?.replace(/\s+/g, ' ').trim()).toBe('-80% R$ 25,99 na Steam');
  });

  it('has no Steam card or sale chip without Steam data', async () => {
    const { container } = await setup(of(catalogDetails({ steam: null })));
    expect(container.querySelector('nl-steam-card')).toBeNull();
    expect(container.querySelector('.steam-deal')).toBeNull();
  });

  it('loads the YouTube iframe only after clicking the thumbnail', async () => {
    const user = userEvent.setup();
    const { container } = await setup(of(catalogDetails()));
    expect(container.querySelector('iframe')).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Assistir: Trailer oficial' }));
    const iframe = container.querySelector('iframe') as HTMLIFrameElement;
    expect(iframe.src).toBe(
      'https://www.youtube-nocookie.com/embed/EXeTwQWrcwY?autoplay=1&rel=0&modestbranding=1',
    );
  });

  it('shows series and game specific info', async () => {
    await setup(
      of(
        catalogDetails({
          type: 'game',
          source: 'igdb',
          runtimeMinutes: null,
          platforms: ['PC', 'PlayStation 5'],
          companies: [
            { name: 'CD Projekt RED', role: 'developer', logoUrl: null },
            { name: 'CD Projekt', role: 'publisher', logoUrl: null },
          ],
          images: { backdrops: [], posters: [], screenshots: ['https://x/s1.jpg'] },
        }),
      ),
    );
    expect(screen.getByRole('heading', { name: 'Desenvolvedora' })).toBeTruthy();
    expect(screen.getByRole('heading', { name: 'Publicadora' })).toBeTruthy();
    expect(screen.getByText('PlayStation 5')).toBeTruthy();
    expect(screen.getByRole('tab', { name: 'Capturas de tela (1)' })).toBeTruthy();
    expect(screen.getByText('IGDB')).toBeTruthy();
  });

  it('shows seasons for series', async () => {
    await setup(
      of(
        catalogDetails({
          type: 'tv',
          seasons: 8,
          episodes: 73,
          status: 'Ended',
          runtimeMinutes: 58,
        }),
      ),
    );
    expect(screen.getByText('8 temporadas', { selector: '.meta span' })).toBeTruthy();
    expect(screen.getByText('73')).toBeTruthy();
    expect(screen.getByText('Duração do episódio')).toBeTruthy();
  });

  it('shows a not-found state for 404 and for invalid params', async () => {
    await setup(throwError(() => new HttpErrorResponse({ status: 404 })));
    expect(screen.getByRole('heading', { name: 'Título não encontrado' })).toBeTruthy();
  });

  it('does not call the API for invalid params', async () => {
    const { details } = await setup(of(catalogDetails()), { type: 'book', sourceId: 'x' });
    expect(details).not.toHaveBeenCalled();
    expect(screen.getByRole('heading', { name: 'Título não encontrado' })).toBeTruthy();
  });

  it('offers a retry when a provider is down (503)', async () => {
    await setup(throwError(() => new HttpErrorResponse({ status: 503 })));
    expect(
      screen.getByRole('heading', { name: 'Não foi possível carregar este título' }),
    ).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Tentar novamente' })).toBeTruthy();
  });

  it('scrolls to the trailers section instead of navigating when "Ver trailer" is clicked', async () => {
    const scrollIntoView = vi.fn();
    Element.prototype.scrollIntoView = scrollIntoView;
    const { fixture } = await setup(of(catalogDetails()));
    const router = fixture.debugElement.injector.get(Router);
    const navigate = vi.spyOn(router, 'navigateByUrl');
    const button = screen.getByRole('button', { name: /Ver trailer/ });
    expect(button.getAttribute('href')).toBeNull();
    await userEvent.click(button);
    expect(scrollIntoView).toHaveBeenCalledTimes(1);
    expect(scrollIntoView.mock.contexts[0]).toBe(document.getElementById('trailers'));
    expect(navigate).not.toHaveBeenCalled();
  });

  it('validates YouTube keys before embedding', () => {
    expect(youtubeEmbedUrl('abc"><script')).toBeNull();
    expect(youtubeEmbedUrl('EXeTwQWrcwY')).toContain('youtube-nocookie.com/embed/EXeTwQWrcwY');
  });
});
