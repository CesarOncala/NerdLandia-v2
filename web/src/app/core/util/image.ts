export type ImageKind = 'poster' | 'backdrop' | 'logo' | 'avatar' | 'still';

export const IMAGE_PLACEHOLDERS: Record<ImageKind, string> = {
  poster: '/img/placeholder-poster.svg',
  backdrop: '/img/placeholder-backdrop.svg',
  still: '/img/placeholder-backdrop.svg',
  logo: '/img/placeholder-logo.svg',
  avatar: '/img/placeholder-avatar.svg',
};

/** Returns the URL when it is a usable absolute/relative image URL, otherwise the placeholder. */
export function resolveImage(url: string | null | undefined, kind: ImageKind): string {
  const trimmed = url?.trim();
  if (!trimmed) return IMAGE_PLACEHOLDERS[kind];
  if (
    /^(https?:)?\/\//i.test(trimmed) ||
    trimmed.startsWith('/') ||
    trimmed.startsWith('data:image/')
  ) {
    return trimmed;
  }
  return IMAGE_PLACEHOLDERS[kind];
}

export function isPlaceholder(url: string | null | undefined): boolean {
  return !!url && Object.values(IMAGE_PLACEHOLDERS).includes(url);
}

/**
 * Rewrites the size segment of a TMDb or IGDB image URL, e.g. to show a sharper
 * picture in the lightbox. Other URLs are returned untouched.
 */
export function withImageSize(
  url: string,
  size: 'small' | 'medium' | 'large' | 'original',
): string {
  const tmdbSizes = { small: 'w300', medium: 'w780', large: 'w1280', original: 'original' };
  const igdbSizes = {
    small: 't_screenshot_med',
    medium: 't_screenshot_big',
    large: 't_1080p',
    original: 't_original',
  };
  if (url.includes('image.tmdb.org/t/p/')) {
    return url.replace(/\/t\/p\/[^/]+\//, `/t/p/${tmdbSizes[size]}/`);
  }
  if (url.includes('images.igdb.com/igdb/image/upload/')) {
    return url.replace(/\/upload\/t_[^/]+\//, `/upload/${igdbSizes[size]}/`);
  }
  return url;
}
