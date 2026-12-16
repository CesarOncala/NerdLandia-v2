import type {
  CatalogDetails,
  CatalogItem,
  Company,
  MediaType,
  SteamInfo,
  Trailer,
} from '../core/models/api.models';

/*
 * Fixtures for the mock backend. Image URLs point to the public TMDb and IGDB CDNs
 * (and Steam's CDN for a few game banners) so the demo looks like the real thing.
 * Synopses are short summaries written for this project.
 */

const tmdb = (size: string, path: string) => `https://image.tmdb.org/t/p/${size}/${path}`;
const igdb = (size: string, id: string) =>
  `https://images.igdb.com/igdb/image/upload/${size}/${id}.jpg`;
const steam = (appId: number, file = 'library_hero.jpg') =>
  `https://cdn.cloudflare.steamstatic.com/steam/apps/${appId}/${file}`;

export function trailer(name: string, youtubeKey: string): Trailer {
  return {
    name,
    youtubeKey,
    url: `https://www.youtube.com/watch?v=${youtubeKey}`,
    thumbnailUrl: `https://i.ytimg.com/vi/${youtubeKey}/hqdefault.jpg`,
  };
}

function item(
  type: MediaType,
  sourceId: number,
  title: string,
  releaseYear: number,
  rating: number,
  genres: string[],
  posterUrl: string | null,
  backdropUrl: string | null,
  overview: string,
): CatalogItem {
  return {
    id: `${type}:${sourceId}`,
    source: type === 'game' ? 'igdb' : 'tmdb',
    sourceId,
    type,
    title,
    overview,
    overviewLanguage: overview ? 'pt' : null,
    posterUrl,
    backdropUrl,
    releaseYear,
    rating,
    genres,
  };
}

export const MOVIES: CatalogItem[] = [
  item(
    'movie',
    155,
    'Batman: O Cavaleiro das Trevas',
    2008,
    8.5,
    ['Drama', 'Ação', 'Crime', 'Thriller'],
    tmdb('w500', 'qJ2tW6WMUDux911r6m7haRef0WH.jpg'),
    tmdb('w1280', 'nMKdUUepR0i5zn0y1T4CsSB5chy.jpg'),
    'Com a ajuda do tenente Gordon e do promotor Harvey Dent, Batman parece perto de vencer o crime organizado em Gotham, até que um criminoso imprevisível que se apresenta como Coringa mergulha a cidade no caos.',
  ),
  item(
    'movie',
    27205,
    'A Origem',
    2010,
    8.4,
    ['Ação', 'Ficção científica', 'Aventura'],
    tmdb('w500', 'oYuLEt3zVCKq57qu2F8dT7NIa6f.jpg'),
    tmdb('w1280', '8ZTVqvKDQ8emSGUEMjsS4yHAwrp.jpg'),
    'Dom Cobb é um ladrão especializado em roubar segredos do subconsciente durante o sono. Agora ele recebe a missão inversa: plantar uma ideia na mente de um herdeiro bilionário.',
  ),
  item(
    'movie',
    157336,
    'Interestelar',
    2014,
    8.4,
    ['Aventura', 'Drama', 'Ficção científica'],
    tmdb('w500', 'gEU2QniE6E77NI6lCU6MxlNBvIx.jpg'),
    tmdb('w1280', 'xJHokMbljvjADYdit5fK5VQsXEG.jpg'),
    'Com a Terra à beira do colapso, um grupo de exploradores atravessa um buraco de minhoca em busca de um novo lar para a humanidade, enquanto o tempo corre de forma diferente para quem ficou.',
  ),
  item(
    'movie',
    693134,
    'Duna: Parte Dois',
    2024,
    8.1,
    ['Ficção científica', 'Aventura'],
    tmdb('w500', '1pdfLvkbY9ohJlCjQH2CZjjYVvJ.jpg'),
    tmdb('w1280', 'xOMo8BRK7PfcJv9JCnx7s5hj0PX.jpg'),
    'Paul Atreides se une a Chani e aos Fremen em uma guerra de vingança contra os conspiradores que destruíram sua família, dividido entre o amor e o destino do universo conhecido.',
  ),
  item(
    'movie',
    872585,
    'Oppenheimer',
    2023,
    8.1,
    ['Drama', 'História'],
    tmdb('w500', '8Gxv8gSFCU0XGDykEGv7zR1n2ua.jpg'),
    tmdb('w1280', 'fm6KqXpk3M2HVveHwCrBSSBaO0V.jpg'),
    'A história do físico J. Robert Oppenheimer e do seu papel no desenvolvimento da bomba atômica durante a Segunda Guerra Mundial, e o preço pessoal dessa escolha.',
  ),
  item(
    'movie',
    129,
    'A Viagem de Chihiro',
    2001,
    8.5,
    ['Animação', 'Família', 'Fantasia'],
    tmdb('w500', '39wmItIWsg5sZMyRUHLkWBcuVCM.jpg'),
    tmdb('w1280', 'Ab8mkHmkYADjU7wQiOkia9BzGvS.jpg'),
    'Durante a mudança da família, a pequena Chihiro entra em um mundo de espíritos e precisa trabalhar em uma casa de banhos mágica para salvar os pais, transformados em porcos.',
  ),
  item(
    'movie',
    569094,
    'Homem-Aranha: Através do Aranhaverso',
    2023,
    8.3,
    ['Animação', 'Ação', 'Aventura'],
    tmdb('w500', '8Vt6mWEReuy4Of61Lnj5Xj704m8.jpg'),
    tmdb('w1280', '4HodYYKEIsGOdinkGi2Ucz6X9i0.jpg'),
    'Miles Morales reencontra Gwen Stacy e é lançado através do Multiverso, onde conhece uma sociedade de Pessoas-Aranha que guarda a própria existência dele.',
  ),
  item(
    'movie',
    550,
    'Clube da Luta',
    1999,
    8.4,
    ['Drama'],
    tmdb('w500', 'pB8BM7pdSp6B6Ih7QZ4DrQ3PmJK.jpg'),
    tmdb('w1280', 'hZkgoQYus5vegHoetLkCJzb17zJ.jpg'),
    'Um funcionário de escritório insone e um vendedor de sabonetes carismático fundam um clube de lutas clandestino que logo se transforma em algo muito maior.',
  ),
  item(
    'movie',
    603,
    'Matrix',
    1999,
    8.2,
    ['Ação', 'Ficção científica'],
    tmdb('w500', 'f89U3ADr1oiB1s9GkdPOEpXUk5H.jpg'),
    tmdb('w1280', 'fNG7i7RqMErkcqhohV2a6cV1Ehy.jpg'),
    'O hacker Neo descobre que o mundo em que vive é uma simulação criada por máquinas e se junta a um grupo de rebeldes para libertar a humanidade.',
  ),
];

export const SERIES: CatalogItem[] = [
  item(
    'tv',
    1399,
    'Game of Thrones',
    2011,
    8.5,
    ['Drama', 'Fantasia', 'Aventura'],
    tmdb('w500', '1XS1oqL89opfnbLl8WnZY1O1uJx.jpg'),
    tmdb('w1280', 'suopoADq0k8YZr4dQXcU6pToj6s.jpg'),
    'Nove famílias nobres disputam o controle das terras de Westeros enquanto uma ameaça antiga retorna depois de milênios adormecida além da Muralha.',
  ),
  item(
    'tv',
    1396,
    'Breaking Bad',
    2008,
    8.9,
    ['Drama', 'Crime'],
    tmdb('w500', 'ggFHVNu6YYI5L9pCfOacjizRGt.jpg'),
    tmdb('w1280', 'tsRy63Mu5cu8etL1X7ZLyf7UP1M.jpg'),
    'Um professor de química com câncer terminal passa a fabricar metanfetamina com um ex-aluno para garantir o futuro da família, e descobre um lado de si que não conhecia.',
  ),
  item(
    'tv',
    66732,
    'Stranger Things',
    2016,
    8.6,
    ['Drama', 'Mistério', 'Ficção científica'],
    tmdb('w500', '49WJfeN0moxb9IPfGn8AIqMGskD.jpg'),
    tmdb('w1280', '56v2KjBlU4XaOv9rVYEQypROD7P.jpg'),
    'Quando um garoto desaparece em uma pequena cidade dos anos 80, seus amigos, a família e a polícia se envolvem em um mistério com experimentos secretos e forças sobrenaturais.',
  ),
  item(
    'tv',
    1429,
    'Attack on Titan',
    2013,
    8.7,
    ['Animação', 'Ação', 'Drama'],
    tmdb('w500', 'hTP1DtLGFamjfu8WqjnuQdP1n4i.jpg'),
    tmdb('w1280', 'rqbCbjB19amtOtFQbb3K2lgm2zv.jpg'),
    'A humanidade vive cercada por muralhas gigantes para se proteger dos titãs. Depois que sua cidade é destruída, Eren jura eliminar cada um deles.',
  ),
  item(
    'tv',
    100088,
    'The Last of Us',
    2023,
    8.6,
    ['Drama', 'Ação', 'Aventura'],
    tmdb('w500', 'uKvVjHNqB5VmOrdxqAt2F7J78ED.jpg'),
    tmdb('w1280', 'uDgy6hyPd82kOHh6I95FLtLnj6p.jpg'),
    'Vinte anos após o colapso da civilização, o contrabandista Joel é contratado para tirar Ellie, uma adolescente que pode ser a chave para a cura, de uma zona de quarentena.',
  ),
  item(
    'tv',
    94605,
    'Arcane',
    2021,
    8.7,
    ['Animação', 'Ação', 'Fantasia'],
    tmdb('w500', 'fqldf2t8ztc9aiwn3k6mlX3tvRT.jpg'),
    tmdb('w1280', 'rkB4LyZHo1NHXFEDHl9vSD9r1lI.jpg'),
    'Em meio ao conflito entre a utópica Piltover e a oprimida Zaun, as irmãs Vi e Jinx acabam em lados opostos de uma guerra movida por tecnologia mágica.',
  ),
  item(
    'tv',
    209867,
    'Frieren e a Jornada para o Além',
    2023,
    8.8,
    ['Animação', 'Aventura', 'Fantasia'],
    tmdb('w500', 'dqZENchTd7lp5zht7BdlqM7RBhD.jpg'),
    tmdb('w1280', '96RT2A47UdzWlUfvIERFyBsLhL2.jpg'),
    'Depois de derrotar o Rei Demônio, a elfa maga Frieren percebe o pouco que conheceu dos companheiros humanos e parte em uma nova jornada para entender as pessoas.',
  ),
  item(
    'tv',
    70523,
    'Dark',
    2017,
    8.4,
    ['Crime', 'Drama', 'Mistério'],
    tmdb('w500', 'apbrbWs8M9lyOpJYU5WXrpFbk1Z.jpg'),
    tmdb('w1280', '3jDXL4Xvj3AzDOF6UH1xeyHW8MH.jpg'),
    'O desaparecimento de duas crianças em uma cidade alemã expõe os segredos de quatro famílias e um ciclo de viagens no tempo que atravessa gerações.',
  ),
];

export const GAMES: CatalogItem[] = [
  item(
    'game',
    1942,
    'The Witcher 3: Wild Hunt',
    2015,
    9.3,
    ['RPG', 'Aventura'],
    igdb('t_cover_big', 'co1wyy'),
    steam(292030),
    'Geralt de Rívia, caçador de monstros profissional, procura a filha adotiva Ciri em um mundo aberto devastado pela guerra e perseguido pela Caçada Selvagem.',
  ),
  item(
    'game',
    119133,
    'Elden Ring',
    2022,
    9.2,
    ['RPG', 'Aventura'],
    igdb('t_cover_big', 'co4jni'),
    steam(1245620),
    'Um Maculado é guiado pela graça para atravessar as Terras Intermediárias, enfrentar semideuses e se tornar o Lorde Prístino.',
  ),
  item(
    'game',
    14593,
    'Hollow Knight',
    2017,
    8.9,
    ['Plataforma', 'Aventura', 'Indie'],
    igdb('t_cover_big', 'co1rgi'),
    steam(367520),
    'Um pequeno cavaleiro explora Hallownest, um reino de insetos em ruínas cheio de criaturas, segredos e chefes desafiadores.',
  ),
  item(
    'game',
    119171,
    "Baldur's Gate 3",
    2023,
    9.4,
    ['RPG', 'Estratégia', 'Tático'],
    igdb('t_cover_big', 'co670h'),
    steam(1086940),
    'Reúna um grupo de aventureiros, lute contra a influência de um parasita mental e decida o destino de Faerûn neste RPG baseado em Dungeons & Dragons.',
  ),
  item(
    'game',
    113112,
    'Hades',
    2020,
    9.0,
    ['Roguelike', 'Ação', 'Indie'],
    igdb('t_cover_big', 'co39vc'),
    steam(1145360),
    'Zagreu, filho de Hades, tenta escapar do Submundo com a ajuda dos deuses do Olimpo em um roguelike de ação com narrativa que evolui a cada tentativa.',
  ),
  item(
    'game',
    19560,
    'God of War',
    2018,
    9.1,
    ['Ação', 'Aventura'],
    igdb('t_cover_big', 'co1tmu'),
    steam(1593500),
    'Kratos vive como um homem comum nas terras nórdicas e precisa proteger o filho Atreus em uma jornada para espalhar as cinzas da esposa.',
  ),
  item(
    'game',
    25076,
    'Red Dead Redemption 2',
    2018,
    9.2,
    ['Ação', 'Aventura'],
    igdb('t_cover_big', 'co1q1f'),
    steam(1174180),
    'Em 1899, Arthur Morgan e a gangue Van der Linde fogem pelo interior dos Estados Unidos enquanto a era dos fora da lei chega ao fim.',
  ),
  item(
    'game',
    7346,
    'The Legend of Zelda: Breath of the Wild',
    2017,
    9.5,
    ['Aventura', 'Mundo aberto'],
    igdb('t_cover_big', 'co3p2d'),
    null,
    'Link desperta de um sono de cem anos e explora livremente o reino de Hyrule para derrotar Calamity Ganon.',
  ),
  // Simulates a failed translation: the API falls back to the English text.
  {
    ...item(
      'game',
      26226,
      'Celeste',
      2018,
      8.8,
      ['Plataforma', 'Indie'],
      igdb('t_cover_big', 'co3byy'),
      steam(504230),
      'Madeline climbs Celeste Mountain while facing her own inner demons in a precise and heartfelt platformer.',
    ),
    overviewLanguage: 'en',
  },
  item(
    'game',
    1877,
    'Cyberpunk 2077',
    2020,
    8.1,
    ['RPG', 'Ação'],
    igdb('t_cover_big', 'co7497'),
    steam(1091500),
    'Em Night City, o mercenário V carrega um biochip com a consciência do lendário rockerboy Johnny Silverhand e corre contra o tempo para sobreviver.',
  ),
  item(
    'game',
    17000,
    'Stardew Valley',
    2016,
    8.9,
    ['Simulação', 'RPG', 'Indie'],
    igdb('t_cover_big', 'xrpmydnu9rpxvxfjkiu7'),
    steam(413150),
    'Herde a antiga fazenda do seu avô, cultive, crie animais, pesque e faça amizade com os moradores de Pelican Town.',
  ),
  item(
    'game',
    2963,
    'Dota 2',
    2013,
    8.1,
    ['Estratégia', 'MOBA'],
    steam(570, 'library_600x900.jpg'),
    steam(570),
    'Duas equipes de cinco heróis disputam o controle do mapa para destruir o Ancient inimigo, em partidas cheias de estratégia e trabalho em equipe.',
  ),
];

export const ALL_ITEMS: CatalogItem[] = [...MOVIES, ...SERIES, ...GAMES];

const store = (
  appId: number,
  price: SteamInfo['price'],
  reviews: SteamInfo['reviews'],
  currentPlayers: number | null,
): SteamInfo => ({
  appId,
  storeUrl: `https://store.steampowered.com/app/${appId}/`,
  isFree: false,
  price,
  reviews,
  currentPlayers,
});

const brl = (initial: number, discountPercent = 0) => ({
  currency: 'BRL',
  initial,
  final: Math.round(initial * (100 - discountPercent)) / 100,
  discountPercent,
});

/** Steam store data (Brazil) for the mock games. Zelda is not on Steam, so it has none. */
export const STEAM_STORE: Record<string, SteamInfo> = {
  'game:1942': store(
    292030,
    brl(129.99, 80),
    { summary: 'Extremamente positivas', positivePercent: 96, total: 812_457 },
    12_480,
  ),
  'game:119133': store(
    1245620,
    brl(229.9),
    { summary: 'Muito positivas', positivePercent: 92, total: 765_210 },
    48_312,
  ),
  'game:14593': store(
    367520,
    brl(46.99),
    { summary: 'Extremamente positivas', positivePercent: 97, total: 330_118 },
    9_870,
  ),
  'game:119171': store(
    1086940,
    brl(199.99),
    { summary: 'Extremamente positivas', positivePercent: 96, total: 640_502 },
    71_904,
  ),
  'game:113112': store(
    1145360,
    brl(73.99),
    { summary: 'Extremamente positivas', positivePercent: 98, total: 265_330 },
    4_215,
  ),
  // Reviews temporarily unavailable: the card hides that part.
  'game:19560': store(1593500, brl(199.9), null, 3_120),
  'game:25076': store(
    1174180,
    brl(299.9, 75),
    { summary: 'Muito positivas', positivePercent: 90, total: 670_843 },
    25_600,
  ),
  'game:26226': store(
    504230,
    brl(36.99),
    { summary: 'Extremamente positivas', positivePercent: 97, total: 82_771 },
    null,
  ),
  'game:1877': store(
    1091500,
    brl(199.9, 50),
    { summary: 'Neutras', positivePercent: 66, total: 720_450 },
    30_550,
  ),
  'game:17000': store(
    413150,
    brl(24.99),
    { summary: 'Extremamente positivas', positivePercent: 98, total: 610_302 },
    52_830,
  ),
  'game:2963': {
    ...store(
      570,
      null,
      { summary: 'Muito positivas', positivePercent: 81, total: 2_401_765 },
      612_440,
    ),
    isFree: true,
  },
};

const TRAILERS: Record<string, Trailer[]> = {
  'movie:155': [trailer('Trailer oficial', 'EXeTwQWrcwY')],
  'movie:27205': [trailer('Trailer oficial', 'YoHD9XEInc0')],
  'movie:157336': [trailer('Trailer oficial', 'zSWdZVtXT7E')],
  'movie:693134': [trailer('Trailer oficial', 'Way9Dexny3w')],
  'movie:872585': [trailer('Trailer oficial', 'uYPbbksJxIg')],
  'movie:569094': [trailer('Trailer oficial', 'shW9i6k8cB0')],
  'tv:1396': [trailer('Trailer da série', 'HhesaQXLuRY')],
  'tv:66732': [trailer('Trailer da série', 'b9EkMc79ZSU')],
  'tv:94605': [trailer('Trailer oficial', 'fXmAurh012s')],
  'game:119133': [trailer('Trailer de lançamento', 'E3Huy2cdih0')],
  'game:14593': [trailer('Trailer de lançamento', 'UAO2urG23S4')],
  'game:119171': [trailer('Trailer de lançamento', '1T22wNvoNiU')],
};

const company = (name: string, role: Company['role'], logo: string | null): Company => ({
  name,
  role,
  logoUrl: logo ? tmdb('w300', logo) : null,
});

/** Hand-written full details for the three showcase titles. */
const FULL_DETAILS: Record<string, Omit<CatalogDetails, keyof CatalogItem>> = {
  'movie:155': {
    tagline: 'Bem-vindo a um mundo sem regras.',
    releaseDate: '2008-07-16',
    runtimeMinutes: 152,
    seasons: null,
    episodes: null,
    status: 'Released',
    companies: [
      company('Warner Bros. Pictures', 'production', 'zhD3hhtKB5qyv7ZeL4uLpNxgMVU.png'),
      company('Legendary Pictures', 'production', '8M99Dkt23MjQMTTWukq4m5XsEuo.png'),
      company('Syncopy', 'production', '3tvBqYsBhxWeHlu62SIJ1el93O7.png'),
      company('DC Comics', 'production', '2Tc1P3Ac8M479naPp1kYT3izLS5.png'),
    ],
    platforms: [],
    trailers: [trailer('Trailer oficial', 'EXeTwQWrcwY'), trailer('Trailer 2', 'kmJLuwP3MbY')],
    images: {
      backdrops: [
        tmdb('w1280', 'nMKdUUepR0i5zn0y1T4CsSB5chy.jpg'),
        tmdb('w1280', 'dqK9Hag1054tghRQSqLSfrkvQnA.jpg'),
      ],
      posters: [tmdb('w500', 'qJ2tW6WMUDux911r6m7haRef0WH.jpg')],
      screenshots: [],
    },
    websites: [
      { label: 'Site oficial', url: 'https://www.warnerbros.com/movies/dark-knight' },
      { label: 'IMDb', url: 'https://www.imdb.com/title/tt0468569/' },
      { label: 'TMDb', url: 'https://www.themoviedb.org/movie/155' },
    ],
    similar: [],
  },
  'tv:1399': {
    tagline: 'O inverno está chegando.',
    releaseDate: '2011-04-17',
    runtimeMinutes: 58,
    seasons: 8,
    episodes: 73,
    status: 'Ended',
    companies: [company('HBO', 'production', 'tuomPhY2UtuPTqqFnKMVHvSb724.png')],
    platforms: [],
    trailers: [trailer('Trailer da temporada final', 'KPLWWIOCOOQ')],
    images: {
      backdrops: [
        tmdb('w1280', 'suopoADq0k8YZr4dQXcU6pToj6s.jpg'),
        tmdb('w1280', '2OMB0ynKlyIenMJWI2Dy9IWT4c.jpg'),
      ],
      posters: [tmdb('w500', '1XS1oqL89opfnbLl8WnZY1O1uJx.jpg')],
      screenshots: [],
    },
    websites: [
      { label: 'Site oficial', url: 'https://www.hbo.com/game-of-thrones' },
      { label: 'TMDb', url: 'https://www.themoviedb.org/tv/1399' },
    ],
    similar: [],
  },
  'game:1942': {
    tagline: null,
    releaseDate: '2015-05-19',
    runtimeMinutes: null,
    seasons: null,
    episodes: null,
    status: 'Released',
    companies: [
      { name: 'CD Projekt RED', role: 'developer', logoUrl: null },
      { name: 'CD Projekt', role: 'publisher', logoUrl: null },
      {
        name: 'Warner Bros. Interactive',
        role: 'publisher',
        logoUrl: tmdb('w300', 'IuAlhI9eVC9Z8UQWOIDdWRKSEJ.png'),
      },
    ],
    platforms: [
      'PC (Microsoft Windows)',
      'PlayStation 4',
      'Xbox One',
      'Nintendo Switch',
      'PlayStation 5',
      'Xbox Series X|S',
    ],
    trailers: [
      trailer('Trailer "Killing Monsters"', 'c0i88t0Kacs'),
      trailer('Trailer de lançamento', 'XHrskkHf958'),
    ],
    images: {
      backdrops: [steam(292030), steam(292030, 'capsule_616x353.jpg')],
      posters: [igdb('t_cover_big', 'co1wyy')],
      screenshots: [
        steam(292030, 'header.jpg'),
        steam(292030, 'capsule_616x353.jpg'),
        steam(292030),
      ],
    },
    websites: [
      { label: 'Site oficial', url: 'https://www.thewitcher.com/en/witcher3' },
      { label: 'Steam', url: 'https://store.steampowered.com/app/292030' },
      { label: 'Wikipedia', url: 'https://pt.wikipedia.org/wiki/The_Witcher_3:_Wild_Hunt' },
    ],
    similar: [],
  },
};

const SIMILAR_BY_TYPE: Record<MediaType, CatalogItem[]> = {
  movie: MOVIES,
  tv: SERIES,
  game: GAMES,
};

export function findItem(type: MediaType, sourceId: number): CatalogItem | undefined {
  return ALL_ITEMS.find((entry) => entry.type === type && entry.sourceId === sourceId);
}

/** Builds details for any fixture item; showcase titles get the hand-written extras. */
export function buildDetails(base: CatalogItem): CatalogDetails {
  const extra = FULL_DETAILS[base.id];
  const similar = SIMILAR_BY_TYPE[base.type].filter((entry) => entry.id !== base.id).slice(0, 12);
  const steamInfo = STEAM_STORE[base.id] ?? null;
  if (extra) return { ...base, ...extra, similar, steam: steamInfo };
  return {
    ...base,
    tagline: null,
    releaseDate: base.releaseYear ? `${base.releaseYear}-01-01` : null,
    runtimeMinutes: base.type === 'movie' ? 130 : base.type === 'tv' ? 50 : null,
    seasons: base.type === 'tv' ? 3 : null,
    episodes: base.type === 'tv' ? 28 : null,
    status: base.type === 'tv' ? 'Returning Series' : 'Released',
    companies:
      base.type === 'game'
        ? [{ name: 'Estúdio independente', role: 'developer', logoUrl: null }]
        : [company('Warner Bros. Pictures', 'production', 'zhD3hhtKB5qyv7ZeL4uLpNxgMVU.png')],
    platforms: base.type === 'game' ? ['PC (Microsoft Windows)', 'PlayStation 5'] : [],
    trailers: TRAILERS[base.id] ?? [],
    images: {
      backdrops: base.backdropUrl ? [base.backdropUrl] : [],
      posters: base.posterUrl ? [base.posterUrl] : [],
      screenshots: base.type === 'game' && base.backdropUrl ? [base.backdropUrl] : [],
    },
    websites: steamInfo ? [{ label: 'Steam', url: steamInfo.storeUrl }] : [],
    similar,
    steam: steamInfo,
  };
}
