# NerdLândia v2: contrato da API

Fonte única de verdade entre a API (.NET, pasta `api/`) e o front (Angular, pasta `web/`).
Qualquer mudança aqui precisa ser refletida nos dois lados.

## Convenções

- Base: `/api`. JSON em camelCase. Datas em ISO 8601 UTC (`2026-12-16T18:00:00Z`).
- Erros: ProblemDetails (RFC 9457), `application/problem+json`. Erros de validação trazem `errors: { campo: [mensagens] }`.
- Autenticação: `Authorization: Bearer <accessToken>` (JWT). Endpoints de catálogo são públicos; listas, perfil e estatísticas exigem login.
- Portas de desenvolvimento: API em `http://localhost:5180`, front em `http://localhost:4200` com proxy de `/api` para a API.
- Imagens: a API sempre devolve URLs absolutas (TMDb `https://image.tmdb.org/t/p/...`, IGDB `https://images.igdb.com/igdb/image/upload/...`) ou `null`. O front mostra uma imagem padrão quando é `null` ou quando a imagem falha.

## Tipos

```ts
type MediaType = 'movie' | 'tv' | 'game';
type MediaSource = 'tmdb' | 'igdb';
// Identificador estável de um item do catálogo: "<type>:<sourceId>", ex.: "movie:155", "tv:1399", "game:1020"
type CatalogId = string;

interface CatalogItem {
  id: CatalogId;
  source: MediaSource;        // movie/tv -> tmdb, game -> igdb
  sourceId: number;
  type: MediaType;
  title: string;
  overview: string | null;    // sinopse (pt-BR quando existir; fallback inglês, traduzido automaticamente)
  overviewLanguage: string | null; // idioma final da sinopse: "pt" (original ou traduzida), "en" se a tradução falhou, null sem sinopse
  posterUrl: string | null;   // capa vertical (w500 / t_cover_big)
  backdropUrl: string | null; // banner horizontal (w1280 / t_screenshot_big ou artwork)
  releaseYear: number | null;
  rating: number | null;      // 0 a 10, uma casa decimal
  genres: string[];
}

interface Company {
  name: string;
  logoUrl: string | null;
  role: 'production' | 'developer' | 'publisher';
}

interface Trailer {
  name: string;
  youtubeKey: string;
  url: string;           // https://www.youtube.com/watch?v=<key>
  thumbnailUrl: string;  // https://i.ytimg.com/vi/<key>/hqdefault.jpg
}

interface CatalogDetails extends CatalogItem {
  tagline: string | null;
  releaseDate: string | null;      // yyyy-MM-dd
  runtimeMinutes: number | null;   // filmes; séries: duração média do episódio
  seasons: number | null;          // séries
  episodes: number | null;         // séries
  status: string | null;           // ex.: "Released", "Ended"
  companies: Company[];            // produtoras (TMDb) ou desenvolvedoras/publicadoras (IGDB)
  platforms: string[];             // jogos: plataformas; filmes/séries: [] 
  trailers: Trailer[];             // YouTube; pt-BR primeiro, depois en
  images: {
    backdrops: string[];           // banners (até 12)
    posters: string[];             // capas alternativas (até 12)
    screenshots: string[];         // jogos (até 12)
  };
  websites: { label: string; url: string }[]; // site oficial, Steam, Wikipedia...
  similar: CatalogItem[];          // até 12
  steam: SteamInfo | null;         // só jogos com versão na Steam; null para filmes/séries ou se a Steam falhar
}

// Dados da loja Steam (Brasil). Cada parte pode faltar sem invalidar o resto.
interface SteamInfo {
  appId: number;
  storeUrl: string;                // https://store.steampowered.com/app/{appId}/
  isFree: boolean;
  price: {
    currency: string;              // "BRL"
    initial: number;               // em reais, ex.: 199.9
    final: number;                 // preço atual com desconto
    discountPercent: number;       // 0 a 100
  } | null;                        // null se gratuito, sem preço no Brasil ou indisponível
  reviews: {
    summary: string;               // texto da Steam em pt-BR, ex.: "Muito positivas"
    positivePercent: number;       // 0 a 100
    total: number;
  } | null;
  currentPlayers: number | null;   // jogando agora
}

interface Paged<T> { items: T[]; page: number; hasMore: boolean; }

interface User { id: string; displayName: string; email: string; avatarUrl: string | null; createdAt: string; steamId: string | null; } // steamId: última conta Steam importada
interface AuthResponse { accessToken: string; expiresAt: string; user: User; }

type ListItemStatus = 'planned' | 'inProgress' | 'completed' | 'onHold' | 'dropped';

interface UserListSummary {
  id: string;
  name: string;
  description: string | null;
  kind: 'favorites' | 'custom' | 'steam';  // todo usuário nasce com "Favoritos" (kind=favorites, não pode ser apagada)
  itemCount: number;
  coverUrls: string[];            // até 4 posters, para a colagem da capa
  updatedAt: string;
}

interface ListItem {
  id: string;
  catalogId: CatalogId;
  type: MediaType;
  title: string;                  // cópia no momento em que foi adicionado
  posterUrl: string | null;
  backdropUrl: string | null;
  releaseYear: number | null;
  status: ListItemStatus;
  rating: number | null;          // 1 a 5 estrelas
  review: string | null;          // até 2000 caracteres
  progress: number | null;        // episódios vistos / horas jogadas, >= 0
  addedAt: string;
  updatedAt: string;
}

interface UserListDetails extends UserListSummary { items: ListItem[]; }

interface Membership { listId: string; listName: string; itemId: string; status: ListItemStatus; }

interface UserStats {
  totalItems: number;
  byStatus: Record<ListItemStatus, number>;
  byType: Record<MediaType, number>;
  topGenres: { name: string; count: number }[]; // até 8
  averageRating: number | null;
  recentlyUpdated: ListItem[];                  // até 6
}
```

## Endpoints

### Autenticação e perfil

| Método | Rota | Corpo | Resposta |
|---|---|---|---|
| POST | `/api/auth/register` | `{ displayName, email, password }` | 201 `AuthResponse` (cria também a lista "Favoritos") |
| POST | `/api/auth/login` | `{ email, password }` | 200 `AuthResponse`; 401 se inválido |
| GET | `/api/me` | | 200 `User` |
| PUT | `/api/me` | `{ displayName, avatarUrl }` | 200 `User` |
| GET | `/api/me/stats` | | 200 `UserStats` |

Regras: displayName 2 a 60 caracteres; senha com pelo menos 8 caracteres, uma letra e um número; e-mail único (409 se já existir).

### Catálogo (público)

| Método | Rota | Resposta |
|---|---|---|
| GET | `/api/catalog/trending?type=all\|movie\|tv\|game` | 200 `{ items: CatalogItem[] }` (até 20 por tipo; `all` intercala os três) |
| GET | `/api/catalog/search?q=texto&type=all\|movie\|tv\|game&page=1` | 200 `Paged<CatalogItem>`; `q` com 2 a 100 caracteres |
| GET | `/api/catalog/{type}/{sourceId}` | 200 `CatalogDetails`; 404 se não existir |
| GET | `/api/catalog/{type}/{sourceId}/membership` | 200 `Membership[]` (exige login) |

Textos em inglês (sinopses e gêneros do IGDB, sinopses do TMDb sem versão pt-BR) são traduzidos automaticamente para português (ver ADR 0005). Se a tradução falhar, o texto original é devolvido e `overviewLanguage` fica `"en"`; a requisição nunca falha por causa disso.

Se o TMDb ou o IGDB estiverem fora do ar, `trending` e `search` devolvem só o que conseguiram (nunca 500 por causa de um provedor); `details` devolve 503 ProblemDetails.

Jogos com versão na Steam (o IGDB informa o `appId`) recebem `steam` em `details`. Quando a Steam tem descrição em pt-BR, ela substitui a sinopse traduzida automaticamente (`overviewLanguage: "pt"`). Cache: loja e avaliações 6 h, jogadores agora 10 min. Falha da Steam nunca derruba a página: `steam` vem `null` ou com partes `null`.

### Steam (exige login)

| Método | Rota | Corpo | Resposta |
|---|---|---|---|
| POST | `/api/me/steam/import` | `{ profile }` | 200 `SteamImportResult`; 400 perfil inválido (`errors.profile`); 404 perfil não encontrado; 409 `code: steam_profile_private`; 503 `code: steam_not_configured` sem chave |

`profile` aceita SteamID64 (`7656119...`), URL `steamcommunity.com/profiles/<id>` ou `/id/<nome>`, ou só o nome personalizado.

```ts
interface SteamImportResult {
  listId: string;           // lista "Biblioteca Steam" (kind = 'steam'), criada na primeira importação
  steamId: string;          // SteamID64 resolvido
  totalGames: number;       // jogos na conta
  imported: number;         // itens novos na lista
  updated: number;          // itens que já estavam e tiveram horas atualizadas
  unmatched: number;        // jogos sem correspondência no IGDB
}
```

Regras: reimportar atualiza a mesma lista (não duplica). Itens importados ficam com `status` `inProgress` se o jogo tem horas jogadas e `planned` se não tem; `progress` recebe as horas jogadas (número inteiro, arredondado para baixo). Status, nota e review editados pelo usuário não são sobrescritos numa reimportação (só `progress`). Respeita o limite de 1000 itens por lista (os mais jogados primeiro). Exige `Steam:ApiKey` configurada no servidor.

### Listas (exige login; o usuário só enxerga as próprias)

| Método | Rota | Corpo | Resposta |
|---|---|---|---|
| GET | `/api/lists` | | 200 `UserListSummary[]` (Favoritos primeiro, depois por `updatedAt` desc) |
| POST | `/api/lists` | `{ name, description }` | 201 `UserListSummary` |
| GET | `/api/lists/{listId}` | | 200 `UserListDetails`; 404 se não for do usuário |
| PUT | `/api/lists/{listId}` | `{ name, description }` | 200 `UserListSummary` |
| DELETE | `/api/lists/{listId}` | | 204; 409 se for a lista Favoritos |
| POST | `/api/lists/{listId}/items` | `{ catalogId, status? }` | 201 `ListItem` (a API busca título e imagens no catálogo); 409 se já estiver na lista |
| PATCH | `/api/lists/{listId}/items/{itemId}` | `{ status?, rating?, review?, progress? }` | 200 `ListItem` |
| DELETE | `/api/lists/{listId}/items/{itemId}` | | 204 |

Regras: nome da lista 1 a 60 caracteres e único por usuário; descrição até 280; no máximo 50 listas por usuário e 1000 itens por lista. `status` padrão: `planned`.

### Saúde

`GET /health` responde 200 quando a API e o banco estão no ar.
