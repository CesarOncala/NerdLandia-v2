import type {
  AuthResponse,
  CatalogDetails,
  CatalogItem,
  ListItem,
  User,
  UserListDetails,
  UserListSummary,
} from '../app/core/models/api.models';

/** Small, deterministic fixtures for unit tests (independent from the mock backend). */
export const user: User = {
  id: 'u1',
  displayName: 'Ana Nerd',
  email: 'ana@example.com',
  avatarUrl: null,
  createdAt: '2026-01-10T12:00:00Z',
  steamId: null,
};

export function authResponse(expiresInMs = 3_600_000): AuthResponse {
  return {
    accessToken: 'token-123',
    expiresAt: new Date(Date.now() + expiresInMs).toISOString(),
    user,
  };
}

export function catalogItem(overrides: Partial<CatalogItem> = {}): CatalogItem {
  return {
    id: 'movie:155',
    source: 'tmdb',
    sourceId: 155,
    type: 'movie',
    title: 'Batman: O Cavaleiro das Trevas',
    overview: 'Batman enfrenta o Coringa.',
    overviewLanguage: 'pt',
    posterUrl: 'https://image.tmdb.org/t/p/w500/poster.jpg',
    backdropUrl: 'https://image.tmdb.org/t/p/w1280/backdrop.jpg',
    releaseYear: 2008,
    rating: 8.5,
    genres: ['Drama', 'Ação'],
    ...overrides,
  };
}

export function catalogDetails(overrides: Partial<CatalogDetails> = {}): CatalogDetails {
  return {
    ...catalogItem(),
    tagline: 'Bem-vindo a um mundo sem regras.',
    releaseDate: '2008-07-16',
    runtimeMinutes: 152,
    seasons: null,
    episodes: null,
    status: 'Released',
    companies: [
      {
        name: 'Warner Bros. Pictures',
        role: 'production',
        logoUrl: 'https://image.tmdb.org/t/p/w300/wb.png',
      },
      { name: 'Syncopy', role: 'production', logoUrl: null },
    ],
    platforms: [],
    trailers: [
      {
        name: 'Trailer oficial',
        youtubeKey: 'EXeTwQWrcwY',
        url: 'https://www.youtube.com/watch?v=EXeTwQWrcwY',
        thumbnailUrl: 'https://i.ytimg.com/vi/EXeTwQWrcwY/hqdefault.jpg',
      },
    ],
    images: {
      backdrops: [
        'https://image.tmdb.org/t/p/w1280/b1.jpg',
        'https://image.tmdb.org/t/p/w1280/b2.jpg',
      ],
      posters: ['https://image.tmdb.org/t/p/w500/p1.jpg'],
      screenshots: [],
    },
    websites: [{ label: 'IMDb', url: 'https://www.imdb.com/title/tt0468569/' }],
    similar: [catalogItem({ id: 'movie:27205', sourceId: 27205, title: 'A Origem' })],
    ...overrides,
  };
}

export function listItem(overrides: Partial<ListItem> = {}): ListItem {
  return {
    id: 'i1',
    catalogId: 'movie:155',
    type: 'movie',
    title: 'Batman: O Cavaleiro das Trevas',
    posterUrl: null,
    backdropUrl: null,
    releaseYear: 2008,
    status: 'planned',
    rating: null,
    review: null,
    progress: null,
    addedAt: '2026-12-01T10:00:00Z',
    updatedAt: '2026-12-01T10:00:00Z',
    ...overrides,
  };
}

export function listSummary(overrides: Partial<UserListSummary> = {}): UserListSummary {
  return {
    id: 'l1',
    name: 'Favoritos',
    description: null,
    kind: 'favorites',
    itemCount: 0,
    coverUrls: [],
    updatedAt: '2026-12-01T10:00:00Z',
    ...overrides,
  };
}

export function listDetails(
  items: ListItem[],
  overrides: Partial<UserListDetails> = {},
): UserListDetails {
  return {
    ...listSummary({ itemCount: items.length, kind: 'custom', name: 'Fila' }),
    items,
    ...overrides,
  };
}
