# ADR 0004: Autenticação com ASP.NET Core Identity e JWT

- Status: aceito
- Data: 2026-12-16

## Contexto

O front Angular é uma SPA separada que chama a API por `/api` (proxy em desenvolvimento). Precisamos de cadastro, login, perfil e isolamento total entre usuários.

## Decisão

- ASP.NET Core Identity (`AddIdentityCore`) com stores do EF Core no mesmo `AppDbContext`: hash de senha PBKDF2, e-mail único (normalizado, sem diferenciar maiúsculas), bloqueio de 5 minutos após 5 senhas erradas. Regras de senha do contrato: no mínimo 8 caracteres, uma letra e um número.
- Cadastro e criação da lista "Favoritos" acontecem na mesma transação.
- Access token JWT (HMAC-SHA256) com `sub`, `email`, `name` e `jti`, validade configurável (`Jwt:AccessTokenMinutes`, padrão 24 h). Validação de emissor, audiência, assinatura e expiração, com tolerância de 30 s.
- Sem refresh token nesta versão: o front faz login de novo quando o token expira (`expiresAt` vem na resposta).
- Rate limiting de janela fixa por IP em `/api/auth/*` (padrão 10 requisições por minuto, configurável), respondendo 429 ProblemDetails.
- Toda consulta de listas filtra por `OwnerId` do token; lista de outro usuário é indistinguível de uma inexistente (404), sem vazar a existência do recurso.
- Segredos (`Jwt:Key`, chaves do TMDb/IGDB) nunca vão para o repositório: `dotnet user-secrets` em desenvolvimento, variáveis de ambiente/`.env` no Docker. A API não sobe sem eles (Options com validação na inicialização).

## Consequências

- Simples de operar (um único serviço, sem servidor de identidade externo).
- Logout é só descartar o token no cliente; revogação imediata exigiria refresh tokens ou lista de bloqueio (trabalho futuro).
- Atrás de proxy reverso será preciso configurar `ForwardedHeaders` para o rate limiting enxergar o IP real.
