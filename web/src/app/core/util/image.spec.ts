import { IMAGE_PLACEHOLDERS, isPlaceholder, resolveImage, withImageSize } from './image';

describe('image helpers', () => {
  it('returns valid URLs as they are', () => {
    const url = 'https://image.tmdb.org/t/p/w500/abc.jpg';
    expect(resolveImage(url, 'poster')).toBe(url);
    expect(resolveImage('/img/local.svg', 'poster')).toBe('/img/local.svg');
    expect(resolveImage('//cdn.example.com/a.png', 'logo')).toBe('//cdn.example.com/a.png');
  });

  it('falls back to the placeholder of the right kind', () => {
    expect(resolveImage(null, 'poster')).toBe(IMAGE_PLACEHOLDERS.poster);
    expect(resolveImage(undefined, 'backdrop')).toBe(IMAGE_PLACEHOLDERS.backdrop);
    expect(resolveImage('   ', 'avatar')).toBe(IMAGE_PLACEHOLDERS.avatar);
    expect(resolveImage('javascript:alert(1)', 'logo')).toBe(IMAGE_PLACEHOLDERS.logo);
  });

  it('detects placeholders', () => {
    expect(isPlaceholder(IMAGE_PLACEHOLDERS.poster)).toBe(true);
    expect(isPlaceholder('https://x/y.jpg')).toBe(false);
    expect(isPlaceholder(null)).toBe(false);
  });

  it('resizes TMDb and IGDB urls', () => {
    expect(withImageSize('https://image.tmdb.org/t/p/w500/a.jpg', 'large')).toBe(
      'https://image.tmdb.org/t/p/w1280/a.jpg',
    );
    expect(
      withImageSize('https://images.igdb.com/igdb/image/upload/t_cover_big/co1.jpg', 'original'),
    ).toBe('https://images.igdb.com/igdb/image/upload/t_original/co1.jpg');
    expect(withImageSize('https://example.com/a.jpg', 'small')).toBe('https://example.com/a.jpg');
  });
});
