# ADR 0005: Tradução automática de textos do catálogo

- Status: aceito
- Data: 2026-12-16

## Contexto

O IGDB só tem textos em inglês (sinopses e gêneros), e o TMDb às vezes só tem a sinopse em inglês (o fallback `en-US` da ADR 0003). O público do NerdLândia lê em português. O app antigo do dono (Pokédex em React Native) já traduzia com o pacote npm `translate-google-api`.

## Decisão

- Porta `ITextTranslator` na Application; o `CatalogTranslator` decide o que traduzir:
  - sinopses cujo `overviewLanguage` não é o idioma de destino (todas as do IGDB e os fallbacks em inglês do TMDb);
  - gêneros do IGDB.
- Implementação `GoogleTranslateClient` (Infrastructure) usando o mesmo endpoint do pacote npm: `https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=pt&dt=t`. O texto vai no corpo de um POST form-encoded (`q=`): sem limite de tamanho de URL e sem texto nas URLs registradas em log.
- A resposta é um array aninhado: o elemento 0 traz os segmentos (o primeiro item de cada um é o texto traduzido, que concatenamos) e o elemento 2 traz o idioma detectado. Se o idioma detectado já for o de destino, mantemos o original.
- Textos longos são divididos em blocos de até 4500 caracteres (quebra de parágrafo, depois fim de frase, depois espaço).
- Cache no `HybridCache` com chave `translate:<idioma>:<sha256(texto)>` e validade de 30 dias. Cada texto distinto é traduzido uma única vez, independentemente de qual tela o pediu.
- Proteções:
  - no máximo 4 chamadas simultâneas (semáforo compartilhado);
  - resiliência com 5 s por tentativa, 1 retentativa e 8 s no total;
  - qualquer falha (429, timeout, JSON inesperado) devolve o texto original e registra um warning, sem derrubar a requisição;
  - falhas não são cacheadas.
- O campo aditivo `overviewLanguage` informa o idioma final da sinopse (`"pt"` após traduzir; `"en"` se a tradução falhou; `null` sem sinopse).
- Configuração: `Translation:Enabled` (padrão `true`), `Translation:Provider` (`GoogleGtx`), `Translation:TargetLanguage` (`pt`) e `Translation:CacheDuration`.

## Riscos e alternativa

- O endpoint `gtx` não é oficial, não tem autenticação nem SLA. O Google pode limitar (429), bloquear IPs de servidor ou mudar o formato sem aviso. Nesses casos a API continua funcionando com os textos em inglês.
- O uso fora dos termos do Google é responsabilidade de quem opera a API; para produção, o caminho é trocar a implementação de `ITextTranslator` pela Cloud Translation API v2 (`POST https://translation.googleapis.com/language/translate/v2?key=...`), com chave em user-secrets/variável de ambiente, sem mudar a Application nem o contrato. DeepL ou Azure Translator entram da mesma forma.
- Tradução automática pode errar nomes próprios e termos de jogos; o texto original não é exposto (decisão de manter o contrato enxuto).

## Consequências

- O primeiro acesso a uma página com muitos jogos faz algumas chamadas de tradução (paralelas, até 4); depois tudo vem do cache.
- Os testes nunca chamam a rede: há um fixture gravado da resposta real e um handler falso nos testes de integração.
