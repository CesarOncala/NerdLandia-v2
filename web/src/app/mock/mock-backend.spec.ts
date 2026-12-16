import { MockBackend, type MockRequest, type MockResponse } from './mock-backend';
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
});
