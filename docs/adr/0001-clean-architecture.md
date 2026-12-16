# ADR 0001: Clean Architecture em quatro projetos

- Status: aceito
- Data: 2026-12-16

## Contexto

O NerdLândia original (ASP.NET MVC, PUC Minas) misturava controllers, acesso a dados e chamadas ao TMDb/IGDB no mesmo lugar, o que dificultava testar e trocar provedores. O remake precisa de testes automatizados (xUnit) e de um contrato estável com o front Angular.

## Decisão

Separar a API em quatro projetos, com dependências apontando para dentro:

- `NerdLandia.Domain`: entidades e regras sem dependências externas (`CatalogId`, `UserList`, `ListItem`, limites e invariantes).
- `NerdLandia.Application`: casos de uso, DTOs do contrato, validação (FluentValidation) e portas (`ICatalogProvider`, `IUserAccountService`, `IAccessTokenIssuer`, `IAppDbContext`).
- `NerdLandia.Infrastructure`: EF Core/PostgreSQL, ASP.NET Core Identity, JWT, clientes HTTP do TMDb e do IGDB.
- `NerdLandia.Api`: minimal APIs agrupadas por funcionalidade, ProblemDetails, autenticação, CORS, rate limiting, OpenAPI e health checks.

Escolhas pragmáticas para não exagerar na cerimônia:

- Sem MediatR nem CQRS: um serviço por área (`ListService`, `CatalogService`, `AuthService`, `ProfileService`).
- `IAppDbContext` expõe `DbSet`s do EF Core em vez de repositórios genéricos. As consultas continuam expressivas e são testadas contra um PostgreSQL real (ADR 0002).
- Regras de negócio ficam no domínio (ex.: Favoritos não pode ser apagada, item duplicado, nota de 1 a 5). Os validadores repetem os limites só para devolver todos os erros de uma vez em `errors`.

## Consequências

- O domínio e os mapeadores são testáveis sem banco nem rede.
- A Application depende do pacote `Microsoft.EntityFrameworkCore` (só abstrações de consulta); trocar de ORM exigiria mexer nos serviços. Aceitamos esse custo.
- Novos provedores de catálogo entram implementando `ICatalogProvider`.
