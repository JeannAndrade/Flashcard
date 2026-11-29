# Especificação técnica: Health checks únicos no pacote `AspNetCore` (LumiaFoundation)

- Data: 2026-11-27; **revisada em 2026-11-29** (código da Foundation, do Vault e do Flashcard conferido; desenho de fonte única)
- Status: **aprovada para implementação (2026-11-29)** (todas as decisões D1 a D10 confirmadas pelo usuário)
- ADRs relacionados: 0020 (item 5, health checks), 0013 (limite de taxa), 0021; na Foundation, o ADR 0002 (**novo**, Passo 6) revê os itens 2 e 6 do ADR 0001
- Repositórios afetados: **LumiaFoundation** (`AspNetCore`, `AspNetCore.Api`, `AspNetCore.Web`), **Flashcard** (`Service`, no Passo 8) e **Vault** (`Service`; instruções em `Docs/Specs/0022-vault-health-checks-compartilhados.md`, no repositório do Vault)
- Necessária para a spec 0006: a Presentation referencia `AspNetCore.Web`, e o `MapLumiaHealthChecks` hoje só existe em `AspNetCore.Api`.

> Este documento é uma especificação para outro dev implementar. Não contém código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório.

---

## 1. Resumo

O contrato de **health checks** passa a existir **uma única vez**, no pacote `Lumia.Foundation.AspNetCore`: **liveness** (`/health/live`, sem executar verificações) e **readiness** (`/health/ready`, só verificações com a tag de readiness), ambas anônimas, com resposta mínima em texto puro e **503** quando `Unhealthy`. O pacote deixa de ser "legado" e vira o **pacote de código ASP.NET Core compartilhado entre `Api` e `Web`**.

- `AspNetCore.Api` e `AspNetCore.Web` **passam a depender** do `AspNetCore`; hosts de qualquer tipo recebem o contrato de forma transitiva.
- O `Api` **deixa de ter** `LumiaHealthCheckPaths`, `LumiaHealthCheckTags` e `MapLumiaHealthChecks`: **não há cópia, espelho nem tipo de repasse**. É uma **mudança incompatível no `Api`** (os namespaces mudam), e por isso **os dois consumidores existentes, Vault e Flashcard (`Service`), são ajustados no mesmo ciclo**.
- Quem **consulta** a saúde de outro serviço (a Presentation consulta o `health/ready` da API) usa as mesmas constantes, sem literal.

Nenhuma dependência de pacote nova.

## 2. Decisões

| Item | Decisão | Situação / origem |
|---|---|---|
| D1 | `Lumia.Foundation.AspNetCore` passa a ser o pacote de **código compartilhado entre `Api` e `Web`**; a marca de legado deixa de valer para as versões novas | Decidida pelo usuário (2026-11-27) |
| D2 | **Constantes** `LumiaHealthCheckPaths` (`Live`, `Ready`) e `LumiaHealthCheckTags` (`Ready`) no namespace **`LumiaFoundation.AspNetCore.HealthChecks`**, pasta `HealthChecks/`. **Extensão** `MapLumiaHealthChecks` na classe `HealthCheckEndpointExtensions`, namespace **`LumiaFoundation.AspNetCore.Commons.Extensions`**, pasta `Commons/Extensions/`. Mesmos nomes de tipo e de método de hoje; só o namespace muda | Decidida pelo usuário (2026-11-29) |
| D3 | **Fonte única.** O `Api` **remove** os três tipos e passa a **depender do `AspNetCore`** (`ProjectReference`, e dependência de pacote ao publicar); o `Web` também. Sem cópia, sem tipo de repasse, sem `TypeForwardedTo`. Consequência: **mudança incompatível no `Api`**, com `Vault` e `Flashcard.Service` ajustados juntos | Decidida pelo usuário (2026-11-29) |
| D4 | **Remover** `LegacyPackageMarker` (nada o referencia, conferido) e a mensagem de obsoleto nas versões novas; descrição e README novos. A depreciação do NuGet é por versão: a 0.31.0 pode continuar marcada | Decidida (2026-11-27) |
| D5 | **`ConfigureHealthChecks()` não é da Foundation.** Ele continua sendo **método local de cada host** (`Service/Extensions/ServiceExtensions.cs` no Vault e no Flashcard), porque registra as verificações específicas do host. A Foundation oferece só as constantes e o `MapLumiaHealthChecks`. A Presentation do Flashcard terá o seu, local (spec 0006) Decidida pelo usuário (2026-11-29), opção A. A spec anterior supunha um `ConfigureHealthChecks` na Foundation; ele não existe. Um método da Foundation só chamaria `AddHealthChecks()`, e a lista de verificações (contextos, nomes, verificação da API) é do host |
| D6 | `MapLumiaHealthChecks` **mantém** a assinatura e o retorno atuais (`IEndpointRouteBuilder`) e o comportamento atual, inclusive `AllowAnonymous` nas duas rotas. **Sem** construtor de convenções: a isenção do limite de taxa é desnecessária, porque não há limitador global (spec 0008, D2; ADR 0013), só políticas nomeadas por rota | Decidida pelo usuário (2026-11-29) |
| D7 | Versões: `Lumia.Foundation.AspNetCore`, `Lumia.Foundation.AspNetCore.Api` e `Lumia.Foundation.AspNetCore.Web` em **0.33.0** (o `Api` por mudança incompatível, aceitável em 0.x). Publicação em uma só tag; o pacote `AspNetCore` sai antes (Passo 7) | Decidida pelo usuário (2026-11-29) |
| D8 | Nenhuma dependência de pacote nova: o `AspNetCore` ganha só a `FrameworkReference` a `Microsoft.AspNetCore.App` | regras do projeto |
| D9 | Incluir `LumiaFoundation.AspNetCore` e `LumiaFoundation.AspNetCore.Test` no `LumiaFoundation.slnx` (hoje estão **fora**, então o `dotnet test` da solution e o workflow de publicação não os enxergam) | Decidida pelo usuário (2026-11-29) |
| D10 | Criar o **ADR 0002 da Foundation** ("`AspNetCore` volta como pacote compartilhado"), que substitui os itens 2 e 6 do ADR 0001. Rascunho entregue junto desta spec | Decidida pelo usuário (2026-11-29) |

## 3. Por que fonte única, e o que ela custa

- **Por quê.** Duas implementações do mesmo contrato (a ideia anterior, com `Api` intocado) podem divergir, exigem teste de paridade e deixam dois namespaces com os mesmos nomes (ambiguidade em quem importa os dois). Com fonte única o contrato tem um dono, e não há ambiguidade possível.
- **Custo.** Quem hoje usa `LumiaFoundation.AspNetCore.Api.HealthChecks` ou chama `MapLumiaHealthChecks()` tem de ajustar os `using`. São dois consumidores conhecidos, ambos tratados nesta spec: **Flashcard `Service`** (Passo 8) e **Vault `Service`** (instruções à parte). O `EFRepository` **não** referencia os tipos de saúde (conferido), então não é afetado.
- **Dependência do `Api` e do `Web` no `AspNetCore`.** O `AspNetCore` só tem `FrameworkReference`, então não arrasta pacote nenhum. Todo host passa a restaurar mais um pacote pequeno, inclusive o Vault `Presentation` se atualizar o `Web`.
- **Regra do pacote** (vai no README): só entra no `AspNetCore` código usado por **`Api` e `Web`**; o que é de um só vai para o pacote dele.

## 4. Verificações já feitas (código da Foundation em 2026-11-29; não repetir)

- **`Api`:** `HealthChecks/LumiaHealthCheckPaths.cs` e `HealthChecks/LumiaHealthCheckTags.cs` (namespace `LumiaFoundation.AspNetCore.Api.HealthChecks`; `Live` = `/health/live`, `Ready` = `/health/ready`; tag `Ready` = `ready`) e `Commons/Extensions/HealthCheckEndpointExtensions.cs` (namespace `LumiaFoundation.AspNetCore.Api.Commons.Extensions`).
- **`MapLumiaHealthChecks(this IEndpointRouteBuilder)`:** retorna `IEndpointRouteBuilder`; `ArgumentNullException.ThrowIfNull`; usa `MapHealthChecks` do framework com `HealthCheckOptions`; **Live:** `Predicate = _ => false`; **Ready:** `Predicate = registration => registration.Tags.Contains(LumiaHealthCheckTags.Ready)`; `.AllowAnonymous()` nas duas. **Não define** `ResponseWriter` nem `ResultStatusCodes`: valem os padrões do framework (texto `text/plain` com o nome do estado; `Healthy` 200, **`Degraded` 200 com corpo `Degraded`**, `Unhealthy` 503).
- **Não existe** `ConfigureHealthChecks()` na Foundation. Existe como método **local** em `Service/Extensions/ServiceExtensions.cs` do Vault e do Flashcard.
- **Testes atuais do `Api`:** `Api.Test/Commons/Extensions/HealthCheckEndpointExtensionsTests.cs` (7 testes: liveness com readiness `Unhealthy`; readiness `Healthy`; readiness `Unhealthy` sem detalhes; verificação sem tag ignorada; rotas anônimas com política exigindo usuário; `ArgumentNullException`; constantes). Hospedam com `HostBuilder` + `UseTestServer`. **Esses testes se mudam** para o `AspNetCore.Test` (Passo 5).
- **`AspNetCore` (0.31.0):** contém só `LegacyPackageMarker` (com `[Obsolete]`); `.csproj` **sem** `FrameworkReference`, com descrição, tags e notas de versão de legado. **Nada** referencia o marcador. O `AspNetCore.Test` existe, referencia o `AspNetCore` e o `Http.Client`, usa xUnit, Moq e `Microsoft.AspNetCore.TestHost` 10.0.13, e hoje não tem nenhum teste (só `FakeLoggerManager`).
- **Solution:** `LumiaFoundation.slnx` **não** lista `AspNetCore` nem `AspNetCore.Test`.
- **Workflow de publicação** (`.github/workflows/publish-nuget.yml`): em tag `v*`, roda `dotnet test LumiaFoundation.slnx`, detecta pacotes cuja `PackageId`/`PackageVersion` mudou desde a tag anterior, empacota na ordem de `git ls-files *.csproj` e envia com `--skip-duplicate`. Com os três projetos em 0.33.0, os três são publicados; o `AspNetCore` vem antes do `Api` e do `Web` na ordem alfabética.
- **Consumidores:** Vault `Service` (`Service.csproj`: `Api` 0.32.1; `Program.cs`, `Extensions/ServiceExtensions.cs` e `Service.Test/Extensions/ServiceExtensionsTests.cs` usam os tipos) e Flashcard `Service` (`Service.csproj`: `Api` 0.32.1; `Program.cs` e `Extensions/ServiceExtensions.cs` usam os tipos). O Vault `Presentation` (`Web` 0.32.1) **não** usa saúde.
- **Achado no Flashcard `Service`:** `Program.cs` chama `ConfigureHealthChecks()` **e depois** `AddHealthChecks().AddDbContextHealthCheck<FlashcardDbContext>(name: "banco-dominio", ...)`: a mesma verificação é registrada duas vezes com o mesmo nome, o que o framework rejeita (nomes duplicados) quando o serviço de saúde é resolvido. Corrigir no Passo 8.

## 5. Atenção antes de começar

1. **Comportamento idêntico ao de hoje.** Mover, não reinterpretar: mesmos caminhos, mesma tag, mesmo `Predicate`, mesmo `AllowAnonymous`, mesmos padrões de resposta. Copiar o código existente do `Api` para o `AspNetCore` e **só depois** apagá-lo do `Api` (Passo 2 e 3 numa mesma entrega, build verde no fim de cada passo).
2. **Resposta mínima.** Nunca escrever nome de verificação, descrição, duração, exceção ou dado de conexão no corpo ou em cabeçalho. É decisão de segurança (a Presentation é publicada). Se um dia for preciso mudar, exige ADR.
3. **Anônimo por desenho.** As duas rotas ficam acessíveis sem autenticação, **mesmo** com política de autorização padrão (fallback policy).
4. **Constantes em um lugar só.** Nenhum literal `"ready"`, `"/health/live"` ou `"/health/ready"` fora delas e do teste de contrato (e dos scripts de shell, que não podem importar constante: ver riscos).
5. **A única remoção** de tipo público é a dos três tipos de saúde do `Api` e a do `LegacyPackageMarker`. **Parar e perguntar** se algo mais precisar sair.
6. **Não registrar verificação nenhuma por padrão.** O `MapLumiaHealthChecks` só mapeia as rotas; cada host registra as suas.
7. **Publicar antes** de as specs 0006 e 0004 (ajuste), e o Vault, serem aplicadas. O mantenedor usa o NuGet e uma pasta local (`~/NuGetPackages`); seguir o procedimento das versões anteriores.

## 6. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Onde |
|---|---|---|
| 0 | Conferência rápida e linha de base | Foundation (sem alterações) |
| 1 | Preparar o `AspNetCore` e a solution | `AspNetCore`, `.slnx` |
| 2 | Constantes de caminho e de tag | `AspNetCore`, `AspNetCore.Api` |
| 3 | `MapLumiaHealthChecks` | `AspNetCore`, `AspNetCore.Api` |
| 4 | `Api` e `Web` passam a depender do `AspNetCore` | `AspNetCore.Api`, `AspNetCore.Web` |
| 5 | Testes | `AspNetCore.Test`, `AspNetCore.Api.Test` |
| 6 | Documentação e ADR | READMEs, guias, ADR 0002 |
| 7 | Versão e publicação | três pacotes |
| 8 | Adoção no Flashcard `Service` | Flashcard |
| 9 | Fechamento | docs |

O **Vault** é ajustado em paralelo ao Passo 8, pelas instruções do repositório dele; precisa dos pacotes do Passo 7 publicados.

---

## Passo 0: Conferência rápida e linha de base

**Não alterar nada.** O inventário principal já está na seção 4. Falta só:

1. `dotnet build` e `dotnet test` da solution atual: verdes (linha de base). Anotar a quantidade de testes por projeto.
2. `dotnet build` do `AspNetCore.Test` isolado (ele está fora da solution): compila? Se **não** compilar (por exemplo, falta o pacote do Logger para o `FakeLoggerManager`), **parar e perguntar** antes de mexer.
3. Buscar de novo, na Foundation inteira, por `LumiaHealthCheck`, `MapLumiaHealthChecks` e `HealthCheckEndpointExtensions`: o resultado esperado é só o `Api`, o `Api.Test` e os documentos listados no Passo 6. Se aparecer outro uso (por exemplo, `Auth`), **parar e perguntar**.
4. Conferir que nenhum outro repositório do mantenedor, além de Vault e Flashcard, usa `Lumia.Foundation.AspNetCore.Api`. Se usar, ele entra no mesmo ciclo.

**Critério de pronto:** linha de base registrada; divergências em relação à seção 4 listadas, sem corrigir.

---

## Passo 1: Preparar o `AspNetCore` e a solution

- **`FrameworkReference`** a `Microsoft.AspNetCore.App` no `.csproj` do `AspNetCore` (D8). **Nenhum `PackageReference` novo.**
- **Remover** `LegacyPackageMarker.cs` (D4).
- **Metadados do pacote:** descrição nova ("Código ASP.NET Core compartilhado entre `Lumia.Foundation.AspNetCore.Api` e `Lumia.Foundation.AspNetCore.Web`"); `PackageTags` coerentes (por exemplo `aspnetcore;healthchecks;shared`); sem texto de obsoleto. As notas de versão ficam para o Passo 7.
- **Solution:** incluir `LumiaFoundation.AspNetCore` e `LumiaFoundation.AspNetCore.Test` no `LumiaFoundation.slnx` (D9), na ordem alfabética do arquivo.
- **README do pacote** (`docs/readme.md`): reescrever com o propósito novo e a **regra do pacote** (seção 3). O texto atual descreve o pacote legado (inclusive exemplos de `AddServicesFromAssembly` que hoje pertencem ao `Api`); **remover** esses exemplos.

**Critério de pronto:** a solution compila com os dois projetos novos, **sem** aviso de obsoleto vindo do `AspNetCore`.

---

## Passo 2: Constantes de caminho e de tag

- Em `AspNetCore/HealthChecks/`: **`LumiaHealthCheckPaths`** (classe estática, constantes `Live` e `Ready`, valores **iguais** aos de hoje) e **`LumiaHealthCheckTags`** (classe estática, constante `Ready`, valor igual), no namespace `LumiaFoundation.AspNetCore.HealthChecks` (D2). Copiar os comentários XML atuais.
- Em `AspNetCore.Api`: **apagar** `HealthChecks/LumiaHealthCheckPaths.cs` e `HealthChecks/LumiaHealthCheckTags.cs` (a pasta some). Isso só compila depois do Passo 3 e do Passo 4 (o `Api` precisa referenciar o `AspNetCore`); por isso, fazer os Passos 2 a 4 na mesma entrega, em commits separados, com o build verde ao final do Passo 4.
- Comentário em português nas constantes: hosts Web também as usam para **consultar** a saúde de outro serviço.

**Critério de pronto:** compila; o teste de constantes do Passo 5 passa.

---

## Passo 3: `MapLumiaHealthChecks`

- Em `AspNetCore/Commons/Extensions/`, classe estática **`HealthCheckEndpointExtensions`**, namespace `LumiaFoundation.AspNetCore.Commons.Extensions` (D2), com o método **`MapLumiaHealthChecks(this IEndpointRouteBuilder)`**, retorno `IEndpointRouteBuilder`, **mesmo corpo** do atual (D6). Copiar o comentário XML, trocando a referência de tipo para o namespace novo.
- Em `AspNetCore.Api`: **apagar** `Commons/Extensions/HealthCheckEndpointExtensions.cs`.
- O `Api` continua com outras extensões no namespace `LumiaFoundation.AspNetCore.Api.Commons.Extensions` (`ServiceCollectionExtensions`, OpenAPI). **Não** mover nenhuma delas.

**Critério de pronto:** compila (junto com o Passo 4); um host mínimo responde nas duas rotas.

---

## Passo 4: `Api` e `Web` passam a depender do `AspNetCore`

- **`AspNetCore.Api`:** acrescentar `ProjectReference` ao `AspNetCore`, no padrão das demais referências do `.csproj`.
- **`AspNetCore.Web`:** o mesmo.
- **Nenhum código novo** no `Api` nem no `Web` além da remoção do Passo 2 e 3: os hosts usam os tipos do `AspNetCore`, que chegam de forma transitiva.
- Conferir que o pacote gerado de cada um declara a dependência de `Lumia.Foundation.AspNetCore` na versão do Passo 7.

**Critério de pronto:** a solution compila; `dotnet pack` do `Api` e do `Web` lista a dependência do `AspNetCore`.

---

## Passo 5: Testes

xUnit, hosts mínimos de teste (`HostBuilder` + `UseTestServer`, como o `Api.Test` faz hoje), nomes `<Membro>_When<Condicao>_<Resultado>` (ou o padrão já usado no arquivo movido). **Sem Docker.**

### 5.1 Mover

- **Mover** `HealthCheckEndpointExtensionsTests.cs` do `AspNetCore.Api.Test` para o `AspNetCore.Test` (pasta `Commons/Extensions/`), ajustando namespace e `using` para os do `AspNetCore`. **Não** deixar cópia no `Api.Test`. Os 7 testes existentes continuam, com o mesmo nome, inclusive o de constantes, que fixa os literais `"/health/live"`, `"/health/ready"` e `"ready"` **como contrato** (único lugar com literais).
- No `AspNetCore.Test.csproj`, se algum pacote de teste faltar (por exemplo `Microsoft.AspNetCore.TestHost`, que já existe), usar o **já presente**; **nenhum pacote novo**.

### 5.2 Acrescentar (comportamento que hoje não tem teste)

- `Ready_WhenReadyCheckIsDegraded_ReturnsOkWithDegradedBody` (fixa o comportamento atual: 200, corpo `Degraded`)
- `Live_WhenReadyCheckExists_DoesNotExecuteCheck` (a verificação de teste conta execuções; zero na liveness)
- `Responses_WhenAnyEndpoint_HaveTextPlainContentType`
- `Responses_WhenReadyCheckFails_BodyHasOnlyStatusAndNoExceptionText` (corpo exatamente `Unhealthy`; sem nome nem exceção; reforça a decisão de segurança)
- `Endpoints_WhenOtherHealthPath_ReturnsNotFound` (por exemplo `/health` e `/health/outra`: só as duas rotas existem)

### 5.3 Arquitetura e pacote

- Conferência do pacote (manual, na validação): `Api` e `Web` declaram dependência do `AspNetCore`; o `AspNetCore` não declara dependência de pacote nenhuma.
- O `Api.Test` e o `Web.Test` **continuam verdes sem alteração**, exceto pela remoção do arquivo movido.

**Critério de pronto:** `dotnet test` da solution inteira verde, com `AspNetCore.Test` agora incluído.

---

## Passo 6: Documentação e ADR

- **README do `AspNetCore`:** propósito, regra do pacote, seção "Health checks" (rotas, resposta mínima, comportamento de `Degraded`, tag de readiness, como registrar uma verificação com a tag, exemplo de `Program.cs` com `MapLumiaHealthChecks()` e os dois `using`).
- **README do `AspNetCore.Api`:** a seção "Endpoints de health checks" passa a apontar para o `AspNetCore` e traz o `using` novo; acrescentar a **nota de migração** da 0.33.0 (tabela antigo → novo, seção 8).
- **README do `AspNetCore.Web`:** nota curta: saúde vem do `AspNetCore`, como usar (inclui consultar a saúde de outro serviço com `LumiaHealthCheckPaths`).
- **README da raiz:** tabela de pacotes (linha do `AspNetCore` deixa de ser "legado"; versões), grafo de dependências (`Api --> AspNetCore`, `Web --> AspNetCore`, sem `Legacy`) e a árvore de pastas.
- **`Docs/GUIA-USO-LUMIA-FOUNDATION.md`:** a linha de pacotes do `AspNetCore` (hoje "Legado"), a menção de saúde e o exemplo de `app.MapLumiaHealthChecks()` com o `using` novo.
- **ADR 0002 da Foundation** (D10): usar o rascunho entregue junto; marcar o ADR 0001 como "parcialmente substituído pelo 0002 (itens 2 e 6)".
- **Guia de Integração (`GUIA-INTEGRACAO-API-E-ERROS.md`, no projeto do Flashcard):** na seção 6, o parágrafo sobre o pacote legado (agora é compartilhado); na seção 15, "As rotas são constantes da Foundation..." passa a citar o namespace novo e o `MapLumiaHealthChecks` do `AspNetCore`; na seção 18, trocar o link de `HealthCheckEndpointExtensions` para o arquivo do `AspNetCore`.

---

## Passo 7: Versão e publicação

- `AspNetCore`, `Api` e `Web` em **0.33.0** (D7, se aprovado), com notas de versão:
  - `AspNetCore`: "O pacote deixa de ser legado e passa a conter código compartilhado entre `Api` e `Web`. Adiciona `LumiaHealthCheckPaths`, `LumiaHealthCheckTags` (`LumiaFoundation.AspNetCore.HealthChecks`) e `MapLumiaHealthChecks` (`LumiaFoundation.AspNetCore.Commons.Extensions`). Remove `LegacyPackageMarker`."
  - `Api`: "**Incompatível.** `LumiaHealthCheckPaths`, `LumiaHealthCheckTags` e `MapLumiaHealthChecks` foram movidos para `Lumia.Foundation.AspNetCore`, que o `Api` passa a referenciar. Ajuste os `using` (ver README)."
  - `Web`: "Passa a depender de `Lumia.Foundation.AspNetCore` 0.33.0. Sem mudança de API pública."
- Publicar pela tag `v*` do workflow (ele detecta os três) e **também** na pasta local `~/NuGetPackages`, como nas versões anteriores. **Não** marcar as versões novas como obsoletas.
- Conferir com um projeto descartável que referencia **só o `Api`** 0.33.0 (e outro, só o `Web` 0.33.0): `dotnet restore` traz o `AspNetCore` 0.33.0 e uma chamada de `MapLumiaHealthChecks()` (com os dois `using`) compila.

---

## Passo 8: Adoção no Flashcard `Service`

Feito **depois** da publicação do Passo 7, no repositório do Flashcard, em commits próprios:

1. **`Service/Service.csproj`:** `Lumia.Foundation.AspNetCore.Api` de 0.32.1 para **0.33.0**. **Não** acrescentar o `AspNetCore` como referência direta (chega pelo `Api`). Conferir em `dotnet list Service package --include-transitive`.
2. **`Service/Extensions/ServiceExtensions.cs`:** trocar `using LumiaFoundation.AspNetCore.Api.HealthChecks;` por `using LumiaFoundation.AspNetCore.HealthChecks;`.
3. **`Service/Program.cs`:** trocar o mesmo `using` e acrescentar `using LumiaFoundation.AspNetCore.Commons.Extensions;` (o `MapLumiaHealthChecks()` mudou de namespace; o `using ...Api.Commons.Extensions` **continua**, pelas outras extensões).
4. **Corrigir o registro duplicado** da seção 4: no bloco `#region Saúde`, **manter só** `builder.Services.ConfigureHealthChecks();` e **apagar** o `AddHealthChecks().AddDbContextHealthCheck<FlashcardDbContext>(...)` seguinte (o `ConfigureHealthChecks` já registra a mesma verificação, com o mesmo nome e a tag). A constante `DomainDatabaseCheckName` continua sendo a única fonte do nome.
5. **Teste** (sem Docker, xUnit): `Saude_WhenConfigureHealthChecksChamado_RegistraUmaVerificacaoDeBancoComTagReady` (um registro, nome `banco-dominio`, contém `LumiaHealthCheckTags.Ready`) e um teste de host que prova que `GET /health/live` responde 200 **sem** subir banco (a readiness, com o banco real, é conferida na validação). Se a `Service.Test` ainda não tiver infraestrutura de host, usar `WebApplicationFactory`/`TestServer` conforme a spec 0004; **parar e perguntar** se isso exigir pacote novo.
6. Atualizar o texto das specs 0004 e 0006 (entregues junto) e o README do `Service`.

**Critério de pronto:** `dotnet build` e `dotnet test` do Flashcard verdes; `GET /health/live` responde `200` e `Healthy` com o `Service` rodando; `GET /health/ready` responde `200` com o banco disponível e `503` com o banco indisponível.

---

## Passo 9: Fechamento

- **Flashcard, spec 0006:** o Passo 0 confirma as versões publicadas; o texto já foi ajustado para o desenho novo (a Presentation referencia só o `Web` 0.33.0 e tem seu próprio `ConfigureHealthChecks` local).
- **Flashcard, spec 0004:** texto ajustado (D16, itens do Passo 0 e do Passo 3, versão do `Api`); o Passo 8 desta spec é a aplicação.
- **ADR 0020 (Flashcard):** registrar que o `MapLumiaHealthChecks`, no `Service` e na Presentation, vem do pacote `AspNetCore`.
- **Vault:** instruções aplicadas e `docker compose` validado (ver o arquivo do Vault).
- Marcar o **Status** desta spec como "implementada (data)".
- Commits em português, um por passo.

---

## 7. Validação ponta a ponta

1. `dotnet build` e `dotnet test` na solution da Foundation: verdes, sem avisos novos (inclusive **nenhum aviso de obsoleto** do `AspNetCore`), com `AspNetCore` e `AspNetCore.Test` incluídos.
2. `Api.Test` e `Web.Test` verdes, sem outra alteração além da remoção do arquivo de saúde movido.
3. `dotnet pack` e inspeção dos três `.nupkg`: `Api` e `Web` dependem de `Lumia.Foundation.AspNetCore` 0.33.0; o `AspNetCore` não depende de pacote nenhum.
4. Num host mínimo que referencia **apenas o `Api`** 0.33.0, e noutro só o `Web` 0.33.0: `curl -i /health/live` → `200`, corpo `Healthy`; `curl -i /health/ready` com uma verificação com tag que falha → `503`, corpo `Unhealthy`, sem outro texto.
5. `dotnet list package --include-transitive` do host mínimo mostra `Lumia.Foundation.AspNetCore` 0.33.0.
6. `dotnet list package --vulnerable --include-transitive` no `AspNetCore`, no `Api` e no `Web`: sem pacote vulnerável.
7. Flashcard `Service` (Passo 8) e Vault `Service` (instruções dele): rotas de saúde respondem como antes, e a `docker compose` do Vault mostra a `api` saudável.
8. `git diff` da Foundation: remoções **só** dos três tipos de saúde no `Api`, do `LegacyPackageMarker` e do arquivo de testes movido.

## 8. Migração para quem consome (resumo; também vai na nota de versão do `Api`)

| Antes (`Api` 0.32.x) | Depois (0.33.0) |
|---|---|
| `using LumiaFoundation.AspNetCore.Api.HealthChecks;` | `using LumiaFoundation.AspNetCore.HealthChecks;` |
| `MapLumiaHealthChecks()` via `using LumiaFoundation.AspNetCore.Api.Commons.Extensions;` | acrescentar `using LumiaFoundation.AspNetCore.Commons.Extensions;` (manter o `using` do `Api` se usar outras extensões dele) |
| `PackageReference` do `Api` 0.32.x | `Api` **0.33.0**; o `AspNetCore` chega de forma transitiva |

## 9. Riscos e pontos de atenção

- **Mudança incompatível no `Api`.** Aceita (0.x) e contida: dois consumidores, ambos no mesmo ciclo. Quem ficar em 0.32.1 continua funcionando, porque o pacote antigo segue publicado.
- **Ordem de publicação e indexação do NuGet.** Os três pacotes saem na mesma tag. Pode haver uma janela curta em que o `Api` 0.33.0 já existe e o `AspNetCore` 0.33.0 ainda não foi indexado: um `restore` nesse intervalo falha e passa sozinho depois. Não aplicar os consumidores (Passo 8 e Vault) antes de os três aparecerem no NuGet.
- **Reaproveitar um pacote antes obsoleto.** Quem tiver a 0.31.0 em cache continua vendo o aviso até atualizar. A regra do pacote evita que ele vire depósito.
- **Literais fora do C#.** O `Dockerfile` e o `docker/healthcheck.sh` do Vault (e, no futuro, os do Flashcard) têm `/health/ready` como texto. Não há como importar a constante; o teste de contrato das constantes é o que protege. Mudar um valor exige atualizar os dois lados.
- **Resposta mínima.** Qualquer ajuste futuro que acrescente detalhes à resposta precisa de ADR (a Presentation é publicada).
- **`Degraded` responde 200.** É o padrão do framework e o comportamento atual; o teste do Passo 5.2 o fixa. Se algum dia a readiness precisar tratar `Degraded` como indisponível, é mudança de contrato (ADR).

## 10. Fora de escopo

- Qualquer mudança no `EFRepository` e no `Auth`.
- `ConfigureHealthChecks()` na Foundation (D5): cada host mantém o seu.
- Verificações específicas (banco, API remota): cada host registra as suas. A verificação "API pronta" da Presentation fica no Flashcard (spec 0006).
- Rotas configuráveis, detalhes na resposta, formato JSON, painel de saúde.
- Mover outros códigos (por exemplo `ErrorDetails` ou handlers) para o `AspNetCore`: cada um exige spec e análise de impacto próprias.
