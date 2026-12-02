# Presentation.Test

Testes do host da Presentation. A infraestrutura de teste usa uma API falsa e não depende de Docker nem de `Test.Suporte`, mantendo a única referência de projeto na `Presentation`.

`PresentationFactory` hospeda a Presentation em ambiente `Testing`, injeta a `ApiFalsa`, cria um alvo de log em memória e habilita Activities para os testes de correlação. `RotasDeTesteStartupFilter` fornece rotas controladas para testar exceções, status e logging. A duplicação em relação a `Test.Suporte` é intencional: este projeto não referencia o suporte do Service.

## Pode depender de / Não pode depender de

Pode depender somente de `Presentation` e xUnit. Não pode depender de outros projetos internos, `Test.Suporte`, Moq, FluentAssertions, Respawn ou Playwright.

## Como rodar os testes

`dotnet test Presentation.Test` — não exige Docker.

## ADRs relacionados

[ADR 0007](../Docs/adr/0007-front-blazor-web-app-com-ssr-e-ilhas-interativas.md), [ADR 0019](../Docs/adr/0019-estrategia-de-testes.md).
