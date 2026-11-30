# Persistence

Contém o `FlashcardDbContext` vazio e o registro da persistência PostgreSQL por meio do `Lumia.Foundation.EFRepository`.

As variáveis obrigatórias são `FLASHCARD_DB_HOST`, `FLASHCARD_DB_PORT`, `FLASHCARD_DB_USER`, `FLASHCARD_DB_PASS` e `FLASHCARD_DB_NAME`. O provedor e a montagem da connection string são fornecidos pela Foundation (`EFRepository` e `DbConnectionHelper`).

As entidades e migrations entram em fases posteriores.

## Pode depender de / Não pode depender de

Pode depender de `Application`, `Domain` e Foundation de persistência. Não pode depender de `Service`, `Presentation` ou projetos de teste.

## Como rodar os testes

`dotnet test Persistence.Test` — exige Docker em execução.

## ADRs relacionados

[ADR 0002](../Docs/adr/0002-estrutura-da-solution-e-nomes-dos-projetos.md), [ADR 0006](../Docs/adr/0006-banco-de-dados-postgresql.md), [ADR 0012](../Docs/adr/0012-portas-de-repositorio-na-application.md).
