# Especificação técnica: Pasta no `Service` (Flashcard)

- Data: 2026-12-02
- Status: **aprovada** (2026-12-03). Confirmações da seção 3: 1A, 2A, 3B (DTOs no `Service`, como no Vault), 4A
- ADRs relacionados: 0002, 0008, 0010, 0011, 0012, 0017, 0018, 0019, 0022 (fase 3, **só o lado do servidor**)
- Repositórios afetados: **Flashcard** (`Domain`, `Application`, `Persistence`, `Service`, `Test.Suporte` e os cinco projetos de teste correspondentes). A `LumiaFoundation` **não** é alterada.
- Depende da **spec 0010** (autenticação no `Service`: `ControleAutenticadoBase`, `ObterDono()`, Identity, JWT, ferramenta de migrations e fábrica de teste com JWT real).

> Especificação para outro dev implementar. Sem código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório e do Vault (substantivos em português, verbos em inglês, ADR 0011).

---

## 1. Resumo

Primeiro agregado de negócio, de ponta a ponta no servidor: **criar, listar, obter, renomear e excluir Pasta**, isolado por dono, com `Domain` (entidade), `Application` (Commands, Queries e portas), `Persistence` (mapeamento, repositório, `RepositoryManager` e migration) e `Service` (controller e DTOs). É também a fatia que **estabelece o padrão** que o Cartão vai repetir: Commands e Queries sem mediator, portas na Application, dono por parâmetro, erros em português, testes contra PostgreSQL real.

**Fora desta spec, de propósito** (decisões da seção 3):

- **contagem de cartões por pasta** e **bloqueio de exclusão de pasta com cartões**: dependem da tabela `CartoesPastas`, que só existe com o Cartão (fase 5). Entram lá, acrescentando à consulta e ao comando de exclusão;
- **tradução de erros do banco** (ADR 0018, D2-B), que exige tornar `SaveAsync` `virtual` na Foundation: adiada;
- qualquer tela (spike da `Presentation`, depois).

## 2. Decisões

| Item | Decisão | Situação / origem |
| --- | --- | --- |
| D1 | **Entidade `Pasta`** em `Domain/Pastas/`: herda de uma base abstrata **`EntidadeDoDono`** (que herda do `Entity` da Foundation e carrega `OwnerId`, recusando `Guid.Empty`). Propriedades `Nome` e `OwnerId` com *setter* privado; construtor recebe `ownerId` e `nome`; operação de negócio `Renomear(nome)`. O `Id` vem do construtor do `Entity` (`Guid.NewGuid()`) | Decidida: ADR 0017 (itens 1, 2, 5, 6) |
| D2 | **Regras de nome no Domain**, em português, lançando `CommandValidationException`: obrigatório (não vazio nem só espaços), **sem espaços nas pontas** (o Domain aplica `Trim`), no máximo **60 caracteres**. O limite é a constante pública `Pasta.TamanhoMaximoDoNome` (60), reutilizada nas anotações do modelo e no mapeamento (ADR 0017, item 5: sem duplicar o número) | Decidida: ADR 0017, ADR 0018 (item 4) |
| D3 | **Nome único por dono**, sem diferenciar maiúsculas e minúsculas: checagem prévia na Application (`ExisteComNomeAsync`) com a mensagem "Já existe uma pasta com este nome." e **índice único `(OwnerId, Nome)`** no banco como segunda barreira. Renomear para o mesmo nome (ou só mudando a caixa) na própria pasta é permitido | Decidida: ADR 0017 (item 5) |
| D4 | **Porta `IPastaRepository`** na Application, sem `IQueryable`: `GetAllAsync(ownerId, trackChanges, ct)`, `GetAsync(ownerId, pastaId, trackChanges, ct)`, `ExisteComNomeAsync(ownerId, nome, ignorarPastaId, ct)`, `Create(pasta)`, `Delete(pasta)`. **Sem `Update`**: carrega-se rastreado, altera-se por `Renomear` e chama-se `SaveAsync` (ADR 0017, item 6). **`IRepositoryManager`** declara `SaveAsync(ct)` por conta própria e a propriedade `Pasta` | Decidida: ADR 0012, ADR 0017 |
| D5 | **Commands e Queries** (ADR 0010), um por arquivo com interface própria: `CreatePasta`, `UpdatePasta`, `DeletePasta`, `GetPasta`, `GetPastaList`. `ExecuteAsync(..., Guid ownerId, ..., CancellationToken)`. Ordem do Command: validar o modelo, buscar com dono, aplicar regra, persistir, devolver modelo. Sem `try/catch` e sem log na Application | Decidida: ADR 0010, ADR 0018 |
| D6 | **Mensagens únicas, em constantes** (um lugar só, `Application/Pastas/MensagensDePasta`): "Pasta não encontrada" (Get, Update e Delete, **o mesmo texto**), "Já existe uma pasta com este nome." Mensagens de nome obrigatório e tamanho ficam nas anotações dos modelos e nas regras do Domain, também em português | Decidida: ADR 0011 |
| D7 | **Modelos e DTOs (mesmo padrão do Vault):** a `Application` tem `PastaModel` (saída: `Id`, `Nome`; **sem** `OwnerId`), `PastaModelForCreation` e `PastaModelForUpdate` (entrada: só `Nome`, com as anotações de validação). O `Service` tem **os seus próprios DTOs** em `Service/Pastas/DTOs/` (ADR 0003: cada lado com os seus DTOs), que são o contrato HTTP: `PastaDto` (`Id`, `Nome`; métodos estáticos `FromApplication(PastaModel)` e `FromApplication(List<PastaModel>)`), `PastaForCreationDto(string Nome)` com `ToCreatePastaCommand()` e `PastaForUpdateDto(string Nome)` com `ToUpdatePastaCommand()`, que mapeiam para os modelos da Application. **Nenhum DTO tem `OwnerId`** (ADR 0008): um `ownerId` enviado no JSON é simplesmente ignorado. O controller **nunca** expõe um modelo da Application | Decidida (3B) |
| D8 | **Persistência:** `FlashcardDbContext` passa a herdar de `RepositoryContext` (necessário ao `BaseRepository`) com `DbSet<Pasta>` e `ApplyConfigurationsFromAssembly` (**excluindo** as configurações do Identity, se existirem no mesmo assembly). `PastaMapping`: tabela `Pastas`; colunas `Id` (sem geração pelo banco, `ValueGeneratedNever`), `OwnerId` e `Nome` (obrigatório, `HasMaxLength` na constante do Domain); índice único `IX_Pastas_OwnerId_Nome` em `(OwnerId, Nome)` (o nome do índice é fixo, para a tradução futura de erros do banco). A chave alternativa `(OwnerId, Id)` **não** entra agora (só o Cartão precisa, e entra como migration aditiva) | Decidida: ADR 0017 |
| D9 | **Migration** `CriarPastas` do contexto de domínio em `Persistence/Migrations/Dominio/`, com `IDesignTimeDbContextFactory` própria (`ContextFactory/DominioContextFactory`, mesmo padrão da `IdentityContextFactory` da spec 0010). Migrations incrementais, uma por funcionalidade | Decidida: ADR 0022 |
| D10 | **Controller `PastasController`** (`Service/Pastas/`, rota `api/pastas`), herda de `ControleAutenticadoBase` e usa `ObterDono()`. Recebe e devolve **DTOs** (D7) e converte de/para os modelos da Application. `GET` lista (200), `GET {id:guid}` (200 ou 404), `POST` (201 com `Location`, via `CreatedAtRoute`, e o `PastaDto`), `PUT {id:guid}` (204, 404 ou 422), `DELETE {id:guid}` (204 ou 404). **`[ServiceFilter(typeof(DtoNotEmptyValidationAttribute))]` no `POST` e no `PUT`**: o `Service` desliga o filtro automático de `ModelState`, então um corpo ausente chegaria nulo ao comando e viraria 500 | Decidida (filtro de corpo: correção em relação ao `CorretorasController` do Vault) |
| D11 | **Registro dos serviços da Application** no `Service` por `AddServicesFromAssembly(typeof(IGetPastaQuery).Assembly)` (substitui o comentário "entram na fase 3"); `AddPersistence` passa a registrar também `IRepositoryManager` → `RepositoryManager` (escopo por requisição) | Decidida: ADR 0010, ADR 0012 |
| D12 | **Listagem** ordenada por `Nome` e, em empate, por `Id`; **sem paginação** (poucas pastas por usuário; avaliar com a contagem, junto com o Cartão) | Decidida |
| D13 | **Pacote:** `Domain` e `Application` passam a referenciar `Lumia.Foundation.Core` (únicos pacotes permitidos, regras R4 e R5 do teste de arquitetura). Versão **0.14.0**, a que o `Test.Suporte` já usa e que o `EFRepository` 0.15.0 traz (o Passo 0 confere que está publicada; a spec 0004 previa 0.13.1). `Persistence` ganha as `ProjectReference` para `Application` e `Domain` (regra R2) | Decidida (4A) |

## 3. Decisões confirmadas

1. **Tradução de erros do banco adiada (opção A).** Exigiria tornar `BaseRepositoryManager.SaveAsync` `virtual` na Foundation (hoje não é). Sem ela, a única forma de nome duplicado chegar ao banco é uma corrida entre duas requisições simultâneas do mesmo usuário: o índice único barra a segunda e ela vira 500. Gatilho de reavaliação: mais de um usuário real, ou a entrada do Cartão.
2. **Contagem e "pasta em uso" ficam para o Cartão (opção A).** Aqui a exclusão só valida existência e dono.
3. **DTOs próprios no `Service` (opção B), como no Vault.** O contrato HTTP fica desacoplado dos modelos da Application, ao custo de três arquivos pequenos e de um mapeamento por recurso. Os testes de contrato do ADR 0003 continuam na `Presentation`.
4. **`Lumia.Foundation.Core` 0.14.0 (opção A).**

## 4. Verificações já feitas (não repetir)

- Hoje `Domain` e `Application` têm só um `Class1.cs` e **nenhuma referência de pacote**; o `Persistence` **não** tem `ProjectReference` para `Application` e `Domain`; `Service` referencia `Application` e `Persistence`.
- `FlashcardDbContext` herda de `DbContext` e está vazio; `BaseRepository<T>` exige `RepositoryContext` e `T : Entity`.
- `Entity` (Foundation): `Guid Id { get; private set; }` atribuído com `Guid.NewGuid()` no construtor sem parâmetros.
- `BaseRepositoryManager.SaveAsync` **não é `virtual`** (por isso o adiamento da tradução de erros).
- `CommandValidator.Validate` lança `CommandValidationException` com o prefixo "Falha na validação: " seguido das mensagens das anotações. `[Required]` rejeita texto só com espaços. `EntityNotFoundException` vira 404 e `CommandValidationException` vira 422 no `DomainExceptionHandler`.
- O `Service` desliga o filtro automático de `ModelState` (`SuppressModelStateInvalidFilter`); `AddValidationFilters()` apenas registra o `DtoNotEmptyValidationAttribute`, que cada controller precisa aplicar.
- `AddServicesFromAssembly` registra classes concretas que tenham a interface de nome `I` + nome da classe **no mesmo assembly**.
- O teste de arquitetura (spec 0001) limita `Domain` e `Application` ao pacote `Lumia.Foundation.Core` e `Persistence` a `Application` e `Domain`.
- A `PostgreSqlFixture` (`Test.Suporte/Banco`) sobe um contêiner por execução e dá `ObterConnectionString(nomeDoBanco)` para criar bancos separados.

## 5. Atenção antes de começar

1. **`Update(grafo)` proibido** (ADR 0017, item 6): não criar `Update` no repositório nem chamar `DbSet.Update`.
2. **Todo método de Command, Query e repositório que lê ou escreve recebe `ownerId`**; as exceções (`Create` e `Delete`, que recebem a entidade já com dono) ficam numa **lista explícita** no teste de convenção.
3. **O dono nunca vem do corpo.** Nenhum modelo de entrada tem `OwnerId`; um teste prova que um `OwnerId` enviado no corpo é ignorado.
4. **Dono alheio se comporta como inexistente (404).** Nunca 403, nunca 422.
5. **`CancellationToken`** é o último parâmetro e vai até o `SaveAsync`, o `ToListAsync` e afins.
6. **Nada de log nem `catch` na Application** (ADR 0010).
7. **Mensagens ao cliente sem detalhes internos** (nome de tabela, de índice, SQL).
8. **Maiúsculas e acentos no nome:** a checagem de duplicidade compara em minúsculas no banco; conferir com "Café" e "café" e com nomes que tenham `%` e `_` (não usar `LIKE`/`ILIKE` com o texto do usuário).
9. **Nenhuma dependência nova** além do `Core` do D13. Se algo parecer exigir pacote, parar e perguntar.
10. **Não criar entidades nem tabelas do Cartão, da junção ou da imagem.**

## 6. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Projeto |
| --- | --- | --- |
| 0 | Inventário | (sem alterações) |
| 1 | `Domain`: base `EntidadeDoDono` e `Pasta` | `Domain`, `Domain.Test` |
| 2 | `Application`: portas, modelos, Commands e Queries | `Application` |
| 3 | `Test.Suporte`: `FakeRepositoryManager` e testes da Application | `Test.Suporte`, `Application.Test` |
| 4 | `Persistence`: contexto, mapeamento, repositório, gerenciador e migration | `Persistence` |
| 5 | Testes de persistência (PostgreSQL real) | `Persistence.Test` |
| 6 | `Service`: registro, controller | `Service` |
| 7 | Testes da API e de convenção | `Service.Test` |
| 8 | READMEs e ADRs | docs |

---

## Passo 0: Inventário

**Não alterar nada.** Anexar ao PR:

1. Spec 0010 implementada? Existem `ControleAutenticadoBase`, `ObterDono()`, `FlashcardIdentityDbContext`, o suporte de teste com JWT real e `dotnet-ef` local? Se **não**, **parar**: a 0010 vem antes.
2. Versão do `Lumia.Foundation.Core` que o `EFRepository` 0.15.0 exige e a que já resolve no `Service` (`dotnet list Service package --include-transitive`); confirmar a versão do D13 sem aviso de rebaixamento (NU1605).
3. Conteúdo atual de `Application/Class1.cs`, `Domain/Class1.cs`, `Domain.Test/UnitTest1.cs`, de `Test.Suporte/Test.Suporte.csproj` e do que `Application.Test` e `Persistence.Test` já têm em `Suporte/`.
4. Se o `Persistence` tem algum `IEntityTypeConfiguration` do Identity no mesmo assembly que o `ApplyConfigurationsFromAssembly` pegaria (D8).
5. Como `AddValidationFilters` e o `DtoNotEmptyValidationAttribute` são usados hoje nos controllers do `Service` (spec 0010).

**Critério de pronto:** respostas anexadas; divergências em relação às seções 4 e 5 listadas, sem corrigir.

---

## Passo 1: `Domain`

- **`Domain/Domain.csproj`:** `Lumia.Foundation.Core` (D13); remover `Class1.cs`.
- **`EntidadeDoDono`** (`Domain/Comum/`): classe abstrata que herda de `Entity`, com `OwnerId` (`Guid`, *setter* privado). Construtor protegido recebe o dono e **lança `CommandValidationException`** ("Dono é obrigatório") se for `Guid.Empty`. Construtor protegido sem parâmetros para o EF.
- **`Pasta`** (`Domain/Pastas/`): herda de `EntidadeDoDono`; constante pública `TamanhoMaximoDoNome` = 60; `Nome` com *setter* privado; construtor `(ownerId, nome)` e `Renomear(nome)` aplicam a mesma validação (D2): `Trim`, obrigatório, até 60 caracteres, com `CommandValidationException` e mensagens em português ("Nome da pasta é obrigatório", "Nome da pasta não deve exceder 60 caracteres"). Construtor privado sem parâmetros para o EF (se o EF não conseguir ligar o construtor público pelos nomes das propriedades).
- Testes de `Domain.Test` (7.1 abaixo). Remover `UnitTest1.cs`.

**Critério de pronto:** compila; testes de 7.1 passam; teste de arquitetura verde.

---

## Passo 2: `Application`

Em `Application/` (estrutura do ADR 0010; namespaces `Application.Pastas...`):

- **csproj:** `Lumia.Foundation.Core` e `ProjectReference` para `Domain`; remover `Class1.cs`.
- **`Repositories/IRepositoryManager`** e **`Repositories/IPastaRepository`** (D4).
- **`Pastas/MensagensDePasta`** (D6) e **`Pastas/PastaModel`** com `FromDomain`.
- **`Pastas/Commands/CreatePasta/`:** `PastaModelForCreation` (`Nome` com `[Required]` e `[MaxLength(Pasta.TamanhoMaximoDoNome)]`, mensagens em português; `ToDomain(ownerId)`), `ICreatePastaCommand` e `CreatePastaCommand`: valida o modelo; cria a `Pasta` (o Domain aplica `Trim`); `ExisteComNomeAsync(ownerId, pasta.Nome, ignorarPastaId: null)`; se existir, `CommandValidationException` com a mensagem do D6; `Create` e `SaveAsync(ct)`; devolve `PastaModel`.
- **`Pastas/Commands/UpdatePasta/`:** `PastaModelForUpdate` (mesmas anotações), `IUpdatePastaCommand`, `UpdatePastaCommand`: valida; `GetAsync(ownerId, pastaId, trackChanges: true)` ou `EntityNotFoundException` (D6); `pasta.Renomear(nome)`; checagem de duplicidade com `ignorarPastaId = pastaId` (D3), antes do `SaveAsync`; devolve `PastaModel`. **Sem** `Update` no repositório.
- **`Pastas/Commands/DeletePasta/`:** `IDeletePastaCommand`, `DeletePastaCommand`: `GetAsync` rastreado ou `EntityNotFoundException`; `Delete`; `SaveAsync`. Comentário no código: a verificação "pasta em uso" entra com o Cartão (seção 3, item 2).
- **`Pastas/Queries/GetPasta/`** e **`Pastas/Queries/GetPastaList/`:** `trackChanges: false`; `GetPasta` lança `EntityNotFoundException`; a lista devolve `List<PastaModel>`.

**Critério de pronto:** compila sem referência a EF, ASP.NET ou logger (teste de arquitetura); testes do Passo 3 passam.

---

## Passo 3: `Test.Suporte` e testes da Application

- **`Test.Suporte/Fakes/FakeRepositoryManager`** e **`FakePastaRepository`** (em memória, escritos à mão, ADR 0019): guarda as pastas numa lista, implementa o contrato da porta **filtrando por dono** como o repositório real, registra quantas vezes `SaveAsync` foi chamado e **o último `CancellationToken` recebido**, e permite simular cancelamento. Se compilar exigir referência nova no `Test.Suporte`, **parar e perguntar** (spec 0003, fronteiras do suporte).
- **`Application.Test/Pastas/`**: testes de 7.2 abaixo.

**Critério de pronto:** `dotnet test Application.Test` verde, sem Docker.

---

## Passo 4: `Persistence`

Em `Persistence/`:

- **csproj:** `ProjectReference` para `Application` e `Domain` (D13, regra R2).
- **`Database/FlashcardDbContext`:** herda de `RepositoryContext` (D8), `DbSet<Pasta>` e `ApplyConfigurationsFromAssembly` (com `base.OnModelCreating`).
- **`Mappings/PastaMapping`** (`IEntityTypeConfiguration<Pasta>`), conforme D8. Comentar no código a consulta e o ADR que justificam o índice (ADR 0017, item 7).
- **`Pastas/PastaRepository`:** estende `BaseRepository<Pasta>` e implementa `IPastaRepository`. `GetAllAsync` filtra por dono e ordena por `Nome`, depois `Id`; `GetAsync` filtra por dono e `Id`; `ExisteComNomeAsync` filtra por dono, compara o nome **sem diferenciar maiúsculas** (comparação em minúsculas, **sem** `LIKE`) e ignora a pasta informada.
- **`Management/RepositoryManager`:** estende `BaseRepositoryManager` e implementa `IRepositoryManager`; cria o repositório sob demanda (`Lazy`) sobre o **mesmo** `FlashcardDbContext`. Registro em `AddPersistence` (D11): só o `IRepositoryManager`, não os repositórios.
- **`ContextFactory/DominioContextFactory`** e a **migration** `CriarPastas` em `Migrations/Dominio/`: `dotnet ef migrations add CriarPastas --project Persistence --context FlashcardDbContext --output-dir Migrations/Dominio`. Conferir o arquivo gerado: só a tabela `Pastas`, a chave primária, `Nome` com `character varying(60)` obrigatório e o índice único `IX_Pastas_OwnerId_Nome`.

**Critério de pronto:** compila; teste de arquitetura verde; testes do Passo 5 passam.

---

## Passo 5: Testes de persistência

Em `Persistence.Test/Pastas/` (coleção `PostgreSql`, **exige Docker**): testes de 7.3. Um auxiliar em `Persistence.Test/Suporte/` cria um banco de nome único com `ObterConnectionString`, monta o contêiner de serviços com a **mesma** extensão `AddPersistence` (configuração em memória `FLASHCARD_DB_*`) e **aplica as migrations** (`Migrate`, não `EnsureCreated`, ADR 0019). O isolamento entre testes é **por `ownerId`**: cada teste usa um dono novo.

**Critério de pronto:** `dotnet test Persistence.Test` verde (com Docker).

---

## Passo 6: `Service`

- **`Program.cs`:** na região "Aplicação", `AddServicesFromAssembly(typeof(IGetPastaQuery).Assembly)` (D11); remover o comentário que adia isso. Nada mais muda.
- **`Service/Pastas/DTOs/`** (D7): `PastaDto`, `PastaForCreationDto` e `PastaForUpdateDto`, no formato dos DTOs de `Corretoras` do Vault (`record` de entrada com `ToXxxCommand()`; `PastaDto` com `FromApplication` para item e para lista). Sem `OwnerId` em nenhum.
- **`Service/Pastas/PastasController`** (D10): herda de `ControleAutenticadoBase`, injeta as cinco interfaces por construtor, usa `ObterDono()` e repassa o `CancellationToken` da requisição. Recebe `[FromBody]` DTOs de entrada, converte para o modelo da Application ao chamar o Command e devolve `PastaDto`. `ProducesResponseType` com `PastaDto` nos sucessos e `ErrorDetails` em 404, 422 e 500.

**Critério de pronto:** compila; testes do Passo 7 passam.

---

## Passo 7: Testes

Nomes `<Membro>_When<Condicao>_<Resultado>`. Os de 7.3 e 7.4 exigem Docker.

### 7.1 `Domain.Test`

- `Construtor_WhenDadosValidos_CriaPastaComIdEDono`
- `Construtor_WhenNomeComEspacosNasPontas_AplicaTrim`
- `Construtor_WhenNomeVazioOuSoEspacos_LancaCommandValidationException` (parametrizado; mensagem em português)
- `Construtor_WhenNomeComMaisDe60Caracteres_LancaCommandValidationException` (60 aceita, 61 recusa)
- `Construtor_WhenDonoGuidEmpty_LancaCommandValidationException`
- `Renomear_WhenNomeValido_AlteraONome`
- `Renomear_WhenNomeInvalido_LancaEMantemONomeAnterior`
- `Construtor_WhenDuasPastas_TemIdsDiferentes`

### 7.2 `Application.Test` (fakes, sem Docker)

- `Create_WhenDadosValidos_SalvaERetornaModeloComNomeSemEspacos`
- `Create_WhenNomeInvalido_LancaCommandValidationExceptionSemSalvar` (vazio, só espaços e 61 caracteres, por tabela)
- `Create_WhenNomeJaExisteParaOMesmoDono_LancaCommandValidationExceptionSemSalvar` (inclui diferença só de maiúsculas e minúsculas)
- `Create_WhenMesmoNomeDeOutroDono_Cria`
- `Update_WhenPastaExiste_Renomeia`
- `Update_WhenPastaDeOutroDono_LancaEntityNotFoundException` (mensagem de D6)
- `Update_WhenNomeUsadoPorOutraPastaDoDono_LancaCommandValidationException`
- `Update_WhenMesmoNomeOuSoMudaACaixa_Permite`
- `Delete_WhenPastaExiste_RemoveESalva`
- `Delete_WhenPastaDeOutroDono_LancaEntityNotFoundExceptionENaoRemove`
- `Get_WhenPastaDeOutroDono_LancaEntityNotFoundException`
- `GetList_WhenVariosDonos_RetornaSoAsDoDonoOrdenadasPorNome`
- `Commands_WhenExecutam_RepassamOCancellationTokenAoSaveAsync`
- `Mensagens_WhenNaoEncontrada_SaoIdenticasEmGetUpdateEDelete`
- `Mensagens_WhenFalhas_NaoTemTextoEmIngles` (varredura das mensagens das constantes e das anotações dos modelos)

### 7.3 `Persistence.Test` (PostgreSQL real)

- `Migrations_WhenAplicadas_CriamATabelaPastas`
- `Modelo_WhenContextoDeDominio_NaoTemMudancasPendentes` (ADR 0019: o modelo não difere do snapshot da migration)
- `Pasta_WhenSalva_VoltaComIdENomeIguais` (ida e volta; o `Id` é o gerado pelo construtor, **não** pelo banco)
- `Nome_WhenSessentaECincoCaracteresViaSql_BancoRecusa` (coluna `varchar(60)`)
- `IndiceUnico_WhenMesmoNomeEMesmoDono_BancoRecusaComIndiceNomeado` (a `DbUpdateException` cita `IX_Pastas_OwnerId_Nome`)
- `IndiceUnico_WhenMesmoNomeEDonosDiferentes_Permite`
- `Repositorio_WhenGetDeOutroDono_RetornaNulo`
- `Repositorio_WhenGetAll_RetornaSoDoDonoOrdenadoPorNomeEId`
- `Repositorio_WhenExisteComNome_IgnoraMaiusculasEAcentos` (`Café` x `café`)
- `Repositorio_WhenExisteComNomeComPorcentoOuSublinhado_NaoTrataComoCuringa`
- `Repositorio_WhenExisteComNome_IgnoraAPastaInformada`
- `RepositoryManager_WhenSaveAsyncCancelado_NaoEngoleOCancelamento`
- `Pasta_WhenRenomeadaComAgregadoRastreado_GeraUpdateDeUmaLinha` (ADR 0017, item 6: sem `Update(grafo)`)

### 7.4 `Service.Test` (PostgreSQL real, JWT real; reutilizar o auxiliar de cadastro e login da spec 0010 e, se não houver, criar um `ClienteAutenticadoDeTeste` em `Service.Test/Suporte/`)

- `Post_WhenDadosValidos_Retorna201ComLocationEPasta`
- `Get_WhenListaPastas_RetornaApenasAsDoUsuario`
- `GetPorId_WhenExiste_Retorna200`
- `GetPorId_WhenNaoExiste_Retorna404ComErrorDetailsEmPortugues`
- `Put_WhenDadosValidos_Retorna204EOGetMostraONovoNome`
- `Delete_WhenPastaExiste_Retorna204EOGetRetorna404`
- `Post_WhenNomeInvalido_Retorna422ComMensagemEmPortugues` (vazio, só espaços e 61 caracteres)
- `Post_WhenNomeDuplicado_Retorna422` e `Put_WhenNomeDuplicado_Retorna422`
- `Post_WhenCorpoAusente_RetornaErroDeClienteENaoErro500` (400 ou 422)
- `Put_WhenCorpoAusente_RetornaErroDeClienteENaoErro500`
- **Isolamento com dois usuários** (ADR 0008, item 2), um teste por operação: `Get_WhenPastaDeOutroUsuario_Retorna404`, `Put_WhenPastaDeOutroUsuario_Retorna404EAPastaNaoMuda`, `Delete_WhenPastaDeOutroUsuario_Retorna404EAPastaContinua`, `GetLista_WhenOutroUsuarioTemPastas_NaoAparecem`
- **Forjar o dono** (ADR 0008, item 3): `Post_WhenCorpoTemOwnerIdDeOutroUsuario_IgnoraEUsaODoToken` (e o mesmo para `Put`); em ambos, o outro usuário **não** enxerga a pasta
- `Endpoints_WhenSemToken_Retornam401` (os cinco, por tabela) e `Endpoints_WhenTokenInvalido_Retornam401`
- `Dtos_WhenMapeados_GeramModelosEPastaDtoCorretos` (unitário, sem Docker: `ToCreatePastaCommand`, `ToUpdatePastaCommand` e `FromApplication`, item e lista)
- `Registro_WhenServicosDaApplication_ResolvemNoContainer` (todas as interfaces de Command e Query da Application resolvem; ADR 0010)

### 7.5 `Service.Test/Arquitetura` (convenção, sem Docker)

- `Convencao_WhenInterfacesDeCommandEQuery_RecebemOwnerId` (todo `ExecuteAsync` de interface em `Application.*.Commands` e `*.Queries` tem `Guid ownerId`, exceções numa lista explícita e vazia)
- `Convencao_WhenMetodosDeRepositorio_RecebemOwnerId` (toda porta `I*Repository`; exceções explícitas: `Create` e `Delete`, que recebem a entidade)
- `Convencao_WhenEntidadesDoDominio_HerdamDeEntidadeDoDono` (toda classe do `Domain` que herda de `Entity` herda de `EntidadeDoDono`; lista de exceções vazia por enquanto)
- `Convencao_WhenModelosEDtosDeEntrada_NaoTemOwnerId` (nenhum `*ModelFor*` da Application nem `*ForCreationDto`/`*ForUpdateDto` do Service tem propriedade `OwnerId`)
- `Convencao_WhenControllers_NaoExpoemModelosDaApplication` (nenhuma action de controller do `Service` recebe ou devolve tipo do namespace `Application.*Model*`; só DTOs)
- `Convencao_WhenMetodosAssincronos_TemCancellationTokenComoUltimoParametro` (Commands, Queries e portas)

**Critério de pronto:** `dotnet test` na solution verde (com Docker); teste de arquitetura da spec 0001 verde; os testes das specs anteriores continuam verdes.

---

## Passo 8: READMEs e ADRs

- **`Domain/README.md`, `Application/README.md`, `Persistence/README.md`, `Service/README.md`:** acrescentar o que o projeto ganhou (entidade e regras de nome; portas, Commands e Queries; mapeamento, migration e `RepositoryManager`; rotas de `api/pastas` com os status). `Persistence/README.md`: comando para criar e aplicar migrations do domínio (`--context FlashcardDbContext`) e a ordem (identidade e domínio podem ser aplicadas em qualquer ordem, não se referenciam).
- **ADR 0018:** nota curta: a tradução de erros do banco (D2-B) **foi adiada** em 2026-12-02 (uso pessoal; `SaveAsync` ainda não é `virtual`); até lá, a duplicidade é barrada pela checagem prévia e pelo índice único, e a corrida vira 500. Gatilho de reavaliação: mais de um usuário real ou a entrada do Cartão.
- **ADR 0022:** nota na fase 3: o servidor da Pasta foi entregue pela spec 0011, **sem** contagem nem bloqueio de exclusão com cartões (entram na fase 5) e **sem** a mudança da Foundation (`SaveAsync` virtual), adiada.
- **`Docs/spec/README.md`:** acrescentar a spec 0011.
- Marcar o **Status** desta spec como "implementada (data)". Commits em português, um por passo.

---

## 7. Validação ponta a ponta

1. `dotnet build` e `dotnet test` na solution (Docker em execução): tudo verde, sem avisos novos.
2. Com PostgreSQL local e as variáveis definidas: `dotnet ef database update --project Persistence --context FlashcardDbContext` (e o do Identity, da spec 0010) e `dotnet run --project Service`.
3. Pelo Scalar (só em Development) ou `Service.http`: cadastro e login de dois usuários; com o token do primeiro, criar "Inglês" (201), tentar criar "inglês" (422), listar (1 pasta), renomear para "Inglês 2" (204), excluir (204), obter (404).
4. Com o token do segundo usuário, usar o `id` de uma pasta do primeiro em `GET`, `PUT` e `DELETE`: sempre 404.
5. Sem token: os cinco endpoints respondem 401; `/health/live` continua 200.
6. `git grep -n -i "not found\|already exists" -- 'Application/**/*.cs' 'Domain/**/*.cs'`: nenhum resultado (mensagens em português).
7. `dotnet list package --vulnerable --include-transitive` na solution: sem pacote vulnerável; o único pacote novo é o `Core` em `Domain` e `Application`.

## 8. Riscos e pontos de atenção

- **Corrida na criação de nome igual** (seção 3, item 1): vira 500 em vez de 422; o dado nunca fica duplicado (índice único). Aceito em uso pessoal.
- **Comparação de nomes e locale do PostgreSQL.** `lower()` depende da localização do banco; a imagem Debian oficial usa UTF-8, e o teste de `Café` x `café` pega regressão. Se a implantação usar outra imagem ou *collation*, reconferir.
- **Contagem e bloqueio de exclusão ainda ausentes.** Até o Cartão entrar, excluir pasta não tem a barreira do ADR 0017 (não há cartões para proteger). Não expor a API para ninguém antes do Cartão sem lembrar disso.
- **Mapeamento DTO ↔ modelo (D7).** Esquecer de mapear um campo novo compila e falha em silêncio; o teste de mapeamento dos DTOs e o teste de contrato da `Presentation` (ADR 0003) cobrem isso. Cada campo novo de Pasta mexe em modelo, DTO e teste.
- **`Persistence.Test` e `Service.Test` exigem Docker.** Já era assim; sem CI, rodar a suíte inteira antes de cada entrega (ADR 0022).
- **Padrão a ser copiado.** O Cartão vai replicar esta estrutura; erros aqui (mensagem, ordem de validação, `ownerId`) se multiplicam. Por isso a lista de testes de convenção é mais ampla que o tamanho do agregado.

## 9. Fora de escopo

- Contagem de cartões por pasta, exclusão bloqueada por cartões, chave alternativa `(OwnerId, Id)` (Cartão).
- Tradução de erros do banco e a mudança da Foundation (`SaveAsync` virtual).
- Paginação, busca e ordenação personalizada de pastas.
- Telas, clientes tipados da `Presentation` e ilhas (spike da `Presentation`, depois).
- Entidades `Cartao`, `CartaoPasta`, `Imagem` e `ImagemConteudo`.
