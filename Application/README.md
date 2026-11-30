# Application

## Propósito

Orquestra os casos de uso e define as portas da aplicação.

## Dependências

Pode depender de `Domain` e `Lumia.Foundation.Core`. Não pode depender de Persistence, ASP.NET, Entity Framework ou pacotes de teste.

## Como rodar os testes

`dotnet test Application.Test` — não exige Docker.

## ADRs relacionados

[ADR 0002](../Docs/adr/0002-estrutura-da-solution-e-nomes-dos-projetos.md), [ADR 0010](../Docs/adr/0010-application-com-commands-e-queries.md), [ADR 0012](../Docs/adr/0012-portas-de-repositorio-na-application.md).
