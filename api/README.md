# NerdLândia API

Production / Produção: https://nerdlandia-api.onrender.com ([health](https://nerdlandia-api.onrender.com/health)) · deploy: [docs/deploy.md](../docs/deploy.md)

[Português](#português) | [English](#english)

---

## Português

API .NET 10 do NerdLândia v2: listas de filmes, séries/animes e jogos com dados do [TMDb](https://www.themoviedb.org/) e do [IGDB](https://www.igdb.com/) (autenticado pela Twitch). Mostra capas, banners, empresas (produtoras, desenvolvedoras e publicadoras), sinopses e trailers.

O contrato com o front Angular está em [`docs/api-contract.md`](../docs/api-contract.md). As decisões de arquitetura estão em [`docs/adr`](../docs/adr).

### Pré-requisitos

- .NET SDK 10 (veja `global.json`)
- Docker (PostgreSQL local e testes de integração)
- Chave da API v3 do TMDb e um app da Twitch (Client ID e Client Secret) para o IGDB

### Rodando com Docker Compose (API + PostgreSQL)

Na raiz do repositório:

```bash
cp api/.env.example .env      # preencha JWT_KEY, TMDB_API_KEY, IGDB_CLIENT_ID e IGDB_CLIENT_SECRET
docker compose up -d --build
curl http://localhost:5180/health
```

- API em `http://localhost:5180`, PostgreSQL em `localhost:5432` (volume `pgdata`).
- As migrations são aplicadas na inicialização (`MIGRATE_ON_STARTUP=true`, padrão do compose).
- `docker compose down` para parar (`down -v` também apaga o banco).

### Rodando localmente (dotnet run)

1. Suba só o banco: `docker compose up -d postgres` (a connection string de `appsettings.Development.json` já aponta para ele).
2. Configure os segredos com `dotnet user-secrets` (ficam fora do repositório):

   ```bash
   cd api
   dotnet user-secrets --project src/NerdLandia.Api set "Tmdb:ApiKey" "<sua-chave-tmdb>"
   dotnet user-secrets --project src/NerdLandia.Api set "Igdb:ClientId" "<twitch-client-id>"
   dotnet user-secrets --project src/NerdLandia.Api set "Igdb:ClientSecret" "<twitch-client-secret>"
   dotnet user-secrets --project src/NerdLandia.Api set "Jwt:Key" "<pelo-menos-32-caracteres-aleatorios>"
   # opcional, só para importar bibliotecas da Steam:
   dotnet user-secrets --project src/NerdLandia.Api set "Steam:ApiKey" "<sua-chave-steam>"
   ```

   Também funciona com variáveis de ambiente (`Tmdb__ApiKey`, `Igdb__ClientId`, `Igdb__ClientSecret`, `Steam__ApiKey`, `Jwt__Key`, `ConnectionStrings__Default`).

   A chave da Steam é gratuita: entre com sua conta Steam em https://steamcommunity.com/dev/apikey, informe um domínio (pode ser `localhost`) e copie a chave. Sem ela, tudo funciona, menos a importação (503 `steam_not_configured`).
3. `dotnet run --project src/NerdLandia.Api` e abra `http://localhost:5180/scalar` (documentação interativa; o OpenAPI fica em `/openapi/v1.json`, só em Development).

Em Development as migrations rodam sozinhas na inicialização. A API não sobe se faltar alguma chave obrigatória (validação de Options na inicialização), com uma mensagem dizendo qual.

### Testes

```bash
cd api
dotnet test NerdLandia.slnx                                  # unitários + integração
dotnet test tests/NerdLandia.UnitTests                       # só unitários (sem Docker)
dotnet test NerdLandia.slnx --settings coverage.runsettings --results-directory TestResults
dotnet tool restore
dotnet reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"TextSummary;Html"
```

- **Unitários** (`tests/NerdLandia.UnitTests`, xUnit v3 + Shouldly): regras de domínio, validadores, estatísticas, agregação do catálogo (cache e degradação), mapeadores do TMDb/IGDB com respostas reais gravadas em `tests/Fixtures`, cache do token da Twitch, retry em 401, ordenação IPv4/IPv6 e o parsing das respostas da Steam (preço, avaliações, jogadores, perfis), também gravadas de verdade quando não exigem chave.
- **Integração** (`tests/NerdLandia.IntegrationTests`): `WebApplicationFactory` contra um PostgreSQL real via Testcontainers, com TMDb/IGDB/Twitch/Steam substituídos por handlers HTTP falsos (sem rede e sem chaves). Cobre autenticação, Steam (detalhes e importação), listas e itens, isolamento entre usuários, conflitos, validação, catálogo, queda de provedores, rate limiting, CORS, OpenAPI e `/health`.

### Migrations

```bash
cd api
dotnet tool restore
dotnet ef migrations add <Nome> --project src/NerdLandia.Infrastructure --startup-project src/NerdLandia.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations has-pending-model-changes --project src/NerdLandia.Infrastructure --startup-project src/NerdLandia.Infrastructure
```

A aplicação automática na inicialização é controlada por `Database:MigrateOnStartup` (ligada em Development e no compose). Fora disso, aplique com `dotnet ef database update` ou um migration bundle no deploy.

### Arquitetura

```
api/
├── src/
│   ├── NerdLandia.Domain           entidades e regras (CatalogId, UserList, ListItem)
│   ├── NerdLandia.Application      casos de uso, DTOs do contrato, validação, portas
│   ├── NerdLandia.Infrastructure   EF Core/PostgreSQL, Identity, JWT, clientes TMDb e IGDB
│   └── NerdLandia.Api              minimal APIs, ProblemDetails, auth, CORS, rate limit, OpenAPI
└── tests/
    ├── Fixtures                    respostas reais (reduzidas) do TMDb e do IGDB
    ├── Shared                      fake HTTP backend usado pelos dois projetos de teste
    ├── NerdLandia.UnitTests
    └── NerdLandia.IntegrationTests
```

Pontos principais:

- **Erros**: sempre ProblemDetails (RFC 9457). Validação devolve 400 com `errors: { campo: [mensagens] }`; conflitos devolvem 409 com `code` (`email_taken`, `list_name_taken`, `item_already_in_list`, `favorites_cannot_be_deleted`, `list_limit_reached`, `item_limit_reached`, `steam_profile_private`); serviços opcionais indisponíveis devolvem 503 com `code` (`steam_not_configured`, `steam_unavailable`).
- **Catálogo**: cache com `HybridCache` (trending 30 min, detalhes 6 h, busca 10 min). Se um provedor cai, trending e busca devolvem o que os outros trouxeram; detalhes devolvem 503.
- **Tradução**: sinopses e gêneros em inglês (IGDB e fallbacks do TMDb) são traduzidos para português pelo endpoint público `gtx` do Google Tradutor, com cache de 30 dias e no máximo 4 chamadas simultâneas. Se a tradução falhar, o texto original é mantido. É um endpoint não oficial: veja a [ADR 0005](../docs/adr/0005-machine-translation.md) e desligue com `Translation:Enabled=false` se precisar.
- **Steam**: jogos vendidos na Steam ganham `steam` nos detalhes (preço em reais, avaliações em pt-BR e jogadores agora), e a descrição em português da Steam substitui a sinopse traduzida. Endpoints públicos da loja, sem chave, com cache (6 h / 10 min) e falha isolada por parte. `POST /api/me/steam/import` importa a biblioteca pública para a lista "Biblioteca Steam" e precisa de `Steam:ApiKey`. Veja a [ADR 0006](../docs/adr/0006-steam-integration.md).
- **Rede**: resiliência padrão do `Microsoft.Extensions.Http.Resilience` (10 s por tentativa) e conexão que tenta IPv4 antes de IPv6.
- **Segurança**: JWT bearer, Identity com bloqueio após 5 tentativas, rate limiting em `/api/auth/*`, CORS para `http://localhost:4200`, container rodando como usuário não-root.

### Configuração

| Chave | Descrição | Padrão |
|---|---|---|
| `ConnectionStrings:Default` | PostgreSQL | Development: banco do compose |
| `Database:MigrateOnStartup` | aplica migrations ao iniciar | `false` (Development: `true`) |
| `Jwt:Key` / `Jwt:Issuer` / `Jwt:Audience` / `Jwt:AccessTokenMinutes` | token de acesso | key obrigatória (>= 32 caracteres), 1440 min |
| `Tmdb:ApiKey` | chave v3 do TMDb | obrigatória |
| `Igdb:ClientId` / `Igdb:ClientSecret` | app da Twitch | obrigatórias |
| `Igdb:TrendingPopularityType` | tipo de popularidade do IGDB usado em "em alta" | `3` (Playing) |
| `Translation:Enabled` / `Provider` / `TargetLanguage` / `CacheDuration` | tradução automática | `true` / `GoogleGtx` / `pt` / 30 dias |
| `Steam:ApiKey` | chave da Steam Web API (só para a importação) | vazia (importação desligada) |
| `Steam:CountryCode` / `Language` | loja consultada | `br` / `brazilian` |
| `Steam:StoreCacheDuration` / `PlayersCacheDuration` | cache dos dados da loja | `06:00:00` / `00:10:00` |
| `CatalogCache:Trending` / `Search` / `Details` | duração do cache | `00:30:00` / `00:10:00` / `06:00:00` |
| `Cors:AllowedOrigins` | origens do front | `["http://localhost:4200"]` |
| `RateLimiting:Auth:PermitLimit` / `WindowSeconds` | limite em `/api/auth/*` por IP | `10` por `60` s |
| `RateLimiting:SteamImport:PermitLimit` / `WindowSeconds` | importações da Steam por usuário | `3` por `60` s |

### Decisões

- [ADR 0001: Clean Architecture](../docs/adr/0001-clean-architecture.md)
- [ADR 0002: PostgreSQL e Testcontainers](../docs/adr/0002-postgres-and-testcontainers.md)
- [ADR 0003: Provedores de catálogo, resiliência e cache](../docs/adr/0003-catalog-providers-resilience-and-cache.md)
- [ADR 0004: Autenticação com Identity e JWT](../docs/adr/0004-auth-jwt-identity.md)
- [ADR 0005: Tradução automática](../docs/adr/0005-machine-translation.md)
- [ADR 0006: Integração com a Steam](../docs/adr/0006-steam-integration.md)

---

## English

.NET 10 API for NerdLândia v2: lists of movies, TV series/anime and games backed by [TMDb](https://www.themoviedb.org/) and [IGDB](https://www.igdb.com/) (authenticated through Twitch). It serves posters, banners, companies (production, developers, publishers), synopses and trailers.

The contract shared with the Angular front-end lives in [`docs/api-contract.md`](../docs/api-contract.md); architecture decisions are in [`docs/adr`](../docs/adr) (written in Portuguese).

### Requirements

- .NET SDK 10 (see `global.json`)
- Docker (local PostgreSQL and integration tests)
- A TMDb v3 API key and a Twitch application (Client ID and Client Secret) for IGDB

### Run with Docker Compose (API + PostgreSQL)

From the repository root:

```bash
cp api/.env.example .env      # fill in JWT_KEY, TMDB_API_KEY, IGDB_CLIENT_ID and IGDB_CLIENT_SECRET
docker compose up -d --build
curl http://localhost:5180/health
```

The API listens on `http://localhost:5180` and PostgreSQL on `localhost:5432` (volume `pgdata`). Migrations are applied at startup (`MIGRATE_ON_STARTUP=true` by default in compose). Stop with `docker compose down` (`down -v` also drops the database).

### Run locally (dotnet run)

1. Start only the database: `docker compose up -d postgres` (`appsettings.Development.json` already points to it).
2. Store the secrets with `dotnet user-secrets` (kept outside the repository):

   ```bash
   cd api
   dotnet user-secrets --project src/NerdLandia.Api set "Tmdb:ApiKey" "<tmdb-key>"
   dotnet user-secrets --project src/NerdLandia.Api set "Igdb:ClientId" "<twitch-client-id>"
   dotnet user-secrets --project src/NerdLandia.Api set "Igdb:ClientSecret" "<twitch-client-secret>"
   dotnet user-secrets --project src/NerdLandia.Api set "Jwt:Key" "<at-least-32-random-characters>"
   # optional, only needed to import Steam libraries:
   dotnet user-secrets --project src/NerdLandia.Api set "Steam:ApiKey" "<steam-key>"
   ```

   Environment variables work too (`Tmdb__ApiKey`, `Igdb__ClientId`, `Igdb__ClientSecret`, `Steam__ApiKey`, `Jwt__Key`, `ConnectionStrings__Default`).

   The Steam key is free: sign in with your Steam account at https://steamcommunity.com/dev/apikey, enter a domain (`localhost` is fine) and copy the key. Without it everything works except the library import (503 `steam_not_configured`).
3. `dotnet run --project src/NerdLandia.Api`, then open `http://localhost:5180/scalar` (interactive docs; OpenAPI at `/openapi/v1.json`, Development only).

Migrations run automatically at startup in Development. The API refuses to start when a required secret is missing (options are validated on start) and says which one.

### Tests

```bash
cd api
dotnet test NerdLandia.slnx                                  # unit + integration
dotnet test tests/NerdLandia.UnitTests                       # unit only (no Docker needed)
dotnet test NerdLandia.slnx --settings coverage.runsettings --results-directory TestResults
dotnet tool restore
dotnet reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"TextSummary;Html"
```

- **Unit** (xUnit v3 + Shouldly): domain rules, validators, stats, catalog aggregation (cache and graceful degradation), TMDb/IGDB mappers against recorded real responses in `tests/Fixtures`, Twitch token caching, 401 retry, IPv4/IPv6 ordering and Steam response parsing (price, reviews, players, profiles).
- **Integration**: `WebApplicationFactory` against a real PostgreSQL started by Testcontainers; TMDb/IGDB/Twitch/Steam are replaced with in-memory HTTP handlers (no network, no keys), including Steam details and import (idempotent re-import, private profiles, 1000-item cap).

### Migrations

See the commands in the Portuguese section. Startup migration is controlled by `Database:MigrateOnStartup` (on in Development and in compose); elsewhere apply them with `dotnet ef database update` or a migration bundle.

### Architecture and decisions

English synopses and genres (IGDB, TMDb English fallbacks) are machine-translated to Portuguese through Google Translate's public `gtx` endpoint, cached for 30 days with at most 4 concurrent calls; on any failure the original text is kept and `overviewLanguage` stays `"en"`. The endpoint is unofficial and unauthenticated (it may rate-limit or change); ADR 0005 explains how to switch to the Cloud Translation API behind the same interface, and `Translation:Enabled=false` turns it off.

Games sold on Steam get a `steam` block in their details (BRL price, pt-BR review summary, current players), and Steam's Portuguese description replaces the machine-translated synopsis. It uses Steam's public store endpoints (no key), cached 6 h (store, reviews) and 10 min (players), each part failing on its own so the page never breaks. `POST /api/me/steam/import` copies a public Steam library into the "Biblioteca Steam" list (most played first, up to 1000 items; re-imports only refresh hours played) and needs `Steam:ApiKey`; it is rate-limited to 3 imports per minute per user. See ADR 0006.

Four projects with dependencies pointing inwards (Domain, Application, Infrastructure, Api), ProblemDetails for every error, `HybridCache` for catalog data, the standard resilience handler with an IPv4-first connect callback, Identity + JWT, rate limiting on auth endpoints and a non-root container. Details and trade-offs are in the ADRs linked above.

---

Desenvolvido por César Henrique Alves Oncala
