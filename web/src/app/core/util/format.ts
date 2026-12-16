import type { CatalogId, MediaType } from '../models/api.models';
import { isMediaType } from './labels';

/** "152" -> "2h 32min"; "45" -> "45min". */
export function formatRuntime(minutes: number | null | undefined): string | null {
  if (minutes == null || minutes <= 0) return null;
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  if (hours === 0) return `${rest}min`;
  return rest === 0 ? `${hours}h` : `${hours}h ${rest}min`;
}

export function parseCatalogId(id: CatalogId): { type: MediaType; sourceId: number } | null {
  const [type, raw] = id.split(':');
  const sourceId = Number(raw);
  if (!isMediaType(type) || !Number.isInteger(sourceId) || sourceId <= 0) return null;
  return { type, sourceId };
}

export function toCatalogId(type: MediaType, sourceId: number): CatalogId {
  return `${type}:${sourceId}`;
}

/** Router commands for the details page of a catalog item. */
export function detailsLink(item: { type: MediaType; sourceId: number }): (string | number)[] {
  return ['/titulo', item.type, item.sourceId];
}

/** Router commands for the details page of a list item (which only knows its catalogId). */
export function detailsLinkFromCatalogId(id: CatalogId): (string | number)[] | null {
  const parsed = parseCatalogId(id);
  return parsed ? detailsLink(parsed) : null;
}

/** Cuts text at a word boundary, adding an ellipsis. */
export function excerpt(text: string | null | undefined, max = 180): string {
  if (!text) return '';
  const clean = text.replace(/\s+/g, ' ').trim();
  if (clean.length <= max) return clean;
  const cut = clean.slice(0, max);
  const lastSpace = cut.lastIndexOf(' ');
  return `${(lastSpace > max * 0.6 ? cut.slice(0, lastSpace) : cut).replace(/[\s,.;:]+$/, '')}…`;
}

export function initials(name: string | null | undefined): string {
  if (!name) return '?';
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '?';
  const first = parts[0][0];
  const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
  return (first + last).toUpperCase();
}
