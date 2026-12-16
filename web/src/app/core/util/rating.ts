export type StarFill = 'full' | 'half' | 'empty';

/** Converts a 0-10 score (TMDb/IGDB) to a 0-5 star value rounded to halves. */
export function toFiveStars(score: number | null | undefined): number {
  if (score == null || Number.isNaN(score)) return 0;
  const clamped = Math.min(10, Math.max(0, score));
  return Math.round(clamped) / 2;
}

/** Splits a star value (0-5, halves allowed) into the fill of each star. */
export function starFills(value: number | null | undefined, max = 5): StarFill[] {
  const safe = value == null || Number.isNaN(value) ? 0 : Math.min(max, Math.max(0, value));
  const rounded = Math.round(safe * 2) / 2;
  return Array.from({ length: max }, (_, index) => {
    if (rounded >= index + 1) return 'full';
    if (rounded >= index + 0.5) return 'half';
    return 'empty';
  });
}

const scoreFormatter = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});

/** Formats a 0-10 score with one decimal place in pt-BR ("8,5"), or "–" when absent. */
export function formatScore(score: number | null | undefined): string {
  if (score == null || Number.isNaN(score)) return '–';
  return scoreFormatter.format(score);
}

/** Validates a user rating (1 to 5 stars, integers only). */
export function isValidUserRating(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 1 && value <= 5;
}
