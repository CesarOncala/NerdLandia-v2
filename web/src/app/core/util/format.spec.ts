import {
  detailsLink,
  detailsLinkFromCatalogId,
  excerpt,
  formatRuntime,
  initials,
  parseCatalogId,
  toCatalogId,
} from './format';

describe('format helpers', () => {
  it('formats runtimes', () => {
    expect(formatRuntime(152)).toBe('2h 32min');
    expect(formatRuntime(45)).toBe('45min');
    expect(formatRuntime(120)).toBe('2h');
    expect(formatRuntime(0)).toBeNull();
    expect(formatRuntime(null)).toBeNull();
  });

  it('parses and builds catalog ids', () => {
    expect(parseCatalogId('movie:155')).toEqual({ type: 'movie', sourceId: 155 });
    expect(parseCatalogId('game:abc')).toBeNull();
    expect(parseCatalogId('book:1')).toBeNull();
    expect(toCatalogId('tv', 1399)).toBe('tv:1399');
  });

  it('builds details links', () => {
    expect(detailsLink({ type: 'game', sourceId: 1942 })).toEqual(['/titulo', 'game', 1942]);
    expect(detailsLinkFromCatalogId('tv:1399')).toEqual(['/titulo', 'tv', 1399]);
    expect(detailsLinkFromCatalogId('nope')).toBeNull();
  });

  it('cuts long text at a word boundary', () => {
    const text = 'Uma frase bem longa que precisa ser cortada em algum lugar razoável';
    const result = excerpt(text, 30);
    expect(result.endsWith('…')).toBe(true);
    expect(result.length).toBeLessThanOrEqual(31);
    expect(excerpt('curta', 30)).toBe('curta');
    expect(excerpt(null)).toBe('');
  });

  it('builds initials', () => {
    expect(initials('Ana Maria Nerd')).toBe('AN');
    expect(initials('ana')).toBe('A');
    expect(initials('  ')).toBe('?');
    expect(initials(null)).toBe('?');
  });
});
