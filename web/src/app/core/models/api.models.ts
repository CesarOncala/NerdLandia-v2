/**
 * Types mirrored from docs/api-contract.md (single source of truth with the API).
 * Keep this file in sync with the contract.
 */
export type MediaType = 'movie' | 'tv' | 'game';
export type MediaSource = 'tmdb' | 'igdb';
/** Stable identifier of a catalog item: "<type>:<sourceId>", e.g. "movie:155". */
export type CatalogId = string;
export type TypeFilter = 'all' | MediaType;
export type OverviewLanguage = 'pt' | 'en';

export interface CatalogItem {
  id: CatalogId;
  source: MediaSource;
  sourceId: number;
  type: MediaType;
  title: string;
  overview: string | null;
  /**
   * Language of `overview`: "pt" (Portuguese, possibly machine-translated),
   * "en" (translation failed, English text shown) or null (no overview).
   * Optional: older API builds may omit it.
   */
  overviewLanguage?: OverviewLanguage | null;
  posterUrl: string | null;
  backdropUrl: string | null;
  releaseYear: number | null;
  /** 0 to 10 with one decimal place. */
  rating: number | null;
  genres: string[];
}

export type CompanyRole = 'production' | 'developer' | 'publisher';

export interface Company {
  name: string;
  logoUrl: string | null;
  role: CompanyRole;
}

export interface Trailer {
  name: string;
  youtubeKey: string;
  url: string;
  thumbnailUrl: string;
}

export interface CatalogImages {
  backdrops: string[];
  posters: string[];
  screenshots: string[];
}

export interface Website {
  label: string;
  url: string;
}

export interface CatalogDetails extends CatalogItem {
  tagline: string | null;
  releaseDate: string | null;
  runtimeMinutes: number | null;
  seasons: number | null;
  episodes: number | null;
  status: string | null;
  companies: Company[];
  platforms: string[];
  trailers: Trailer[];
  images: CatalogImages;
  websites: Website[];
  similar: CatalogItem[];
  /**
   * Steam store data (Brazil) for games sold on Steam; null for movies/series or when
   * Steam is unavailable. Optional so older API builds without it still type-check.
   */
  steam?: SteamInfo | null;
}

export interface SteamPrice {
  /** ISO 4217 code, e.g. "BRL". */
  currency: string;
  /** Prices in currency units (reais), e.g. 199.9. */
  initial: number;
  final: number;
  /** 0 to 100. */
  discountPercent: number;
}

export interface SteamReviews {
  /** Steam's own pt-BR summary, e.g. "Muito positivas". */
  summary: string;
  /** 0 to 100. */
  positivePercent: number;
  total: number;
}

/** Each part may be null without invalidating the rest. */
export interface SteamInfo {
  appId: number;
  storeUrl: string;
  isFree: boolean;
  price: SteamPrice | null;
  reviews: SteamReviews | null;
  currentPlayers: number | null;
}

export interface SteamImportRequest {
  /** SteamID64, profile URL (`/profiles/<id>` or `/id/<name>`) or custom name. */
  profile: string;
}

export interface SteamImportResult {
  /** The "Biblioteca Steam" list (kind = 'steam'). */
  listId: string;
  /** Resolved SteamID64. */
  steamId: string;
  totalGames: number;
  imported: number;
  updated: number;
  unmatched: number;
}

export interface Paged<T> {
  items: T[];
  page: number;
  hasMore: boolean;
}

export interface User {
  id: string;
  displayName: string;
  email: string;
  avatarUrl: string | null;
  createdAt: string;
  /** SteamID64 linked by the last library import; null until the first import. */
  steamId: string | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: User;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  displayName: string;
  email: string;
  password: string;
}

export interface UpdateProfileRequest {
  displayName: string;
  avatarUrl: string | null;
}

export type ListItemStatus = 'planned' | 'inProgress' | 'completed' | 'onHold' | 'dropped';
export type ListKind = 'favorites' | 'custom' | 'steam';

export interface UserListSummary {
  id: string;
  name: string;
  description: string | null;
  kind: ListKind;
  itemCount: number;
  coverUrls: string[];
  updatedAt: string;
}

export interface ListItem {
  id: string;
  catalogId: CatalogId;
  type: MediaType;
  title: string;
  posterUrl: string | null;
  backdropUrl: string | null;
  releaseYear: number | null;
  status: ListItemStatus;
  /** 1 to 5 stars. */
  rating: number | null;
  review: string | null;
  progress: number | null;
  addedAt: string;
  updatedAt: string;
}

export interface UserListDetails extends UserListSummary {
  items: ListItem[];
}

export interface SaveListRequest {
  name: string;
  description: string | null;
}

export interface AddListItemRequest {
  catalogId: CatalogId;
  status?: ListItemStatus;
}

export interface UpdateListItemRequest {
  status?: ListItemStatus;
  rating?: number | null;
  review?: string | null;
  progress?: number | null;
}

export interface Membership {
  listId: string;
  listName: string;
  itemId: string;
  status: ListItemStatus;
}

export interface UserStats {
  totalItems: number;
  byStatus: Record<ListItemStatus, number>;
  byType: Record<MediaType, number>;
  topGenres: { name: string; count: number }[];
  averageRating: number | null;
  recentlyUpdated: ListItem[];
}

/** RFC 9457 problem details, as returned by the API on errors. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  errors?: Record<string, string[]>;
  /** Machine-readable error code, e.g. "steam_profile_private". */
  code?: string;
}
