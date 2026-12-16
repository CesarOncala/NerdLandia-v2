# NerdLândia v2 · Web

> Português primeiro · [English below](#english)

Front-end do NerdLândia v2: listas de filmes, séries, animes e jogos com dados do
TMDb e do IGDB. É o remake do projeto de 2021 (ASP.NET MVC), agora em Angular, com
foco em identidade visual: banners grandes, pôsteres, logos de produtoras e
publicadoras, sinopses e trailers.

## Como rodar

Requisitos: Node 24 LTS e npm 11.

```bash
cd web
npm ci
```

### Com dados simulados (sem API)

```bash
npm run start:mock
```

Abra http://localhost:4200. Um interceptor HTTP responde a todas as rotas de
`/api` seguindo o contrato, com latência artificial, validação e erros reais
(400/401/404/409). Os dados ficam no `localStorage` (`nl.mock-db`). Para voltar ao
estado inicial, limpe o armazenamento do site.

Existe uma conta de demonstração: na tela **Entrar**, use o botão
**Preencher conta demo** (ele só aparece no modo simulado). O selo **Demo** no
topo indica que o modo simulado está ativo.

A importação da Steam (em **Meu perfil**) também funciona no modo simulado: qualquer
nome ou link cria a lista "Biblioteca Steam" com jogos de exemplo. Para ver os
erros, use `privado` (perfil privado), `inexistente` (perfil não encontrado) ou
`indisponivel` (servidor sem chave da Steam).

### Com a API .NET

Suba a API em http://localhost:5180 e rode:

```bash
npm start
```

O `proxy.conf.json` encaminha `/api` para a API, então não há CORS no
desenvolvimento.

### Docker

```bash
docker build -t nerdlandia-web ./web
```

A imagem compila o app com Node e serve com nginx (fallback de SPA para
`index.html`). As chamadas a `/api/` vão para `http://api:8080`, o nome do
serviço da API no docker-compose.

## Scripts

| Script                 | O que faz                                             |
| ---------------------- | ----------------------------------------------------- |
| `npm start`            | Servidor de desenvolvimento apontando para a API real |
| `npm run start:mock`   | Servidor de desenvolvimento com o back-end simulado   |
| `npm run build`        | Build de produção em `dist/nerdlandia-web/browser`    |
| `npm test`             | Testes (Vitest) em execução única com cobertura       |
| `npm run test:watch`   | Testes em modo observação                             |
| `npm run lint`         | ESLint com angular-eslint (TypeScript e templates)    |
| `npm run format`       | Formata com Prettier                                  |
| `npm run format:check` | Verifica a formatação (usado no CI)                   |

## Testes

Vitest pelo builder de testes do Angular, com jsdom, TestBed e Testing Library.
Os testes priorizam o comportamento visto pelo usuário (papéis e rótulos
acessíveis). A cobertura é medida em `core/` e `shared/`, com mínimo de 80% de
linhas e funções. O relatório HTML fica em `coverage/`.

## Arquitetura

```
src/app/
  core/       modelos do contrato, serviços HTTP, autenticação, interceptors, utilitários
  shared/     componentes reutilizáveis (cards, trilhos, estrelas, diálogos, estados)
  layout/     casca do app: barra superior, menu lateral, busca, rodapé
  features/   telas carregadas sob demanda
    home/       destaque em carrossel e trilhos por tipo
    search/     busca com abas por tipo e rolagem infinita
    details/    página do título: banner, empresas, trailers, galeria
    lists/      listas do usuário e detalhe da lista
    profile/    perfil e estatísticas
    auth/       entrar e criar conta
  mock/       back-end simulado (só entra no build do modo mock)
```

- **Angular 22** standalone, zoneless, signals, novo control flow, `OnPush` em
  todos os componentes, `inject()`, rotas lazy e formulários reativos tipados.
- **Angular Material 22 (M3)** com tema escuro próprio a partir do roxo
  `#800080`. Fontes self-hosted (Inter e Material Symbols).
- **Estado de dados** com `rxResource` e signals. Não há store global: cada tela
  carrega o que precisa, e a sessão fica em um `AuthStore` com signals.
- **Erros** seguem `ProblemDetails`. Um interceptor mostra mensagens em pt-BR e
  trata o 401 de sessão expirada. Telas que tratam o erro por conta própria
  marcam a requisição com `silentErrors()`.
- **Imagens** passam pela diretiva `nlImg`, que troca imagens nulas ou quebradas
  por um placeholder local.

## Decisões

- **Mock por substituição de arquivo**: `environment.mock.ts` registra o
  interceptor simulado. O build de produção usa outro arquivo de ambiente, então
  o código do mock não entra no bundle final.
- **Trailers leves**: só a miniatura é carregada. O `iframe` do
  `youtube-nocookie.com` é criado depois do clique.
- **Acessibilidade**: link para pular ao conteúdo, foco visível, carrosséis
  operados por botões e sem atalhos globais de teclado, menu lateral com `inert`
  e foco preso quando aberto no celular, respeito a `prefers-reduced-motion`.
- **Steam**: jogos vendidos na Steam mostram preço em reais, desconto, avaliações
  (com as cores da Steam) e jogadores agora; cada parte some sozinha quando a API
  não a envia. A biblioteca pode ser importada pelo perfil.
- **Sinopse em inglês**: quando a API informa `overviewLanguage: "en"` (a tradução
  falhou), a tela de detalhes mostra o aviso "(em inglês)".
- **Mobile first**: o layout parte de 360 px e ganha o menu lateral fixo a partir
  de 1024 px.

Os dados de filmes e séries vêm do TMDb, e os de jogos, do IGDB. Este produto usa
a API do TMDb, mas não é endossado nem certificado pelo TMDb.

---

<a id="english"></a>

# English

Front end for NerdLândia v2, an app for keeping lists of movies, TV series, anime
and games, with data from TMDb and IGDB. It remakes a 2021 ASP.NET MVC project in
Angular, with a strong visual identity: large banners, posters, studio and
publisher logos, synopses and trailers.

## Running

You need Node 24 LTS and npm 11. Install dependencies first:

```bash
cd web
npm ci
```

- **Mock mode (no API needed):** run `npm run start:mock`, then open
  http://localhost:4200. An HTTP interceptor implements the whole `/api` contract
  in the browser, with simulated latency, validation and real error codes. Data
  persists in `localStorage`. To sign in, use the **Preencher conta demo** button
  on the sign-in page. The Steam import on the profile page works too; type
  `privado`, `inexistente` or `indisponivel` to see the private profile, not found
  and unconfigured server errors.
- **Against the .NET API:** start the API on http://localhost:5180 and run
  `npm start`. The dev proxy forwards `/api`.
- **Docker:** run `docker build -t nerdlandia-web ./web`. nginx serves the SPA and
  proxies `/api/` to `http://api:8080`.

## Quality

- `npm test` runs Vitest once with coverage. Coverage is enforced at 80% for
  `core/` and `shared/`.
- `npm run lint` runs angular-eslint.
- `npm run format:check` runs Prettier.

CI (`.github/workflows/web.yml`) runs all of these, then a production build.

## Architecture and decisions

The code is split into `core` (contract models, HTTP services, auth,
interceptors), `shared` (reusable UI), `layout` (app shell) and lazy-loaded
`features`. It uses standalone Angular 22 with zoneless change detection, signals
and `OnPush`, Material 3 with a custom dark purple theme, `rxResource` for data
loading, and error handling built around ProblemDetails.

The mock back end is wired in through an environment file replacement, so it
never ships in the production bundle. YouTube trailers load only after a click,
from `youtube-nocookie.com`. There are no global keyboard shortcuts: carousels
are driven by buttons.

---

Desenvolvido por César Henrique Alves Oncala
