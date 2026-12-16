import type {
  CatalogItem,
  ListItem,
  ListItemStatus,
  ListKind,
  User,
  UserListSummary,
} from '../core/models/api.models';
import { ALL_ITEMS } from './catalog.fixtures';

export interface MockUser extends User {
  password: string;
}

export interface MockList {
  id: string;
  userId: string;
  name: string;
  description: string | null;
  kind: ListKind;
  createdAt: string;
  updatedAt: string;
  items: ListItem[];
}

export interface MockData {
  version: number;
  users: MockUser[];
  lists: MockList[];
}

const STORAGE_KEY = 'nl.mock-db';
const VERSION = 1;

/** Demo account seeded in the mock backend (documented in the README). */
export const DEMO_USER = { email: 'demo@nerdlandia.dev', password: 'nerd1234' };

export function newId(): string {
  return (
    globalThis.crypto?.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(16).slice(2)}`
  );
}

const daysAgo = (days: number) => new Date(Date.now() - days * 86_400_000).toISOString();

export function toListItem(
  catalog: CatalogItem,
  status: ListItemStatus,
  extra: Partial<ListItem> = {},
): ListItem {
  const now = new Date().toISOString();
  return {
    id: newId(),
    catalogId: catalog.id,
    type: catalog.type,
    title: catalog.title,
    posterUrl: catalog.posterUrl,
    backdropUrl: catalog.backdropUrl,
    releaseYear: catalog.releaseYear,
    status,
    rating: null,
    review: null,
    progress: null,
    addedAt: now,
    updatedAt: now,
    ...extra,
  };
}

function seedItem(id: string, status: ListItemStatus, extra: Partial<ListItem>): ListItem {
  const catalog = ALL_ITEMS.find((entry) => entry.id === id);
  if (!catalog) throw new Error(`Unknown fixture ${id}`);
  return toListItem(catalog, status, extra);
}

export function seed(): MockData {
  const userId = 'demo-user';
  return {
    version: VERSION,
    users: [
      {
        id: userId,
        displayName: 'Nerd Demo',
        email: DEMO_USER.email,
        password: DEMO_USER.password,
        avatarUrl: null,
        createdAt: daysAgo(120),
        steamId: null,
      },
    ],
    lists: [
      {
        id: 'favoritos-demo',
        userId,
        name: 'Favoritos',
        description: 'Os que eu levaria para uma ilha deserta.',
        kind: 'favorites',
        createdAt: daysAgo(120),
        updatedAt: daysAgo(1),
        items: [
          seedItem('movie:155', 'completed', {
            rating: 5,
            review: 'O Coringa do Heath Ledger é inesquecível.',
            addedAt: daysAgo(100),
            updatedAt: daysAgo(1),
          }),
          seedItem('game:1942', 'completed', {
            rating: 5,
            progress: 180,
            addedAt: daysAgo(90),
            updatedAt: daysAgo(12),
          }),
          seedItem('tv:94605', 'completed', {
            rating: 5,
            progress: 18,
            addedAt: daysAgo(60),
            updatedAt: daysAgo(20),
          }),
          seedItem('movie:129', 'completed', {
            rating: 4,
            addedAt: daysAgo(50),
            updatedAt: daysAgo(30),
          }),
        ],
      },
      {
        id: 'fim-de-semana-demo',
        userId,
        name: 'Para o fim de semana',
        description: 'Filmes e séries na fila.',
        kind: 'custom',
        createdAt: daysAgo(40),
        updatedAt: daysAgo(2),
        items: [
          seedItem('movie:693134', 'planned', { addedAt: daysAgo(10), updatedAt: daysAgo(10) }),
          seedItem('tv:209867', 'inProgress', {
            progress: 12,
            rating: 5,
            addedAt: daysAgo(9),
            updatedAt: daysAgo(2),
          }),
          seedItem('tv:70523', 'onHold', {
            progress: 9,
            addedAt: daysAgo(30),
            updatedAt: daysAgo(15),
          }),
          seedItem('movie:872585', 'planned', { addedAt: daysAgo(5), updatedAt: daysAgo(5) }),
        ],
      },
      {
        id: 'backlog-demo',
        userId,
        name: 'Backlog de jogos',
        description: null,
        kind: 'custom',
        createdAt: daysAgo(80),
        updatedAt: daysAgo(3),
        items: [
          seedItem('game:119133', 'inProgress', {
            progress: 42,
            rating: 5,
            addedAt: daysAgo(70),
            updatedAt: daysAgo(3),
          }),
          seedItem('game:14593', 'onHold', {
            progress: 25,
            rating: 4,
            addedAt: daysAgo(60),
            updatedAt: daysAgo(25),
          }),
          seedItem('game:119171', 'planned', { addedAt: daysAgo(20), updatedAt: daysAgo(20) }),
          seedItem('game:113112', 'completed', {
            progress: 60,
            rating: 4,
            review: 'Viciante do começo ao fim.',
            addedAt: daysAgo(80),
            updatedAt: daysAgo(40),
          }),
          seedItem('game:1877', 'dropped', {
            progress: 6,
            rating: 2,
            addedAt: daysAgo(75),
            updatedAt: daysAgo(45),
          }),
        ],
      },
    ],
  };
}

/** Tiny persistent store so the demo survives page reloads. */
export class MockDb {
  data: MockData;

  constructor(private readonly storage: Storage | null = safeLocalStorage()) {
    this.data = this.load();
  }

  save(): void {
    try {
      this.storage?.setItem(STORAGE_KEY, JSON.stringify(this.data));
    } catch {
      // ignore quota errors in the demo
    }
  }

  reset(): void {
    this.data = seed();
    this.save();
  }

  private load(): MockData {
    try {
      const raw = this.storage?.getItem(STORAGE_KEY);
      if (raw) {
        const parsed = JSON.parse(raw) as MockData;
        if (parsed.version === VERSION) return parsed;
      }
    } catch {
      // fall through to a fresh seed
    }
    const fresh = seed();
    this.data = fresh;
    this.save();
    return fresh;
  }
}

function safeLocalStorage(): Storage | null {
  try {
    return globalThis.localStorage ?? null;
  } catch {
    return null;
  }
}

export function toSummary(list: MockList): UserListSummary {
  return {
    id: list.id,
    name: list.name,
    description: list.description,
    kind: list.kind,
    itemCount: list.items.length,
    coverUrls: [...list.items]
      .sort((a, b) => b.addedAt.localeCompare(a.addedAt))
      .map((entry) => entry.posterUrl)
      .filter((url): url is string => !!url)
      .slice(0, 4),
    updatedAt: list.updatedAt,
  };
}
