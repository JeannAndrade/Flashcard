# Test.Suporte

Projeto compartilhado pelos testes, com a fixture de PostgreSQL em contêiner e o relógio fixo. Nunca deve ser referenciado por código de produção nem por `Presentation.Test`.

Projetos de teste que precisarem do banco devem declarar em seu próprio assembly uma classe `[CollectionDefinition(ColecaoPostgreSql.Nome)]` que implemente `ICollectionFixture<PostgreSqlFixture>`. A imagem é `postgres:17`; uma mudança de versão deve atualizar a constante e o compose juntos.

`Api/FlashcardApiFactory` fornece uma `WebApplicationFactory` do `Service` para testes de integração. Ela injeta as cinco variáveis do banco a partir de uma connection string de teste, usa o ambiente `Testing`, registra um listener de `Activity`, instala um alvo de log em memória e permite adicionar controllers e serviços de teste.

O `FakeRepositoryManager` ainda não faz parte deste projeto.

Com o Docker em execução, rode `dotnet test Persistence.Test`.

## Pode depender de / Não pode depender de

Pode depender dos componentes compartilhados necessários aos testes, incluindo `Service` e ferramentas de teste. Não pode depender de `Presentation`.

## Como rodar os testes

`dotnet test Persistence.Test` — exige Docker em execução.

## ADRs relacionados

[ADR 0019](../Docs/adr/0019-estrategia-de-testes.md), [ADR 0002](../Docs/adr/0002-estrutura-da-solution-e-nomes-dos-projetos.md).
