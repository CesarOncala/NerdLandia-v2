# NerdLândia v2

[![API](https://github.com/CesarOncala/NerdLandia-v2/actions/workflows/api.yml/badge.svg)](https://github.com/CesarOncala/NerdLandia-v2/actions/workflows/api.yml)
[![Web](https://github.com/CesarOncala/NerdLandia-v2/actions/workflows/web.yml/badge.svg)](https://github.com/CesarOncala/NerdLandia-v2/actions/workflows/web.yml)

**🌐 [nerdlandia-v2.vercel.app](https://nerdlandia-v2.vercel.app)**

🇧🇷 [Português](#português) · 🇺🇸 [English](#english)

## Português

Suas listas de filmes, séries, animes e jogos em um só lugar. Remake do [NerdLândia original](https://github.com/CesarOncala/NerdLandia), que fiz na PUC Minas em 2021 com ASP.NET MVC. Esta versão tem front em **Angular 22** e API em **.NET 10**, com arquitetura em camadas e testes automatizados.

> No ar em **https://nerdlandia-v2.vercel.app** (front na Vercel, API no Render, banco no Neon). A API dorme quando fica parada; o primeiro acesso pode levar até um minuto.

### O que dá para fazer
- **Descobrir:** destaques da semana com banners, trilhos de filmes, séries e jogos em alta, e busca unificada no TMDb (filmes e séries) e no IGDB (jogos).
- **Ver detalhes:** sinopse, banner e capa, galeria com lightbox, trailers do YouTube, produtoras, desenvolvedoras e publicadoras com logo, plataformas, links e títulos semelhantes.
- **Steam:** preço em reais com desconto, avaliações dos jogadores, quantos estão jogando agora e a sinopse oficial em português. Também importa a sua biblioteca da Steam para uma lista, com as horas jogadas.
- **Listas:** Favoritos e listas próprias, com status (planejado, em andamento, concluído...), nota de 1 a 5, review e progresso.
- **Perfil:** estatísticas por tipo, status e gênero.
- **Tudo em português:** textos que só existem em inglês são traduzidos automaticamente, e os gêneros de jogos usam uma tabela fixa.

### Arquitetura
```
web/  Angular 22 + Angular Material, signals, zoneless, Vitest
api/  .NET 10, minimal APIs, Clean Architecture (Domain, Application, Infrastructure, Api)
      EF Core + PostgreSQL, Identity + JWT, HybridCache, resiliência com Polly
      xUnit: testes unitários + integração com Testcontainers (PostgreSQL real)
docs/ contrato da API e ADRs (decisões de arquitetura)
```
- [Contrato da API](docs/api-contract.md)
- Decisões: [camadas](docs/adr/0001-clean-architecture.md), [PostgreSQL e Testcontainers](docs/adr/0002-postgres-and-testcontainers.md), [provedores, resiliência e cache](docs/adr/0003-catalog-providers-resilience-and-cache.md), [autenticação](docs/adr/0004-auth-jwt-identity.md), [tradução](docs/adr/0005-machine-translation.md), [Steam](docs/adr/0006-steam-integration.md)
- Detalhes de cada parte: [api/README.md](api/README.md) e [web/README.md](web/README.md)

### Como rodar
Requisitos: Docker. Chaves gratuitas do [TMDb](https://www.themoviedb.org/settings/api) e da [Twitch/IGDB](https://dev.twitch.tv/console/apps). A chave da [Steam Web API](https://steamcommunity.com/dev/apikey) é opcional e só é usada para importar a biblioteca.

```bash
cp api/.env.example .env   # preencha as chaves
docker compose up -d --build
```
- Site: http://localhost:4200
- API: http://localhost:5180 (saúde em `/health`)

Para rodar só o front, sem API nem chaves, com dados simulados: `cd web && npm ci && npm run start:mock`.

Para publicar de graça (Neon + Render + Vercel), veja o [guia de deploy](docs/deploy.md).

### Testes
```bash
cd api && dotnet test           # unitários + integração (precisa do Docker)
cd web && npm ci && npm test    # Vitest com cobertura
```

Desenvolvido por **César Henrique Alves Oncala**.

Este produto usa a API do TMDb, mas não é endossado nem certificado pelo TMDb. Dados de jogos fornecidos pelo IGDB. Não é afiliado à Valve nem à Steam.

## English

Your movie, series, anime and game lists in one place. A remake of the [original NerdLândia](https://github.com/CesarOncala/NerdLandia), which I built at PUC Minas in 2021 with ASP.NET MVC. This version has an **Angular 22** front end and a **.NET 10** API, with a layered architecture and automated tests.

> Live at **https://nerdlandia-v2.vercel.app** (front end on Vercel, API on Render, database on Neon). The API sleeps when idle, so the first request can take up to a minute.

### Features
- **Discover:** weekly highlights with banners, trending movie, series and game rails, and one search across TMDb (movies and series) and IGDB (games).
- **Details:** synopsis, banner and cover, gallery with lightbox, YouTube trailers, production companies, developers and publishers with logos, platforms, links and similar titles.
- **Steam:** price in BRL with discounts, player reviews, players online now and the official Portuguese description. It can also import your Steam library into a list, with hours played.
- **Lists:** Favorites and custom lists, with status (planned, in progress, completed...), 1–5 rating, review and progress.
- **Profile:** stats by type, status and genre.
- **All in Portuguese:** English-only texts are machine-translated, and game genres use a fixed table.

### Architecture
```
web/  Angular 22 + Angular Material, signals, zoneless, Vitest
api/  .NET 10, minimal APIs, Clean Architecture (Domain, Application, Infrastructure, Api)
      EF Core + PostgreSQL, Identity + JWT, HybridCache, Polly resilience
      xUnit: unit tests + integration tests with Testcontainers (real PostgreSQL)
docs/ API contract and ADRs (architecture decisions)
```
See the [API contract](docs/api-contract.md), the [ADRs](docs/adr) and the [api](api/README.md) and [web](web/README.md) READMEs.

### Running it
Requirements: Docker. Free keys from [TMDb](https://www.themoviedb.org/settings/api) and [Twitch/IGDB](https://dev.twitch.tv/console/apps). A [Steam Web API](https://steamcommunity.com/dev/apikey) key is optional and only used for library import.

```bash
cp api/.env.example .env   # fill in the keys
docker compose up -d --build
```
- Site: http://localhost:4200
- API: http://localhost:5180 (health at `/health`)

To run only the front end with simulated data, no API or keys needed: `cd web && npm ci && npm run start:mock`.

To deploy for free (Neon + Render + Vercel), see the [deploy guide](docs/deploy.md).

### Tests
```bash
cd api && dotnet test           # unit + integration (needs Docker)
cd web && npm ci && npm test    # Vitest with coverage
```

Built by **César Henrique Alves Oncala**.

This product uses the TMDb API but is not endorsed or certified by TMDb. Game data provided by IGDB. Not affiliated with Valve or Steam.
