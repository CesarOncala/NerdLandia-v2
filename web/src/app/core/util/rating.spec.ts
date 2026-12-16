import { formatScore, isValidUserRating, starFills, toFiveStars } from './rating';

describe('rating helpers', () => {
  it('converts 0-10 scores to half stars', () => {
    expect(toFiveStars(8.5)).toBe(4.5);
    expect(toFiveStars(9.3)).toBe(4.5);
    expect(toFiveStars(7.4)).toBe(3.5);
    expect(toFiveStars(10)).toBe(5);
    expect(toFiveStars(12)).toBe(5);
    expect(toFiveStars(-1)).toBe(0);
    expect(toFiveStars(null)).toBe(0);
    expect(toFiveStars(Number.NaN)).toBe(0);
  });

  it('splits a value into star fills', () => {
    expect(starFills(3.5)).toEqual(['full', 'full', 'full', 'half', 'empty']);
    expect(starFills(5)).toEqual(['full', 'full', 'full', 'full', 'full']);
    expect(starFills(null)).toEqual(['empty', 'empty', 'empty', 'empty', 'empty']);
    expect(starFills(9, 3)).toEqual(['full', 'full', 'full']);
    expect(starFills(1.2)).toEqual(['full', 'empty', 'empty', 'empty', 'empty']);
  });

  it('formats scores in pt-BR', () => {
    expect(formatScore(8.5)).toBe('8,5');
    expect(formatScore(9)).toBe('9,0');
    expect(formatScore(null)).toBe('–');
  });

  it('validates user ratings (1 to 5, integers)', () => {
    expect(isValidUserRating(1)).toBe(true);
    expect(isValidUserRating(5)).toBe(true);
    expect(isValidUserRating(0)).toBe(false);
    expect(isValidUserRating(6)).toBe(false);
    expect(isValidUserRating(3.5)).toBe(false);
    expect(isValidUserRating('4')).toBe(false);
  });
});
