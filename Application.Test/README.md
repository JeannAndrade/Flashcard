# Application.Test

## Propósito

Testa o projeto `Application`.

## Dependências

Pode depender de `Application`, `Domain`, `Test.Suporte` e do conjunto padrão xUnit. Não pode depender de Presentation nem usar Moq, FluentAssertions, Respawn ou Playwright.

## Como rodar os testes

`dotnet test Application.Test` — não exige Docker.

## ADRs relacionados

[ADR 0019](../Docs/adr/0019-estrategia-de-testes.md).
