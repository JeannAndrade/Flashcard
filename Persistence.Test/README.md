# Persistence.Test

Os testes de persistência usam PostgreSQL real em contêiner. É necessário que o Docker esteja em execução e acessível.

## Pode depender de / Não pode depender de

Pode depender de `Persistence`, `Application`, `Domain`, `Test.Suporte` e xUnit. Não pode depender de `Presentation` nem usar Moq, FluentAssertions, Respawn ou Playwright.

## Como rodar os testes

`dotnet test Persistence.Test` — exige Docker em execução.

## ADRs relacionados

[ADR 0006](../Docs/adr/0006-banco-de-dados-postgresql.md), [ADR 0019](../Docs/adr/0019-estrategia-de-testes.md).
