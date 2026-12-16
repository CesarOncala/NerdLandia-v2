import {
  companyRoleLabel,
  isMediaType,
  progressLabel,
  releaseStatusLabel,
  statusIcon,
  statusLabel,
  typeIcon,
  typeLabel,
} from './labels';

describe('labels', () => {
  it('adapts status verbs to the media type', () => {
    expect(statusLabel('inProgress', 'game')).toBe('Jogando');
    expect(statusLabel('inProgress', 'tv')).toBe('Assistindo');
    expect(statusLabel('inProgress')).toBe('Em andamento');
    expect(statusLabel('planned', 'movie')).toBe('Quero assistir');
    expect(statusLabel('planned', 'game')).toBe('Quero jogar');
    expect(statusLabel('planned')).toBe('Planejado');
    expect(statusLabel('completed', 'game')).toBe('Zerado');
    expect(statusLabel('completed', 'movie')).toBe('Assistido');
    expect(statusLabel('completed')).toBe('Concluído');
    expect(statusLabel('onHold', 'game')).toBe('Pausado');
    expect(statusLabel('dropped', 'tv')).toBe('Abandonado');
  });

  it('has an icon for every status', () => {
    expect(statusIcon('completed')).toBe('check_circle');
    expect(statusIcon('dropped')).toBe('cancel');
  });

  it('labels media types in singular and plural', () => {
    expect(typeLabel('movie')).toBe('Filme');
    expect(typeLabel('tv', true)).toBe('Séries');
    expect(typeIcon('game')).toBe('sports_esports');
  });

  it('labels company roles as the contract requires', () => {
    expect(companyRoleLabel('production')).toBe('Produtora');
    expect(companyRoleLabel('developer')).toBe('Desenvolvedora');
    expect(companyRoleLabel('publisher')).toBe('Publicadora');
  });

  it('describes progress per type', () => {
    expect(progressLabel('tv')).toBe('Episódios vistos');
    expect(progressLabel('game')).toBe('Horas jogadas');
    expect(progressLabel('movie')).toBeNull();
  });

  it('translates release statuses and keeps unknown ones', () => {
    expect(releaseStatusLabel('Released')).toBe('Lançado');
    expect(releaseStatusLabel('Returning Series')).toBe('Em exibição');
    expect(releaseStatusLabel('Something else')).toBe('Something else');
    expect(releaseStatusLabel(null)).toBeNull();
  });

  it('guards media types', () => {
    expect(isMediaType('tv')).toBe(true);
    expect(isMediaType('book')).toBe(false);
    expect(isMediaType(undefined)).toBe(false);
  });
});
