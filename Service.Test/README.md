# Service.Test

## Propósito

Testa o host da API e suas regras de arquitetura.

## Dependências

Pode depender de `Service`, `Persistence`, `Application`, `Domain`, `Test.Suporte` e do conjunto padrão xUnit. Não pode depender de `Presentation` nem usar Moq, FluentAssertions, Respawn ou Playwright.

## Como rodar os testes

`dotnet test Service.Test` — os testes desta spec não exigem Docker; testes de integração futuros podem exigir.

## ADRs relacionados

[ADR 0019](../Docs/adr/0019-estrategia-de-testes.md), [ADR 0002](../Docs/adr/0002-estrutura-da-solution-e-nomes-dos-projetos.md).
