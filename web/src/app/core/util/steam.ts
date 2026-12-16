import type { SteamInfo } from '../models/api.models';

export type SteamReviewTone = 'positive' | 'mixed' | 'negative';

/** Steam groups review scores the same way: 70%+ positive, 40–69% mixed, below 40% negative. */
export function steamReviewTone(positivePercent: number): SteamReviewTone {
  if (positivePercent >= 70) return 'positive';
  if (positivePercent >= 40) return 'mixed';
  return 'negative';
}

/** "R$ 199,90" for BRL; other currencies keep their own symbol. */
export function formatPrice(value: number, currency = 'BRL'): string {
  try {
    return new Intl.NumberFormat('pt-BR', { style: 'currency', currency }).format(value);
  } catch {
    // Unknown currency code from the API: show the number with the code.
    return `${currency} ${new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(value)}`;
  }
}

/** "1,2 mil", "3,4 mi": short pt-BR numbers for player counts. */
export function formatCompact(value: number): string {
  return new Intl.NumberFormat('pt-BR', { notation: 'compact', maximumFractionDigits: 1 }).format(
    value,
  );
}

/** "12.345": full pt-BR number with thousands separators. */
export function formatCount(value: number): string {
  return new Intl.NumberFormat('pt-BR').format(value);
}

/** True when the store shows a real discount. */
export function hasDiscount(steam: SteamInfo | null | undefined): boolean {
  const price = steam?.price;
  return !!price && price.discountPercent > 0 && price.final < price.initial;
}
