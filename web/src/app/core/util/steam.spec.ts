import { formatCompact, formatCount, formatPrice, hasDiscount, steamReviewTone } from './steam';

const nbsp = (text: string) => text.replace(/\s/g, ' ');

describe('steam helpers', () => {
  it('maps review percentages to Steam tones', () => {
    expect(steamReviewTone(95)).toBe('positive');
    expect(steamReviewTone(70)).toBe('positive');
    expect(steamReviewTone(69)).toBe('mixed');
    expect(steamReviewTone(40)).toBe('mixed');
    expect(steamReviewTone(39)).toBe('negative');
  });

  it('formats prices in pt-BR currency', () => {
    expect(nbsp(formatPrice(199.9))).toBe('R$ 199,90');
    expect(nbsp(formatPrice(1299.5, 'BRL'))).toBe('R$ 1.299,50');
    expect(nbsp(formatPrice(10, 'USD'))).toBe('US$ 10,00');
    expect(nbsp(formatPrice(10, 'nope'))).toBe('nope 10,00');
  });

  it('formats player and review counts', () => {
    expect(formatCompact(950)).toBe('950');
    expect(nbsp(formatCompact(12_480))).toBe('12,5 mil');
    expect(nbsp(formatCompact(2_401_765))).toBe('2,4 mi');
    expect(formatCount(812_457)).toBe('812.457');
  });

  it('detects real discounts only', () => {
    const price = { currency: 'BRL', initial: 100, final: 20, discountPercent: 80 };
    const steam = {
      appId: 1,
      storeUrl: 'https://store.steampowered.com/app/1/',
      isFree: false,
      price,
      reviews: null,
      currentPlayers: null,
    };
    expect(hasDiscount(steam)).toBe(true);
    expect(hasDiscount({ ...steam, price: { ...price, discountPercent: 0, final: 100 } })).toBe(
      false,
    );
    expect(hasDiscount({ ...steam, price: null })).toBe(false);
    expect(hasDiscount(null)).toBe(false);
    expect(hasDiscount(undefined)).toBe(false);
  });
});
