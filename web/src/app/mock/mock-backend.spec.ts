import type {
  CatalogDetails,
  ProblemDetails,
  SteamImportResult,
  UserListDetails,
  UserListSummary,
} from '../core/models/api.models';
import {
  MOCK_STEAM_LIBRARY,
  MOCK_STEAM_UNMATCHED,
  MockBackend,
  parseSteamProfile,
  type MockRequest,
  type MockResponse,
} from './mock-backend';
import { DEMO_USER, MockDb } from './mock-db';

describe('MockBackend (contract fake used by npm run start:mock)', () => {
  let backend: MockBackend;
  let token: string | null;

  const call = (method: string, url: string, body?: unknown): MockResponse => {
    const parsed = new URL(url, 'http://x');
    const request: MockRequest = {
      method,
      path: parsed.pathname,
      query: parsed.searchParams,
      body,
      authorization: token ? `Bearer ${token}` : null,
    };
    return backend.handle(request);
  };

  beforeEach(() => {
    localStorage.clear();
    backend = new MockBackend(new MockDb());
    token = null;
  });

  const login = () => {
    const response = call('POST', '/auth/login', DEMO_USER);
    token = (response.body as { accessToken: string }).accessToken;
  };

  it('serves trending, search and details', () => {
    const trending = call('GET', '/catalog/trending?type=all').body as {
      items: { type: string }[];
    };
    expect(trending.items.slice(0, 3).map((i) => i.type)).toEqual(['movie', 'tv', 'game']);
    expect(call('GET', '/catalog/trending?type=x').status).toBe(400);

    const search = call('GET', '/catalog/search?q=a&type=all').status;
    expect(search).toBe(400);
    const page = call('GET', '/catalog/search?q=ra&type=all&page=1').body as {
      items: unknown[];
      hasMore: boolean;
    };
    expect(page.items.length).toBe(8);
    expect(page.hasMore).toBe(true);

    const details = call('GET', '/catalog/movie/155').body as {
      companies: unknown[];
      trailers: unknown[];
    };
    expect(details.companies.length).toBeGreaterThan(0);
    expect(details.trailers.length).toBeGreaterThan(0);
    expect(call('GET', '/catalog/movie/1').status).toBe(404);
  });

  it('authenticates and protects private routes', () => {
    expect(call('GET', '/lists').status).toBe(401);
    expect(call('POST', '/auth/login', { email: DEMO_USER.email, password: 'x' }).status).toBe(401);
    login();
    expect(call('GET', '/me').status).toBe(200);
    expect(call('GET', '/me/stats').status).toBe(200);
  });

  it('registers with contract validation and creates Favoritos', () => {
    expect(
      call('POST', '/auth/register', { displayName: 'A', email: 'x', password: '123' }).status,
    ).toBe(400);
    expect(
      call('POST', '/auth/register', {
        displayName: 'Ana',
        email: DEMO_USER.email,
        password: 'abc12345',
      }).status,
    ).toBe(409);
    const created = call('POST', '/auth/register', {
      displayName: 'Ana',
      email: 'ana@x.com',
      password: 'abc12345',
    });
    expect(created.status).toBe(201);
    token = (created.body as { accessToken: string }).accessToken;
    const lists = call('GET', '/lists').body as { name: string; kind: string }[];
    expect(lists).toEqual([expect.objectContaining({ name: 'Favoritos', kind: 'favorites' })]);
  });

  it('runs the lists CRUD with the contract rules', () => {
    login();
    const lists = call('GET', '/lists').body as { id: string; kind: string }[];
    expect(lists[0].kind).toBe('favorites');
    expect(call('DELETE', `/lists/${lists[0].id}`).status).toBe(409);

    const created = call('POST', '/lists', { name: 'Animes', description: null });
    expect(created.status).toBe(201);
    const listId = (created.body as { id: string }).id;
    expect(call('POST', '/lists', { name: 'animes' }).status).toBe(409);
    expect(call('POST', '/lists', { name: '' }).status).toBe(400);

    const item = call('POST', `/lists/${listId}/items`, { catalogId: 'tv:1429' });
    expect(item.status).toBe(201);
    expect((item.body as { status: string }).status).toBe('planned');
    expect(call('POST', `/lists/${listId}/items`, { catalogId: 'tv:1429' }).status).toBe(409);
    const itemId = (item.body as { id: string }).id;

    expect(call('PATCH', `/lists/${listId}/items/${itemId}`, { rating: 9 }).status).toBe(400);
    const patched = call('PATCH', `/lists/${listId}/items/${itemId}`, {
      rating: 5,
      progress: 3,
      status: 'inProgress',
    });
    expect(patched.body).toEqual(
      expect.objectContaining({ rating: 5, progress: 3, status: 'inProgress' }),
    );

    const membership = call('GET', '/catalog/tv/1429/membership').body as unknown[];
    expect(membership).toEqual([expect.objectContaining({ listId, itemId, status: 'inProgress' })]);

    expect(call('PUT', `/lists/${listId}`, { name: 'Animes 2' }).status).toBe(200);
    expect(call('DELETE', `/lists/${listId}/items/${itemId}`).status).toBe(204);
    expect(call('DELETE', `/lists/${listId}`).status).toBe(204);
    expect(call('GET', `/lists/${listId}`).status).toBe(404);
  });

  it('updates the profile', () => {
    login();
    expect(call('PUT', '/me', { displayName: 'X' }).status).toBe(400);
    expect(call('PUT', '/me', { displayName: 'Nerd', avatarUrl: 'ftp://x' }).status).toBe(400);
    const ok = call('PUT', '/me', { displayName: 'Nerd 2', avatarUrl: 'https://x/a.png' });
    expect(ok.body).toEqual(
      expect.objectContaining({ displayName: 'Nerd 2', avatarUrl: 'https://x/a.png' }),
    );
    expect((ok.body as Record<string, unknown>)['password']).toBeUndefined();
  });

  describe('Steam', () => {
    it('adds store data to games on Steam only', () => {
      const witcher = call('GET', '/catalog/game/1942').body as CatalogDetails;
      expect(witcher.steam?.price).toEqual({
        currency: 'BRL',
        initial: 129.99,
        final: 26,
        discountPercent: 80,
      });
      const dota = call('GET', '/catalog/game/2963').body as CatalogDetails;
      expect(dota.steam).toMatchObject({ isFree: true, price: null });
      expect(dota.websites).toEqual([{ label: 'Steam', url: dota.steam?.storeUrl }]);
      expect((call('GET', '/catalog/game/7346').body as CatalogDetails).steam).toBeNull();
      expect((call('GET', '/catalog/movie/155').body as CatalogDetails).steam).toBeNull();
    });

    it('parses the accepted profile formats', () => {
      expect(parseSteamProfile('76561197960287930')).toBe('76561197960287930');
      expect(parseSteamProfile('https://steamcommunity.com/profiles/76561197960287930/')).toBe(
        '76561197960287930',
      );
      expect(parseSteamProfile('steamcommunity.com/id/gabe?l=pt')).toBe('gabe');
      expect(parseSteamProfile('  nerd_42  ')).toBe('nerd_42');
      expect(parseSteamProfile('steamcommunity.com/profiles/abc')).toBeNull();
      expect(parseSteamProfile('com espaço')).toBeNull();
      expect(parseSteamProfile('')).toBeNull();
    });

    it('requires login and validates the profile', () => {
      expect(call('POST', '/me/steam/import', { profile: 'nerd' }).status).toBe(401);
      login();
      expect((call('GET', '/me').body as { steamId: string | null }).steamId).toBeNull();
      const invalid = call('POST', '/me/steam/import', { profile: 'a b' });
      expect(invalid.status).toBe(400);
      expect((invalid.body as ProblemDetails).errors?.['profile']).toBeTruthy();
      expect(call('GET', '/me/steam/import').status).toBe(405);
    });

    it('simulates not found, private and unconfigured servers', () => {
      login();
      expect(call('POST', '/me/steam/import', { profile: 'inexistente' }).status).toBe(404);
      const privado = call('POST', '/me/steam/import', { profile: 'privado' });
      expect(privado.status).toBe(409);
      expect((privado.body as ProblemDetails).code).toBe('steam_profile_private');
      const off = call('POST', '/me/steam/import', { profile: 'indisponivel' });
      expect(off.status).toBe(503);
      expect((off.body as ProblemDetails).code).toBe('steam_not_configured');
    });

    it('creates the Steam list once and only refreshes hours on re-import', () => {
      login();
      const first = call('POST', '/me/steam/import', { profile: '76561197960287930' })
        .body as SteamImportResult;
      expect(first).toMatchObject({
        steamId: '76561197960287930',
        imported: MOCK_STEAM_LIBRARY.length,
        updated: 0,
        unmatched: MOCK_STEAM_UNMATCHED,
        totalGames: MOCK_STEAM_LIBRARY.length + MOCK_STEAM_UNMATCHED,
      });
      expect((call('GET', '/me').body as { steamId: string | null }).steamId).toBe(
        '76561197960287930',
      );
      const list = call('GET', `/lists/${first.listId}`).body as UserListDetails;
      expect(list).toMatchObject({ name: 'Biblioteca Steam', kind: 'steam' });
      const witcher = list.items.find((item) => item.catalogId === 'game:1942');
      const celeste = list.items.find((item) => item.catalogId === 'game:26226');
      expect(witcher).toMatchObject({ status: 'inProgress', progress: 182 });
      expect(celeste).toMatchObject({ status: 'planned', progress: 0 });

      // The user edits an item, then the hours change on Steam.
      call('PATCH', `/lists/${first.listId}/items/${witcher?.id}`, {
        status: 'completed',
        rating: 5,
        progress: 10,
      });
      const second = call('POST', '/me/steam/import', { profile: 'gabe' })
        .body as SteamImportResult;
      expect(second).toMatchObject({ listId: first.listId, imported: 0, updated: 1 });
      expect(second.steamId).toMatch(/^76561198\d{9}$/);
      const again = call('GET', `/lists/${first.listId}`).body as UserListDetails;
      expect(again.items).toHaveLength(MOCK_STEAM_LIBRARY.length);
      expect(again.items.find((item) => item.catalogId === 'game:1942')).toMatchObject({
        status: 'completed',
        rating: 5,
        progress: 182,
      });

      const lists = call('GET', '/lists').body as UserListSummary[];
      expect(lists[0].kind).toBe('favorites');
      expect(lists.filter((entry) => entry.kind === 'steam')).toHaveLength(1);

      // Steam lists can be deleted; the next import starts a fresh one.
      expect(call('DELETE', `/lists/${first.listId}`).status).toBe(204);
      const third = call('POST', '/me/steam/import', { profile: 'gabe' }).body as SteamImportResult;
      expect(third.listId).not.toBe(first.listId);
      expect(third.imported).toBe(MOCK_STEAM_LIBRARY.length);
    });

    it('avoids clashing with a custom list already named Biblioteca Steam', () => {
      login();
      call('POST', '/lists', { name: 'Biblioteca Steam' });
      const result = call('POST', '/me/steam/import', { profile: 'nerd' })
        .body as SteamImportResult;
      const list = call('GET', `/lists/${result.listId}`).body as UserListDetails;
      expect(list.name).toBe('Biblioteca Steam (2)');
    });
  });
});
