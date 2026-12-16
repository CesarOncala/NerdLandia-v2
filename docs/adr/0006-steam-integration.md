# ADR 0006: Integração com a Steam

- Status: aceito
- Data: 2026-12-16

## Contexto

Os jogos vêm do IGDB, que informa o `appId` da Steam de cada jogo (`external_games` com `external_game_source = 1`; o antigo campo `category` foi substituído). O público quer ver preço em reais, avaliações e quantas pessoas estão jogando, e importar a própria biblioteca da Steam para uma lista.

A Steam tem duas famílias de endpoints:

- **Loja** (`store.steampowered.com/api/...`): públicos, sem chave, não documentados oficialmente, mas usados há anos por sites como SteamDB. Limite informal de ~200 requisições a cada 5 minutos por IP.
- **Steam Web API** (`api.steampowered.com`): documentada; alguns métodos são públicos (`GetNumberOfCurrentPlayers`, `IStoreBrowseService/GetItems`), os de perfil exigem uma chave gratuita (https://steamcommunity.com/dev/apikey).

## Decisão

**Dados da loja nos detalhes de um jogo (sem chave):**

- O mapper do IGDB pede `external_games` nos detalhes e garante um link "Steam" canônico (`https://store.steampowered.com/app/{appId}/`) em `websites`. O `appId` viaja nesse link: os detalhes ficam em cache serializado (HybridCache), e um campo oculto no DTO se perderia.
- O `SteamInfoService` (Application) faz três chamadas em paralelo, cada uma com cache próprio e falha isolada:
  - `appdetails?appids={id}&cc=br&l=brazilian`: `is_free`, `price_overview` (centavos → reais) e `short_description` (HTML removido);
  - `IStoreBrowseService/GetItems` com `include_reviews`: `summary_filtered` (rótulo em pt-BR, % positivo, total). O endpoint clássico `appreviews/{id}?json=1` hoje redireciona (302) para a página inicial da loja em qualquer combinação de parâmetros, por isso não é usado;
  - `ISteamUserStats/GetNumberOfCurrentPlayers`.
- Cache: loja e avaliações 6 h, jogadores 10 min. Falhas não entram no cache; respostas definitivas ("app não existe", "sem avaliações") entram.
- `steam` é `null` se a loja diz que o app não existe (`success: false`) ou se as três partes falharem; senão, cada parte que falhou vira `null`. A página de detalhes nunca falha por causa da Steam.
- Se a descrição curta da Steam estiver em português (a Steam cai para inglês quando não tem tradução; uma heurística de palavras comuns decide), ela substitui a sinopse do IGDB com `overviewLanguage: "pt"`, e o tradutor automático não é chamado para ela.
- Proteção: um limitador compartilhado (150 requisições por 5 min, janela deslizante, no máximo 4 simultâneas) falha rápido em vez de enfileirar; resiliência curta (4 s por tentativa, 1 retry, 6 s no total); conexão IPv4 primeiro, como os demais clientes.

**Importação da biblioteca (`POST /api/me/steam/import`, exige `Steam:ApiKey`):**

- Sem chave configurada: 503 `steam_not_configured`. A chave fica só em user-secrets ou variável de ambiente (`Steam__ApiKey`), nunca no repositório. Ela vai na query string (exigência da Steam); o log do HttpClientFactory omite a query string e as mensagens de erro nunca incluem a URL.
- Perfil: SteamID64, URL `/profiles/<id>`, URL `/id/<nome>` ou só o nome (resolvido com `ResolveVanityURL`). `GetPlayerSummaries` confirma que existe (404 se não) e se é público. Perfil privado ou lista de jogos privada (`GetOwnedGames` devolve `response` vazio): 409 `steam_profile_private`.
- `GetOwnedGames?include_appinfo=1&include_played_free_games=1`; os jogos são ordenados por horas jogadas e procurados no IGDB em lotes de 200 `appId`s por consulta a `external_games` (com pausa de 300 ms entre lotes, respeitando 4 req/s). Título, capa, banner e gêneros vêm dessa consulta (gêneros traduzidos); não há uma chamada de detalhes por jogo.
- Lista `kind = steam` ("Biblioteca Steam", com sufixo se o nome já existir), no máximo uma por usuário (índice único filtrado `ux_user_lists_owner_steam`). Reimportar atualiza a mesma lista: adiciona jogos novos até o limite de 1000 itens (mais jogados primeiro) e só atualiza `progress` (horas inteiras, arredondadas para baixo) dos que já estavam; status, nota e resenha do usuário ficam intactos. Jogos que saíram da biblioteca não são removidos.
- O SteamID64 resolvido fica no usuário (`AspNetUsers.SteamId`, anulável) e aparece em `User.steamId`.
- Rate limit de 3 importações por minuto por usuário (`RateLimiting:SteamImport`).

## Privacidade

Só dados públicos da Steam são lidos (perfil público, biblioteca pública). Guardamos apenas o SteamID64 e os jogos copiados para a lista; nome, avatar e demais dados do perfil não são armazenados.

## Consequências

- Os endpoints da loja podem mudar sem aviso (como já aconteceu com `appreviews`). Como cada parte falha isolada, a pior consequência é o bloco `steam` vir incompleto ou `null`; os testes de parsing usam respostas reais gravadas em `tests/Fixtures/steam` para detectar mudanças de formato quando elas forem regravadas.
- Sem chave da Steam a importação fica desligada, mas o resto funciona.
- A heurística de idioma pode errar em descrições muito curtas; nesse caso a sinopse do IGDB (traduzida) é mantida.
