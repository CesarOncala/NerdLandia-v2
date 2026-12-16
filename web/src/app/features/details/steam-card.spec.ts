import { render, screen } from '@testing-library/angular';
import type { SteamInfo } from '../../core/models/api.models';
import { SteamCard } from './steam-card';

const base: SteamInfo = {
  appId: 292030,
  storeUrl: 'https://store.steampowered.com/app/292030/',
  isFree: false,
  price: { currency: 'BRL', initial: 129.99, final: 25.99, discountPercent: 80 },
  reviews: { summary: 'Extremamente positivas', positivePercent: 96, total: 812_457 },
  currentPlayers: 12_480,
};

const text = (element: Element | null) => element?.textContent?.replace(/\s+/g, ' ').trim();

describe('SteamCard', () => {
  async function setup(steam: Partial<SteamInfo> = {}) {
    return render(SteamCard, { inputs: { steam: { ...base, ...steam } } });
  }

  it('shows a discounted price, reviews, players and the store link', async () => {
    const { container } = await setup();
    expect(screen.getByRole('heading', { name: 'Steam' })).toBeTruthy();
    expect(screen.getByText('-80%')).toBeTruthy();
    expect(text(container.querySelector('s'))).toBe('R$ 129,99');
    expect(text(container.querySelector('.final'))).toBe('R$ 25,99');
    expect(screen.getByText('Preço original:')).toBeTruthy();

    expect(screen.getByText('Extremamente positivas')).toBeTruthy();
    expect(container.querySelector('.reviews')?.getAttribute('data-tone')).toBe('positive');
    expect(
      screen.getByRole('meter', { name: 'Análises positivas' }).getAttribute('aria-valuenow'),
    ).toBe('96');
    expect(screen.getByText('96% de 812.457 análises positivas')).toBeTruthy();
    expect(text(container.querySelector('.players'))).toContain('12,5 mil jogando agora');

    const link = screen.getByRole('link', { name: /Ver na Steam/ });
    expect(link.getAttribute('href')).toBe('https://store.steampowered.com/app/292030/');
    expect(link.getAttribute('target')).toBe('_blank');
    expect(link.getAttribute('rel')).toContain('noopener');
  });

  it('shows the regular price without a discount badge', async () => {
    const { container } = await setup({
      price: { currency: 'BRL', initial: 46.99, final: 46.99, discountPercent: 0 },
    });
    expect(screen.queryByText(/^-\d+%$/)).toBeNull();
    expect(container.querySelector('s')).toBeNull();
    expect(text(container.querySelector('.final'))).toBe('R$ 46,99');
  });

  it('shows "Gratuito" for free games and colors mixed and negative reviews', async () => {
    const { container, rerender } = await setup({
      isFree: true,
      price: null,
      reviews: { summary: 'Neutras', positivePercent: 55, total: 1 },
    });
    expect(screen.getByText('Gratuito')).toBeTruthy();
    expect(container.querySelector('.reviews')?.getAttribute('data-tone')).toBe('mixed');
    expect(screen.getByText('55% de 1 análise positiva')).toBeTruthy();

    await rerender({
      inputs: {
        steam: { ...base, reviews: { summary: 'Negativas', positivePercent: 20, total: 300 } },
      },
    });
    expect(container.querySelector('.reviews')?.getAttribute('data-tone')).toBe('negative');
  });

  it('hides every part that is null and keeps the store link', async () => {
    const { container } = await setup({ price: null, reviews: null, currentPlayers: null });
    expect(container.querySelector('.price')).toBeNull();
    expect(container.querySelector('.reviews')).toBeNull();
    expect(container.querySelector('.players')).toBeNull();
    expect(screen.getByRole('link', { name: /Ver na Steam/ })).toBeTruthy();
  });
});
