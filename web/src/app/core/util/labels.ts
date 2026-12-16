import type { CompanyRole, ListItemStatus, MediaType } from '../models/api.models';

export const MEDIA_TYPES: readonly MediaType[] = ['movie', 'tv', 'game'];

export const LIST_ITEM_STATUSES: readonly ListItemStatus[] = [
  'planned',
  'inProgress',
  'completed',
  'onHold',
  'dropped',
];

const TYPE_LABELS: Record<MediaType, { singular: string; plural: string; icon: string }> = {
  movie: { singular: 'Filme', plural: 'Filmes', icon: 'movie' },
  tv: { singular: 'Série', plural: 'Séries', icon: 'live_tv' },
  game: { singular: 'Jogo', plural: 'Jogos', icon: 'sports_esports' },
};

export function typeLabel(type: MediaType, plural = false): string {
  return plural ? TYPE_LABELS[type].plural : TYPE_LABELS[type].singular;
}

export function typeIcon(type: MediaType): string {
  return TYPE_LABELS[type].icon;
}

const STATUS_ICONS: Record<ListItemStatus, string> = {
  planned: 'bookmark',
  inProgress: 'play_circle',
  completed: 'check_circle',
  onHold: 'pause_circle',
  dropped: 'cancel',
};

/**
 * Human label for a list status. When the media type is known the verb is adapted
 * ("Assistindo" for movies and series, "Jogando" for games).
 */
export function statusLabel(status: ListItemStatus, type?: MediaType | null): string {
  const isGame = type === 'game';
  const isWatchable = type === 'movie' || type === 'tv';
  switch (status) {
    case 'planned':
      return isGame ? 'Quero jogar' : isWatchable ? 'Quero assistir' : 'Planejado';
    case 'inProgress':
      return isGame ? 'Jogando' : isWatchable ? 'Assistindo' : 'Em andamento';
    case 'completed':
      return isGame ? 'Zerado' : isWatchable ? 'Assistido' : 'Concluído';
    case 'onHold':
      return 'Pausado';
    case 'dropped':
      return 'Abandonado';
  }
}

export function statusIcon(status: ListItemStatus): string {
  return STATUS_ICONS[status];
}

const ROLE_LABELS: Record<CompanyRole, string> = {
  production: 'Produtora',
  developer: 'Desenvolvedora',
  publisher: 'Publicadora',
};

export function companyRoleLabel(role: CompanyRole): string {
  return ROLE_LABELS[role];
}

/** Label for the `progress` field, which means episodes for series and hours for games. */
export function progressLabel(type: MediaType): string | null {
  if (type === 'tv') return 'Episódios vistos';
  if (type === 'game') return 'Horas jogadas';
  return null;
}

export function isMediaType(value: unknown): value is MediaType {
  return value === 'movie' || value === 'tv' || value === 'game';
}

const RELEASE_STATUS: Record<string, string> = {
  released: 'Lançado',
  ended: 'Finalizada',
  'returning series': 'Em exibição',
  canceled: 'Cancelada',
  cancelled: 'Cancelada',
  'in production': 'Em produção',
  'post production': 'Pós-produção',
  planned: 'Anunciado',
  rumored: 'Rumor',
  pilot: 'Piloto',
};

/** Translates TMDb/IGDB release statuses; unknown values are returned as they are. */
export function releaseStatusLabel(status: string | null | undefined): string | null {
  if (!status) return null;
  return RELEASE_STATUS[status.trim().toLowerCase()] ?? status;
}
