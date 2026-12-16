# Deploy gratuito: Neon + Render + Vercel

| Parte | Serviço | Arquivo |
|---|---|---|
| Banco PostgreSQL | [Neon](https://neon.tech) (gratuito, não expira) | — |
| API .NET (Docker) | [Render](https://render.com) (plano gratuito) | [`render.yaml`](../render.yaml) |
| Front Angular | [Vercel](https://vercel.com) | [`web/vercel.json`](../web/vercel.json) |

O navegador só fala com a Vercel. A Vercel repassa `/api/*` para a API no Render (rewrite em `web/vercel.json`), então front e API ficam na mesma origem e não é preciso configurar CORS.

## 1. Neon (banco)
1. Crie um projeto na região **AWS US East 1 (N. Virginia)**, a mesma do Render, para a API e o banco ficarem perto.
2. Em **Connect**, copie a connection string (`postgresql://...?sslmode=require...`). A API aceita esse formato direto.
3. As tabelas são criadas pela própria API no primeiro deploy (migrations automáticas).

## 2. Render (API)
1. **New → Blueprint**, escolha o repositório `NerdLandia-v2`. O Render lê o `render.yaml`.
2. Preencha os valores pedidos:
   - `ConnectionStrings__Default`: a connection string do Neon
   - `Tmdb__ApiKey`, `Igdb__ClientId`, `Igdb__ClientSecret`: suas chaves
   - `Steam__ApiKey`: opcional (importação da biblioteca Steam); pode deixar vazio
   - `Cors__AllowedOrigins__0`: a URL da Vercel (ex.: `https://nerdlandia.vercel.app`); só é usada se alguém chamar a API direto do navegador
   - `Jwt__Key` é gerada pelo Render.
3. Depois do deploy, abra `https://<seu-servico>.onrender.com/health`: deve responder `Healthy`.

O serviço gratuito dorme após 15 minutos sem uso e leva cerca de 1 minuto para acordar. O workflow [`keep-warm`](../.github/workflows/keep-warm.yml) evita isso durante o dia: em **Settings → Secrets and variables → Actions → Variables** do GitHub, crie `API_HEALTH_URL` com a URL do `/health`.

## 3. Vercel (front)
1. **Add New → Project**, importe o repositório e defina **Root Directory = `web`**. O resto vem do `web/vercel.json`.
2. Se o Render deu outro nome ao serviço, troque `nerdlandia-api.onrender.com` em `web/vercel.json` pela URL certa e faça commit.
3. Deploy. A Vercel publica de novo a cada push no `master`.

## English summary
Neon hosts PostgreSQL, Render runs the API from `render.yaml` (Docker, free plan; secrets are entered in the Render dashboard), and Vercel serves the Angular app from `web/` and proxies `/api/*` to Render (`web/vercel.json`), so everything is same-origin. The API accepts Neon's `postgresql://` URL, runs migrations on startup and, with `Proxy__TrustForwardedHeaders=true`, rate-limits by the real client IP. Set the `API_HEALTH_URL` repository variable to keep the free Render instance warm.
