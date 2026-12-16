import type {
  AuthResponse,
  CatalogItem,
  ListItemStatus,
  MediaType,
  Membership,
  ProblemDetails,
  SteamImportResult,
  User,
  UserStats,
} from '../core/models/api.models';
import { ALL_ITEMS, GAMES, MOVIES, SERIES, buildDetails, findItem } from './catalog.fixtures';
import { MockDb, type MockList, type MockUser, newId, toListItem, toSummary } from './mock-db';

export interface MockRequest {
  method: string;
  /** Path without the `/api` prefix and without query string, e.g. `/lists/abc`. */
  path: string;
  query: URLSearchParams;
  body: unknown;
  authorization: string | null;
}

export interface MockResponse {
  status: number;
  body: unknown;
}

const STATUSES: ListItemStatus[] = ['planned', 'inProgress', 'completed', 'onHold', 'dropped'];
const TOKEN_HOURS = 8;
const PAGE_SIZE = 8;

/**
 * The Steam library every mock account "owns", most played first. `hours` becomes the
 * item's progress. Games outside the catalog only count as unmatched.
 */
export const MOCK_STEAM_LIBRARY: { catalogId: string; hours: number }[] = [
  { catalogId: 'game:2963', hours: 1240 },
  { catalogId: 'game:1942', hours: 182 },
  { catalogId: 'game:17000', hours: 121 },
  { catalogId: 'game:119133', hours: 96 },
  { catalogId: 'game:113112', hours: 61 },
  { catalogId: 'game:119171', hours: 12 },
  { catalogId: 'game:1877', hours: 6 },
  { catalogId: 'game:26226', hours: 0 },
  { catalogId: 'game:25076', hours: 0 },
];
export const MOCK_STEAM_UNMATCHED = 3;
export const STEAM_LIST_NAME = 'Biblioteca Steam';

const ok = (body: unknown, status = 200): MockResponse => ({ status, body });

function problem(
  status: number,
  title: string,
  detail?: string,
  errors?: Record<string, string[]>,
  code?: string,
): MockResponse {
  const body: ProblemDetails = {
    type: `https://httpstatuses.io/${status}`,
    title,
    status,
    ...(detail ? { detail } : {}),
    ...(errors ? { errors } : {}),
    ...(code ? { code } : {}),
  };
  return { status, body };
}

const validation = (errors: Record<string, string[]>) =>
  problem(400, 'Um ou mais campos são inválidos.', undefined, errors);

function normalize(text: string): string {
  return text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
}

function interleave(...groups: CatalogItem[][]): CatalogItem[] {
  const result: CatalogItem[] = [];
  const max = Math.max(...groups.map((group) => group.length));
  for (let i = 0; i < max; i++) {
    for (const group of groups) if (group[i]) result.push(group[i]);
  }
  return result;
}

function byType(type: string | null): CatalogItem[] | null {
  switch (type ?? 'all') {
    case 'all':
      return interleave(MOVIES, SERIES, GAMES);
    case 'movie':
      return MOVIES;
    case 'tv':
      return SERIES;
    case 'game':
      return GAMES;
    default:
      return null;
  }
}

function isMediaType(value: string): value is MediaType {
  return value === 'movie' || value === 'tv' || value === 'game';
}

/**
 * In-memory implementation of docs/api-contract.md used by `npm run start:mock`.
 * Pure (no Angular) so it can be unit tested directly.
 */
export class MockBackend {
  constructor(readonly db: MockDb = new MockDb()) {}

  handle(req: MockRequest): MockResponse {
    const segments = req.path.split('/').filter(Boolean);
    const [area] = segments;
    try {
      if (area === 'catalog') return this.catalog(req, segments.slice(1));
      if (area === 'auth') return this.auth(req, segments.slice(1));
      if (area === 'me') return this.me(req, segments.slice(1));
      if (area === 'lists') return this.lists(req, segments.slice(1));
      return problem(404, 'Rota não encontrada.');
    } finally {
      this.db.save();
    }
  }

  // ---------- catalog ----------
  private catalog(req: MockRequest, [first, second, third]: string[]): MockResponse {
    if (req.method !== 'GET') return problem(405, 'Método não permitido.');
    if (first === 'trending') {
      const items = byType(req.query.get('type'));
      return items ? ok({ items: items.slice(0, 20) }) : validation({ type: ['Tipo inválido.'] });
    }
    if (first === 'search') {
      const q = (req.query.get('q') ?? '').trim();
      if (q.length < 2 || q.length > 100) {
        return validation({ q: ['A busca deve ter entre 2 e 100 caracteres.'] });
      }
      const items = byType(req.query.get('type'));
      if (!items) return validation({ type: ['Tipo inválido.'] });
      const page = Math.max(1, Number(req.query.get('page') ?? 1) || 1);
      const needle = normalize(q);
      const matches = items.filter(
        (entry) =>
          normalize(entry.title).includes(needle) ||
          entry.genres.some((genre) => normalize(genre).includes(needle)),
      );
      const start = (page - 1) * PAGE_SIZE;
      return ok({
        items: matches.slice(start, start + PAGE_SIZE),
        page,
        hasMore: start + PAGE_SIZE < matches.length,
      });
    }
    if (first && isMediaType(first) && second) {
      const entry = findItem(first, Number(second));
      if (third === 'membership') {
        const user = this.currentUser(req);
        if (!user) return problem(401, 'Não autenticado.');
        const catalogId = `${first}:${second}`;
        const memberships: Membership[] = this.userLists(user.id).flatMap((list) =>
          list.items
            .filter((entryItem) => entryItem.catalogId === catalogId)
            .map((entryItem) => ({
              listId: list.id,
              listName: list.name,
              itemId: entryItem.id,
              status: entryItem.status,
            })),
        );
        return ok(memberships);
      }
      if (!entry) return problem(404, 'Título não encontrado.');
      return ok(buildDetails(entry));
    }
    return problem(404, 'Rota não encontrada.');
  }

  // ---------- auth ----------
  private auth(req: MockRequest, [action]: string[]): MockResponse {
    if (req.method !== 'POST') return problem(405, 'Método não permitido.');
    const body = (req.body ?? {}) as Record<string, unknown>;
    const email = String(body['email'] ?? '')
      .trim()
      .toLowerCase();
    const password = String(body['password'] ?? '');
    if (action === 'login') {
      const user = this.db.data.users.find((entry) => entry.email === email);
      if (!user || user.password !== password) {
        return problem(401, 'Credenciais inválidas.', 'E-mail ou senha incorretos.');
      }
      return ok(this.issue(user));
    }
    if (action === 'register') {
      const displayName = String(body['displayName'] ?? '').trim();
      const errors: Record<string, string[]> = {};
      if (displayName.length < 2 || displayName.length > 60) {
        errors['displayName'] = ['O nome deve ter entre 2 e 60 caracteres.'];
      }
      if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email))
        errors['email'] = ['Informe um e-mail válido.'];
      if (password.length < 8 || !/[A-Za-z]/.test(password) || !/\d/.test(password)) {
        errors['password'] = ['A senha precisa de 8 caracteres, com letras e números.'];
      }
      if (Object.keys(errors).length) return validation(errors);
      if (this.db.data.users.some((entry) => entry.email === email)) {
        return problem(409, 'E-mail já cadastrado.', 'Já existe uma conta com este e-mail.');
      }
      const now = new Date().toISOString();
      const user: MockUser = {
        id: newId(),
        displayName,
        email,
        password,
        avatarUrl: null,
        createdAt: now,
        steamId: null,
      };
      this.db.data.users.push(user);
      this.db.data.lists.push({
        id: newId(),
        userId: user.id,
        name: 'Favoritos',
        description: null,
        kind: 'favorites',
        createdAt: now,
        updatedAt: now,
        items: [],
      });
      return ok(this.issue(user), 201);
    }
    return problem(404, 'Rota não encontrada.');
  }

  private issue(user: MockUser): AuthResponse {
    const exp = Date.now() + TOKEN_HOURS * 3_600_000;
    const payload = btoa(JSON.stringify({ sub: user.id, exp }));
    return {
      accessToken: `mock.${payload}.sig`,
      expiresAt: new Date(exp).toISOString(),
      user: publicUser(user),
    };
  }

  private currentUser(req: MockRequest): MockUser | null {
    const token = req.authorization?.replace(/^Bearer\s+/i, '');
    if (!token?.startsWith('mock.')) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1])) as { sub: string; exp: number };
      if (payload.exp < Date.now()) return null;
      return this.db.data.users.find((entry) => entry.id === payload.sub) ?? null;
    } catch {
      return null;
    }
  }

  // ---------- me ----------
  private me(req: MockRequest, [sub, action]: string[]): MockResponse {
    const user = this.currentUser(req);
    if (!user) return problem(401, 'Não autenticado.');
    if (sub === 'stats' && req.method === 'GET') return ok(this.stats(user));
    if (sub === 'steam' && action === 'import') {
      return req.method === 'POST'
        ? this.steamImport(user, req.body)
        : problem(405, 'Método não permitido.');
    }
    if (sub) return problem(404, 'Rota não encontrada.');
    if (req.method === 'GET') return ok(publicUser(user));
    if (req.method === 'PUT') {
      const body = (req.body ?? {}) as Record<string, unknown>;
      const displayName = String(body['displayName'] ?? '').trim();
      const avatar = body['avatarUrl'];
      const avatarUrl = typeof avatar === 'string' && avatar.trim() ? avatar.trim() : null;
      const errors: Record<string, string[]> = {};
      if (displayName.length < 2 || displayName.length > 60) {
        errors['displayName'] = ['O nome deve ter entre 2 e 60 caracteres.'];
      }
      if (avatarUrl && !/^https?:\/\//i.test(avatarUrl))
        errors['avatarUrl'] = ['Informe uma URL http(s) válida.'];
      if (Object.keys(errors).length) return validation(errors);
      user.displayName = displayName;
      user.avatarUrl = avatarUrl;
      return ok(publicUser(user));
    }
    return problem(405, 'Método não permitido.');
  }

  /**
   * POST /me/steam/import. Special inputs make the error paths demoable:
   * "privado" -> 409 steam_profile_private, "inexistente" -> 404, "indisponivel" -> 503.
   */
  private steamImport(user: MockUser, rawBody: unknown): MockResponse {
    const body = (rawBody ?? {}) as Record<string, unknown>;
    const vanity = parseSteamProfile(String(body['profile'] ?? ''));
    if (!vanity) {
      return validation({
        profile: ['Informe um SteamID64, o link do perfil ou o nome personalizado.'],
      });
    }
    const key = normalize(vanity);
    if (key === 'indisponivel') {
      return problem(
        503,
        'Steam não configurada.',
        'Importação da Steam indisponível neste servidor.',
        undefined,
        'steam_not_configured',
      );
    }
    if (key === 'inexistente') {
      return problem(404, 'Perfil não encontrado.', 'Não encontramos esse perfil na Steam.');
    }
    if (key === 'privado') {
      return problem(
        409,
        'Perfil privado.',
        'O perfil ou os detalhes de jogos estão privados na Steam.',
        undefined,
        'steam_profile_private',
      );
    }

    const now = new Date().toISOString();
    let list = this.userLists(user.id).find((entry) => entry.kind === 'steam');
    if (!list) {
      list = {
        id: newId(),
        userId: user.id,
        name: this.uniqueListName(user.id, STEAM_LIST_NAME),
        description: 'Jogos importados da sua conta Steam.',
        kind: 'steam',
        createdAt: now,
        updatedAt: now,
        items: [],
      };
      this.db.data.lists.push(list);
    }

    let imported = 0;
    let updated = 0;
    for (const game of MOCK_STEAM_LIBRARY) {
      const existing = list.items.find((entry) => entry.catalogId === game.catalogId);
      if (existing) {
        // Re-import refreshes hours only; the user's status, rating and review stay.
        if (existing.progress !== game.hours) {
          existing.progress = game.hours;
          existing.updatedAt = now;
          updated++;
        }
        continue;
      }
      const [type, rawId] = game.catalogId.split(':');
      const catalog = isMediaType(type) ? findItem(type, Number(rawId)) : undefined;
      if (!catalog || list.items.length >= 1000) continue;
      list.items.push(
        toListItem(catalog, game.hours > 0 ? 'inProgress' : 'planned', { progress: game.hours }),
      );
      imported++;
    }
    list.updatedAt = now;

    user.steamId = toSteamId(vanity);
    const result: SteamImportResult = {
      listId: list.id,
      steamId: user.steamId,
      totalGames: MOCK_STEAM_LIBRARY.length + MOCK_STEAM_UNMATCHED,
      imported,
      updated,
      unmatched: MOCK_STEAM_UNMATCHED,
    };
    return ok(result);
  }

  private uniqueListName(userId: string, base: string): string {
    const taken = new Set(this.userLists(userId).map((list) => normalize(list.name)));
    let name = base;
    for (let n = 2; taken.has(normalize(name)); n++) name = `${base} (${n})`;
    return name;
  }

  private stats(user: MockUser): UserStats {
    const items = this.userLists(user.id).flatMap((list) => list.items);
    // The same title in two lists counts once.
    const unique = [...new Map(items.map((entry) => [entry.catalogId, entry])).values()];
    const byStatus = Object.fromEntries(STATUSES.map((status) => [status, 0])) as Record<
      ListItemStatus,
      number
    >;
    const byType: Record<MediaType, number> = { movie: 0, tv: 0, game: 0 };
    const genres = new Map<string, number>();
    for (const entry of unique) {
      byStatus[entry.status]++;
      byType[entry.type]++;
      const catalog = ALL_ITEMS.find((candidate) => candidate.id === entry.catalogId);
      catalog?.genres.forEach((genre) => genres.set(genre, (genres.get(genre) ?? 0) + 1));
    }
    const rated = unique.filter((entry) => entry.rating != null);
    return {
      totalItems: unique.length,
      byStatus,
      byType,
      topGenres: [...genres.entries()]
        .map(([name, count]) => ({ name, count }))
        .sort((a, b) => b.count - a.count || a.name.localeCompare(b.name))
        .slice(0, 8),
      averageRating: rated.length
        ? Math.round(
            (rated.reduce((sum, entry) => sum + (entry.rating ?? 0), 0) / rated.length) * 10,
          ) / 10
        : null,
      recentlyUpdated: [...items]
        .sort((a, b) => b.updatedAt.localeCompare(a.updatedAt))
        .slice(0, 6),
    };
  }

  // ---------- lists ----------
  private userLists(userId: string): MockList[] {
    return this.db.data.lists
      .filter((list) => list.userId === userId)
      .sort(
        (a, b) =>
          Number(b.kind === 'favorites') - Number(a.kind === 'favorites') ||
          b.updatedAt.localeCompare(a.updatedAt),
      );
  }

  private lists(req: MockRequest, [listId, sub, itemId]: string[]): MockResponse {
    const user = this.currentUser(req);
    if (!user) return problem(401, 'Não autenticado.');
    const body = (req.body ?? {}) as Record<string, unknown>;

    if (!listId) {
      if (req.method === 'GET') return ok(this.userLists(user.id).map(toSummary));
      if (req.method === 'POST') {
        const error = this.validateList(user.id, body);
        if (error) return error;
        if (this.userLists(user.id).length >= 50) {
          return problem(409, 'Limite de listas atingido.', 'Você pode ter no máximo 50 listas.');
        }
        const now = new Date().toISOString();
        const list: MockList = {
          id: newId(),
          userId: user.id,
          name: String(body['name']).trim(),
          description: cleanDescription(body['description']),
          kind: 'custom',
          createdAt: now,
          updatedAt: now,
          items: [],
        };
        this.db.data.lists.push(list);
        return ok(toSummary(list), 201);
      }
      return problem(405, 'Método não permitido.');
    }

    const list = this.db.data.lists.find(
      (entry) => entry.id === listId && entry.userId === user.id,
    );
    if (!list) return problem(404, 'Lista não encontrada.');

    if (!sub) {
      if (req.method === 'GET')
        return ok({
          ...toSummary(list),
          items: [...list.items].sort((a, b) => b.addedAt.localeCompare(a.addedAt)),
        });
      if (req.method === 'PUT') {
        const error = this.validateList(user.id, body, list.id);
        if (error) return error;
        list.name = String(body['name']).trim();
        list.description = cleanDescription(body['description']);
        list.updatedAt = new Date().toISOString();
        return ok(toSummary(list));
      }
      if (req.method === 'DELETE') {
        if (list.kind === 'favorites') {
          return problem(
            409,
            'A lista Favoritos não pode ser apagada.',
            'A lista Favoritos não pode ser apagada.',
          );
        }
        this.db.data.lists = this.db.data.lists.filter((entry) => entry !== list);
        return ok(null, 204);
      }
      return problem(405, 'Método não permitido.');
    }

    if (sub !== 'items') return problem(404, 'Rota não encontrada.');

    if (!itemId) {
      if (req.method !== 'POST') return problem(405, 'Método não permitido.');
      const catalogId = String(body['catalogId'] ?? '');
      const [type, rawId] = catalogId.split(':');
      const catalog = isMediaType(type) ? findItem(type, Number(rawId)) : undefined;
      if (!catalog) return validation({ catalogId: ['Título não encontrado no catálogo.'] });
      const status = (body['status'] as ListItemStatus | undefined) ?? 'planned';
      if (!STATUSES.includes(status)) return validation({ status: ['Status inválido.'] });
      if (list.items.some((entry) => entry.catalogId === catalogId)) {
        return problem(
          409,
          'Item já está na lista.',
          `"${catalog.title}" já está em ${list.name}.`,
        );
      }
      if (list.items.length >= 1000)
        return problem(409, 'Lista cheia.', 'Uma lista pode ter no máximo 1000 itens.');
      const created = toListItem(catalog, status);
      list.items.push(created);
      list.updatedAt = created.updatedAt;
      return ok(created, 201);
    }

    const entry = list.items.find((candidate) => candidate.id === itemId);
    if (!entry) return problem(404, 'Item não encontrado.');
    if (req.method === 'DELETE') {
      list.items = list.items.filter((candidate) => candidate !== entry);
      list.updatedAt = new Date().toISOString();
      return ok(null, 204);
    }
    if (req.method === 'PATCH') {
      const errors: Record<string, string[]> = {};
      if ('status' in body && !STATUSES.includes(body['status'] as ListItemStatus))
        errors['status'] = ['Status inválido.'];
      const rating = body['rating'];
      if (
        'rating' in body &&
        rating !== null &&
        !(Number.isInteger(rating) && (rating as number) >= 1 && (rating as number) <= 5)
      ) {
        errors['rating'] = ['A nota deve ser de 1 a 5.'];
      }
      const review = body['review'];
      if (typeof review === 'string' && review.length > 2000)
        errors['review'] = ['A resenha pode ter até 2000 caracteres.'];
      const progress = body['progress'];
      if (
        'progress' in body &&
        progress !== null &&
        !(typeof progress === 'number' && progress >= 0)
      ) {
        errors['progress'] = ['O progresso deve ser maior ou igual a zero.'];
      }
      if (Object.keys(errors).length) return validation(errors);
      if ('status' in body) entry.status = body['status'] as ListItemStatus;
      if ('rating' in body) entry.rating = rating as number | null;
      if ('review' in body)
        entry.review = typeof review === 'string' && review.trim() ? review.trim() : null;
      if ('progress' in body) entry.progress = progress as number | null;
      entry.updatedAt = new Date().toISOString();
      list.updatedAt = entry.updatedAt;
      return ok(entry);
    }
    return problem(405, 'Método não permitido.');
  }

  private validateList(
    userId: string,
    body: Record<string, unknown>,
    currentId?: string,
  ): MockResponse | null {
    const name = String(body['name'] ?? '').trim();
    const description = cleanDescription(body['description']);
    const errors: Record<string, string[]> = {};
    if (name.length < 1 || name.length > 60)
      errors['name'] = ['O nome deve ter entre 1 e 60 caracteres.'];
    if (description && description.length > 280)
      errors['description'] = ['A descrição pode ter até 280 caracteres.'];
    if (Object.keys(errors).length) return validation(errors);
    const duplicate = this.userLists(userId).some(
      (list) => list.id !== currentId && normalize(list.name) === normalize(name),
    );
    if (duplicate) {
      return problem(409, 'Nome de lista já usado.', 'Você já tem uma lista com esse nome.', {
        name: ['Você já tem uma lista com esse nome.'],
      });
    }
    return null;
  }
}

/** Accepts a SteamID64, a steamcommunity.com profile URL or a custom name; null when invalid. */
export function parseSteamProfile(input: string): string | null {
  const text = input.trim();
  if (!text || text.length > 200) return null;
  const url = text.match(/steamcommunity\.com\/(profiles|id)\/([^/?#\s]+)/i);
  const value = url ? url[2] : text;
  if (url?.[1].toLowerCase() === 'profiles' && !/^\d{17}$/.test(value)) return null;
  return /^[\w-]{2,64}$/.test(value) ? value : null;
}

/** SteamID64 as is; custom names get a stable fake ID (the real API resolves them). */
function toSteamId(profile: string): string {
  if (/^7656119\d{10}$/.test(profile)) return profile;
  let hash = 0;
  for (const char of profile.toLowerCase()) hash = (hash * 31 + char.charCodeAt(0)) % 1_000_000_000;
  return `76561198${String(hash).padStart(9, '0')}`;
}

function cleanDescription(value: unknown): string | null {
  return typeof value === 'string' && value.trim() ? value.trim() : null;
}

function publicUser(user: MockUser): User {
  const { password: _password, ...rest } = user;
  // Users saved by older demo builds have no steamId yet.
  return { ...rest, steamId: rest.steamId ?? null };
}
