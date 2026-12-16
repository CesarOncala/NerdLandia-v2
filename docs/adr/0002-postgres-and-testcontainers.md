# ADR 0002: PostgreSQL com migrations do EF Core e testes com Testcontainers

- Status: aceito
- Data: 2026-12-16

## Contexto

Usuários, listas e itens precisam de persistência relacional com unicidade (nome de lista por usuário, item por lista) e exclusão em cascata. O projeto roda localmente com Docker e no GitHub Actions.

## Decisão

- PostgreSQL 17 via Npgsql + EF Core 10. Migrations versionadas em `src/NerdLandia.Infrastructure/Persistence/Migrations`.
- Integridade também no banco: índices únicos (`OwnerId + NormalizedName`, `ListId + CatalogId`, uma única lista Favoritos por usuário) e check constraints (nota 1 a 5, progresso >= 0). Violações de unicidade em corrida viram 409.
- Migrations aplicadas na inicialização só quando `Database:MigrateOnStartup=true` (ligado em `appsettings.Development.json` e no `docker-compose.yml`). Em produção a recomendação é aplicar com `dotnet ef database update` ou um bundle no pipeline.
- Testes de integração sobem um PostgreSQL real com Testcontainers (`postgres:17-alpine`), uma vez por execução, e a API via `WebApplicationFactory`. Cada teste cria seus próprios usuários, então não há limpeza entre testes.
- O CI roda `dotnet ef migrations has-pending-model-changes` para impedir mudança de modelo sem migration.

## Alternativas consideradas

- SQLite/InMemory nos testes: mais rápido, mas não valida índices filtrados, `text[]`, check constraints nem o comportamento real de transações.
- Respawn para limpar o banco: desnecessário, já que os testes isolam dados por usuário.

## Consequências

- Os testes de integração exigem Docker (disponível localmente e nos runners `ubuntu-latest`).
- O primeiro `docker pull` deixa a primeira execução mais lenta; depois a suíte leva poucos segundos.
