# ADR 0003: Provedores de catálogo, resiliência e cache

- Status: aceito
- Data: 2026-12-16

## Contexto

Filmes e séries vêm do TMDb (v3); jogos vêm do IGDB (v4), que exige um token de app da Twitch (client credentials). No app antigo, a rede do dono tinha uma rota IPv6 quebrada até o TMDb e cada requisição travava até o timeout padrão de 100 s. Banners, capas, empresas, sinopses e trailers são o centro da experiência.

## Decisão

- Porta `ICatalogProvider` com duas implementações (`TmdbCatalogProvider`, `IgdbCatalogProvider`) e mapeadores puros (`TmdbMapper`, `IgdbMapper`) cobertos por testes com JSON gravado de respostas reais.
- TMDb: `language=pt-BR`. Se a sinopse ou o tagline vierem vazios, uma segunda chamada em `en-US` completa os detalhes; no trending, uma única chamada extra em `en-US` preenche as sinopses que faltam na página. Detalhes usam `append_to_response=videos,images,similar,recommendations,external_ids` com `include_image_language=pt,en,null` e `include_video_language=pt,en,null`. Tamanhos: posters `w500`, backdrops `w1280`, logos `w185`. Trailers: só YouTube, Trailer/Teaser, português primeiro. `similar` usa as recomendações do TMDb (melhores que "similar") e cai para "similar" se vier vazio.
- IGDB: consultas Apicalypse via POST. Capa `t_cover_big`, banner `t_1080p` (artwork, ou screenshot se não houver), screenshots `t_screenshot_big`, logos `t_logo_med`. Empresas desenvolvedoras primeiro, depois publicadoras. A busca filtra `game_type = (0,4,8,9,10,11)` (jogo principal, expansão independente, remake, remaster, expanded game e port) para tirar DLCs, bundles e mods.
- "Em alta" para jogos: `popularity_primitives` com `popularity_type = 3` ("Playing" do IGDB), configurável em `Igdb:TrendingPopularityType`. Comparamos com o tipo 1 ("Visits"), que trazia títulos obscuros; o tipo 3 devolve jogos reconhecíveis e atualizados (Minecraft, GTA V, Fortnite...). A ordem de popularidade é restaurada porque o IGDB devolve os jogos ordenados por id.
- Token da Twitch: `TwitchTokenProvider` singleton, guardado até 5 minutos antes de expirar (ou metade da vida útil, se for curta), com `SemaphoreSlim` para uma única renovação concorrente. Um `DelegatingHandler` adiciona `Client-ID` e `Bearer` e, em caso de 401, invalida o token e repete a chamada uma vez.
- Resiliência: `AddStandardResilienceHandler` com 10 s por tentativa, 2 retentativas com backoff, 25 s no total e circuit breaker. Handler primário `SocketsHttpHandler` com `ConnectCallback` que tenta endereços IPv4 antes de IPv6 (4 s por endereço) e `PooledConnectionLifetime` de 5 min.
- Cache com `HybridCache` (L1 em memória; um L2 distribuído pode ser plugado sem mudar código): trending 30 min, detalhes 6 h, busca 10 min, gêneros do TMDb 24 h. Falhas não são cacheadas.
- Degradação: se um provedor falha, `trending` e `search` devolvem o que os outros trouxeram e registram um warning; `details` (e adicionar item, que depende dos detalhes) devolve 503 ProblemDetails com `Retry-After`.

## Consequências

- O IGDB não tem textos em português: sinopses e gêneros de jogos ficam em inglês.
- Algumas sinopses de busca do TMDb podem vir `null` quando não existe tradução (o fallback em inglês é aplicado só em trending e detalhes, para não dobrar o número de chamadas por busca).
- Os testes de integração trocam o handler primário de cada cliente por fakes em memória: nenhuma chave nem rede é necessária.
