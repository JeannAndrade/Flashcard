# Especificação técnica: Host da `Presentation` (Flashcard)

- Data: 2026-11-27
- Status: **implementada (2026-11-29)** (D4, D5, D6 com limite de **5 s**, D8 e D10 confirmados pelo usuário; health checks compartilhados conforme spec 0007)
- ADRs relacionados: 0003, 0007, 0013 (o limitador é a spec 0008), 0014 (autenticação é a fase 2), 0018, 0019, 0020, 0021, 0022
- Repositórios afetados: **Flashcard** (`Presentation`, `Presentation.Test`, raiz). A `LumiaFoundation` **não** é alterada por esta spec (consome o `Logger` 0.6.0 da spec 0002 e os health checks do pacote compartilhado `AspNetCore` da spec 0007).
- Depende das specs 0001 (esqueleto, **inclusive o Passo 2B**: sem `Presentation.Client`), 0002 (Logger 0.6.0 **publicado**) e **0007** (health checks no pacote compartilhado `Lumia.Foundation.AspNetCore` da Foundation, com o `Web` apontando para ele, versões **publicadas**; decidido pelo usuário em 2026-11-27). **Não** depende da spec 0004 em tempo de execução (os testes usam uma API falsa), mas segue o mesmo desenho de logging e de pipeline.

> Este documento é uma especificação para outro dev implementar. Não contém código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório.

---

## 1. Resumo

Monta o host da `Presentation` do Flashcard: um **Blazor Web App** com **SSR estático por padrão** e a infraestrutura de **interatividade Server** pronta (sem nenhuma ilha ainda), **sem HTTPS, sem HSTS e sem cabeçalhos encaminhados** (ADR 0021), **NLog ligado ao framework** com o mesmo `nlog.config` do `Service` (ADR 0020), **health checks** (liveness e readiness que verifica a API), configuração obrigatória do endereço da API validada na inicialização, e as **páginas globais** de erro, não encontrado e status (ADR 0018). Mostra o `TraceId` na tela de erro (ADR 0020).

**Fora desta spec, de propósito:**

- autenticação, cookie, sessão, `AddLumiaApiClient`, `ITokenStore`, `ApiUnauthorizedExceptionHandler` e os clientes de recurso (fase 2, spike do ADR 0014);
- o limitador de taxa e o interruptor de cadastro (spec 0008);
- `ActivitySource` e `ActivityListener` das ilhas (spike da fase 2; ver D10);
- qualquer página de negócio (Pasta, Cartão, Estudo) e qualquer ilha;
- middleware que grava o dono na `Activity` (precisa da autenticação; fase 2);
- Dockerfile e `docker compose` (spec 0009).

## 2. Decisões

| Item | Decisão | Situação / origem |
| --- | --- | --- |
| D1 | Blazor Web App com **somente** interatividade Server. SSR por padrão; nenhum render mode global. Sem WebAssembly e sem modo Auto | Decidida: ADR 0007, spec 0001 D16 |
| D2 | HTTP somente: sem `UseHttpsRedirection`, sem `UseHsts`, sem certificado, sem `UseForwardedHeaders`, sem CSP de site, sem cabeçalhos adicionais de segurança. `launchSettings` só com perfil `http` | Decidida: ADR 0021, ADR 0013 item 6 |
| D3 | `AddNLog()` depois de `ClearProviders()` e `SetMinimumLevel(Trace)`; `nlog.config` com o **mesmo conteúdo** do `Service` (spec 0004, seção 3.3: alvos `jsonFile` e `console`, `<extensions>`, variável `minLevel`, três regras com `final`). `Lumia.Foundation.Logger` sobe de **0.5.1 para 0.6.0** | Decidida: ADR 0020, spec 0002 e 0004 |
| D4 | Endereço da API na chave **`FlashcardApi:BaseAddress`** (variável de ambiente `FlashcardApi__BaseAddress`). Obrigatória, **sem valor padrão** em nenhum ambiente, validada na inicialização (`ValidateOnStart` com validador de opções, o mesmo mecanismo da spec 0005). Deve ser URI absoluta `http` ou `https`. O valor **não é segredo**, mas não vai para `appsettings` (assim não existe valor de reserva; ADR 0009) | **Proposta** (nome da chave; no Vault é `VaultApi:BaseAddress`) |
| D5 | **Não** registrar `AddLumiaApiClient` nesta spec. Motivo (guia, seção 16): o método **não registra `ITokenStore`**, e o `BearerTokenHandler` o exige; o store por `sid` é o spike da fase 2. Registrar agora criaria um cliente que falha ao ser resolvido. A chave `FlashcardApi:BaseAddress` já é lida e validada aqui; o registro do cliente a reutiliza depois | **Proposta** |
| D6 | **Liveness:** processo vivo, sem executar verificação. **Readiness:** verifica a API com um `HttpClient` **nomeado, sem autenticação**, chamando o endpoint de **readiness da API** (`health/ready`), com tempo limite de 5 segundos. Resposta só `Healthy` ou `Unhealthy`, texto puro | **Proposta** (alternativas na seção 3, item 1) |
| D7 | A verificação da API é uma classe `IHealthCheck` própria da Presentation, registrada com a tag `LumiaHealthCheckTags.Ready`. **`ConfigureHealthChecks()` é método local da Presentation** (`Presentation/Extensions`), como no `Service`: não existe na Foundation. `MapLumiaHealthChecks()` (namespace `LumiaFoundation.AspNetCore.Commons.Extensions`) e as constantes `LumiaHealthCheckPaths` e `LumiaHealthCheckTags` (namespace `LumiaFoundation.AspNetCore.HealthChecks`) vêm do pacote compartilhado **`Lumia.Foundation.AspNetCore`** (**spec 0007**, fonte única: o `Api` e o `Web` dependem dele e **não** têm mais cópia). A Presentation **nunca** referencia o `AspNetCore.Api` | Decidida pelo usuário (2026-11-27): código compartilhado entre `Api` e `Web` no pacote `AspNetCore` |
| D8 | Páginas globais: **`Home`** mínima (SSR, só confirma que o host funciona), **`Error`**, **`NotFound`** e **`Status`** (código genérico). As páginas de exemplo do template (`Counter`, `Weather` e semelhantes) são apagadas. O estado da página de status é **reexecutado** (`UseStatusCodePagesWithReExecute`), mantendo o código HTTP original | **Proposta** (seção 3, item 3) |
| D9 | A tela de erro mostra o **`TraceId` da `Activity` da requisição** (e, se não houver `Activity`, o `TraceIdentifier` do `HttpContext`), por uma classe pequena e testável. Nunca mostra mensagem de exceção, pilha ou tipo | Decidida: ADR 0020 (desenho: proposta) |
| D10 | `ActivitySource`, `ActivityListener` e a abertura de `Activity` em torno das chamadas à API **ficam no spike da fase 2**: dependem do ponto de integração com o `IApiConnection`, que ainda não existe. O item 2 em aberto do ADR 0020 continua aberto | **Proposta** |
| D11 | Testes da Presentation **sem Docker**: `WebApplicationFactory` com a API **falsa** (`HttpMessageHandler` de teste). `Presentation.Test` referencia só `Presentation` (spec 0001, D12): **não** usa o `Test.Suporte`, então a fábrica e o ajudante de log ficam no próprio `Presentation.Test` (duplicação aceita e documentada). O bUnit **não** entra agora: não há componente com lógica de ilha | **Proposta** |
| D12 | `public partial class Program` na Presentation, para a fábrica de testes | Decidida: mesmo padrão da spec 0004 (D13) |
| D13 | `UseAntiforgery()` fica no pipeline (exigência do Blazor Web App). As **flags dos cookies** (`HttpOnly`, `SameSite=Lax`, `SecurePolicy=SameAsRequest`, ADR 0021 item 4, ainda *Proposta*) são configuradas na spec da fase 2, junto com o cookie de autenticação: nesta spec o antiforgery usa os padrões do ASP.NET Core | Decidida: ADR 0021 (portão antes da fase 2) |

## 3. Pontos que dependem da sua confirmação

1. **Readiness da Presentation (D6).** Opções:
   - **A (recomendada): chamar `health/ready` da API.** Prós: a Presentation só se declara pronta se a API **e o banco** respondem; é o que o ADR 0020 pede ("readiness que verifica se a API responde"). Contras: uma oscilação do banco deixa a Presentation não pronta por alguns segundos (no `compose` isso só marca o contêiner como `unhealthy`, não o reinicia).
   - **B: chamar `health/live` da API.** Prós: independe do banco. Contras: a Presentation aparece pronta mesmo sem banco, e toda tela falha.
   - **C: sem verificar a API.** Prós: simples. Contras: contraria o ADR 0020.
   - Observação: o caminho de readiness da API vem da **constante do pacote compartilhado** (`LumiaHealthCheckPaths.Ready`, spec 0007), **a mesma** que o `Service` usa (fonte única). Não há literal duplicado na Presentation.
2. ~~Onde estão `MapLumiaHealthChecks` e a tag de readiness?~~ **Resolvido (2026-11-27):** não existiam no `Web`; o usuário decidiu colocá-los no pacote compartilhado `Lumia.Foundation.AspNetCore` (antes obsoleto e vazio). É a **spec 0007** (Foundation), que precisa estar **implementada e publicada** antes desta. As opções `MapHealthChecks` nativo e referência ao `Api` ficam descartadas.
3. **Páginas de status (D8).** Opções:
   - **A (recomendada): `/status/{codigo}` genérica + `NotFound` própria.** 404 mostra "página não encontrada"; qualquer outro status sem corpo mostra "não foi possível concluir a solicitação (código N)". O código HTTP original é mantido.
   - **B: como o template do .NET 10 (`/not-found` para tudo).** Prós: zero código. Contras: um 403 ou 400 sem corpo mostraria "página não encontrada", o que engana.
4. **Chave `FlashcardApi:BaseAddress` (D4).** Confirmar o nome. Em desenvolvimento, o valor vem do `environmentVariables` do perfil `http` do `launchSettings.json` (arquivo local de desenvolvimento, sem segredo), e no `compose` (spec 0009) vem do ambiente do serviço.
5. **Registro do cliente da API fora desta spec (D5)** e **`ActivitySource` das ilhas fora desta spec (D10).** Confirmar o adiamento para o spike da fase 2.
6. ~~Pacotes e versões (Passo 1).~~ **Decidido (2026-11-27):** `AspNetCore`, `Api` e `Web` em 0.33.0 (revisão de 2026-11-29: o `Api` também sobe, pela spec 0007). A Presentation referencia **só o `Web` 0.33.0**, que traz o `AspNetCore` de forma transitiva e já fixa a versão mínima dele; **sem referência direta** ao `AspNetCore` (não há ganho).

## 4. Verificações já feitas (não repetir)

Vindas do Guia de Integração atualizado (2026-11-27) e das specs anteriores:

- `Lumia.Foundation.Logger` **0.6.0**: assembly **`LumiaFoundation.Logger`** (usado em `<extensions>`); `ILoggerManager` com `LogDebug`, `LogWarn`, `LogInfo`, `LogError` (não existe `LogWarning`); `ConfigureLoggerService()` registra só o `ILoggerManager`; o Vault carrega o config por `LoggerManager.LoadConfigurationFromFile(...)` e **não** chama `AddNLog()`, que o Flashcard chama (spec 0004, D2).
- `AddLumiaApiClient(baseAddress, configureClient, configureAuthentication)`: **não** registra `ITokenStore`; `AddApiSignInService()` registra `SessionTokenStore` incondicionalmente (o store por `sid` o substitui na fase 2). Nada disso entra aqui.
- `ApiUnauthorizedExceptionHandler` só vale para requisições HTTP; nas ilhas o circuito trata o 401 (fase 2).
- `MapLumiaHealthChecks()` não aceita rotas configuráveis (a spec 0007 move o código do `Api` para o pacote compartilhado `AspNetCore`, com o mesmo contrato, e o `Api` deixa de tê-lo): `/health/live` (não executa verificações, texto `Healthy`) e `/health/ready` (só verificações com a tag `ready`, texto `Healthy` ou `Unhealthy`, 503 quando `Unhealthy`), anônimas.
- `ErrorDetails` (`LumiaFoundation.Abstractions.ErrorModel`): `StatusCode`, `Message`, `ExceptionType`, serializado em PascalCase por `ToString()`. A Presentation o recebe como `ApiException`; o tradutor de erros é da fase 3.
- O Vault tem `/Error` (Razor Page com `[IgnoreAntiforgeryToken]`, aceita GET e POST porque o middleware reexecuta a requisição original) e **não** tem páginas por status. O Flashcard acrescenta 404 e status (ADR 0018 item 6).
- O `Program.cs` atual da Presentation do Flashcard ainda tem `UseHsts()` e `UseHttpsRedirection()` (guia, seção 18); a spec 0001 (Passo 2B) já manda remover o `Presentation.Client`.
- A solution tem 11 projetos, e a regra R7 da spec 0001 limita os pacotes de terceiros da Presentation a Markdig, HtmlSanitizer e `NLog*`. **Esta spec não adiciona nenhum pacote** à Presentation além da troca de versão do Logger.

## 5. Atenção antes de começar

1. **Ordem das chamadas de log importa** (spec 0004, seção 4, itens 1 e 2): carregar o `nlog.config` antes do `AddNLog()`, e este depois de `ClearProviders()`; remover a seção `Logging` do `appsettings` do template e usar `SetMinimumLevel(Trace)`.
2. **O pipeline do Blazor tem ordem própria.** `UseStatusCodePagesWithReExecute` vem **antes** do roteamento e do (futuro) limitador (ADR 0013, item 8); `UseAntiforgery()` vem **depois** do roteamento e do ponto reservado da autenticação, e **antes** dos endpoints dos componentes. Inverter isso causa erro de antiforgery ou perda do código de status.
3. **O `/Error` é reexecutado com o método da requisição original.** Uma falha dentro de um `POST` reexecuta `/Error` como `POST`, e o endpoint de componente exige antiforgery em `POST`. A página de erro precisa **dispensar o antiforgery** (o equivalente Blazor do `[IgnoreAntiforgeryToken]` do Vault). O mecanismo exato no .NET 10 é conferido no Passo 0; se não existir um atributo de componente que o faça, **parar e perguntar**. Há um teste para isso (6.3).
4. **`Development` usa a página de desenvolvedor** do ASP.NET Core, que mostra detalhes da exceção. Isso é esperado **só** em `Development`. Os testes rodam em `Testing`, onde o `/Error` é exercitado.
5. **Nada de segredo em arquivo.** `appsettings*.json` da Presentation não pode conter senha, token nem `FlashcardApi`. O teste de 6.1 procura isso.
6. **A Presentation não referencia `Auth`, `EFRepository` nem outro projeto interno** (regras R2 e R7). O teste de arquitetura da spec 0001 precisa continuar verde.
7. **Testes de log usam configuração global do NLog.** Ficam todos numa mesma coleção do xUnit (sem paralelismo entre eles) e desmontam a configuração ao final (como na spec 0004).
8. **Arquivos estáticos:** diferente da API, a Presentation **serve** arquivos estáticos (CSS, JS do Blazor). Usar o mecanismo do template (`MapStaticAssets`), não `UseStaticFiles` solto. Conferir que o publish inclui o `nlog.config` e os ativos estáticos (seção 7).

## 6. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Projeto |
| --- | --- | --- |
| 0 | Inventário do estado atual, da Foundation e do template | (sem alterações) |
| 1 | Pacotes e referências | `Presentation`, `Presentation.Test` |
| 2 | Configuração do endereço da API | `Presentation` |
| 3 | `Program.cs`, `appsettings`, `launchSettings` e `nlog.config` | `Presentation` |
| 4 | Verificação de saúde da API | `Presentation` |
| 5 | Páginas globais (Home, Error, NotFound, Status) e `TraceId` | `Presentation` |
| 6 | Infraestrutura de teste (fábrica e API falsa) | `Presentation.Test` |
| 7 | Testes do host | `Presentation.Test` |
| 8 | READMEs | `Presentation`, `Presentation.Test`, raiz |
| 9 | Fechamento (ADRs, status) | docs |

---

## Passo 0: Inventário

**Não alterar nada.** Responder e anexar ao PR:

1. **Spec 0001 concluída?** Existe `Presentation.Client`? O `Presentation.csproj` ainda referencia o Client ou o pacote `Microsoft.AspNetCore.Components.WebAssembly.Server`? Se sim, **parar**: o Passo 2B da spec 0001 vem antes.
2. **Estado atual da Presentation:** conteúdo de `Program.cs`, `appsettings*.json`, `Properties/launchSettings.json`, árvore de `Components/` (layout, rotas, páginas), `wwwroot/` e `Presentation.csproj` (pacotes e versões).
3. **Logger 0.6.0** restaurável (a spec 0004 faz a mesma pergunta; a resposta vale para as duas).
4. **Spec 0007 concluída e publicada?** O pacote `Lumia.Foundation.AspNetCore` na versão publicada traz `MapLumiaHealthChecks()`, `LumiaHealthCheckPaths` e `LumiaHealthCheckTags` (namespaces `LumiaFoundation.AspNetCore.Commons.Extensions` e `LumiaFoundation.AspNetCore.HealthChecks`), e o `Lumia.Foundation.AspNetCore.Web` publicado depende dele? Se **não**, **parar**: a spec 0007 vem antes.
5. **`IHttpClientFactory`** disponível na Presentation (vem de `Http.Client` ou do framework): `AddHttpClient("nome")` compila sem pacote novo? Se exigir pacote, **parar e perguntar** (restrição de dependências).
6. **Template do .NET 10 gerado:** como o `Routes.razor` declara a página de não encontrado (parâmetro do `Router`); atributos da `Error.razor` (`ExcludeFromInteractiveRouting`, antiforgery); se `app.UseStatusCodePagesWithReExecute(...)` e `app.UseAntiforgery()` já estão no `Program.cs`; como o template mapeia os ativos estáticos.
7. **Antiforgery na página de erro:** qual atributo ou configuração faz o endpoint de componente aceitar `POST` sem token (seção 5, item 3).
8. `.gitignore` cobre `logs/`, `internal_logs/` e `.env` (a spec 0004 já exige).

**Critério de pronto:** respostas anexadas; divergências em relação às seções 4 e 5 listadas, sem corrigir.

---

## Passo 1: Pacotes e referências

- **`Presentation/Presentation.csproj`:**
  - `Lumia.Foundation.Logger` de 0.5.1 para **0.6.0**.
  - `Lumia.Foundation.AspNetCore.Web` de 0.32.1 para a versão **publicada pela spec 0007** (proposta 0.33.0).
  - **Não** acrescentar `Lumia.Foundation.AspNetCore` como referência direta: ele chega pelo `Web` 0.33.0 (seção 3, item 6). Conferir que o pacote aparece em `dotnet list Presentation package --include-transitive`.
  - Manter `Core` 0.13.1 e `Http.Client` 0.5.2.
  - **Nenhum pacote novo.** Nenhuma `ProjectReference`.
  - Garantir que `nlog.config` seja copiado na publicação (`CopyToPublishDirectory`) se o SDK não o fizer por padrão (conferir com `dotnet publish`, seção 8).
- **`Presentation.Test/Presentation.Test.csproj`:**
  - acrescentar `Microsoft.AspNetCore.Mvc.Testing` (versão `10.x`, igual à do `Test.Suporte`; pacote já aprovado no ADR 0019 para projetos `.Test`);
  - **não** acrescentar bUnit, Moq, FluentAssertions nem referência a `Test.Suporte`; a única `ProjectReference` continua sendo `Presentation` (R8, R9).
- Conferir que o teste de arquitetura da spec 0001 continua verde.

**Critério de pronto:** `dotnet restore` e `dotnet build` verdes; teste de arquitetura verde.

---

## Passo 2: Configuração do endereço da API

Em `Presentation/Configuracao/` (criar a pasta):

- **`ApiOptions`:** classe de opções com o endereço (`BaseAddress`, texto). Constante pública `Secao = "FlashcardApi"` e a chave completa `FlashcardApi:BaseAddress`, numa constante só (um lugar para alterar).
- **`ApiOptionsValidador`** (implementa `IValidateOptions<ApiOptions>`): falha quando o endereço é nulo, vazio ou só espaços, **não** é URI absoluta, ou o esquema não é `http` nem `https`. A mensagem é em português, cita a **chave completa** e a **variável de ambiente** correspondente (`FlashcardApi__BaseAddress`) e **não** repete o valor informado (pode ser digitado errado, mas não há razão para ecoá-lo). Exemplo de texto: "Configuração inválida: 'FlashcardApi:BaseAddress' deve ser uma URL absoluta http ou https. Defina a variável de ambiente FlashcardApi__BaseAddress."
- **Método de extensão** `AddApiOptions(IServiceCollection, IConfiguration)`: liga a seção `FlashcardApi` às opções, registra o validador e chama `ValidateOnStart`. A aplicação **falha na inicialização** com a mensagem acima.

**Critério de pronto:** compila; testes de 7.1 (inicialização) e do validador passam.

---

## Passo 3: `Program.cs`, `appsettings`, `launchSettings` e `nlog.config`

### 3.1 `Presentation/Program.cs` — serviços, na ordem

1. `var configuration = builder.Configuration;`
2. **Opções da API:** `AddApiOptions(configuration)` (Passo 2).
3. **Logs:** igual à spec 0004, seção 3.1, item 4: carregar `ContentRootPath/nlog.config` com `LoggerManager.LoadConfigurationFromFile`; em `Development`, ajustar a **variável** `minLevel` para `Debug`; `ConfigureLoggerService()`; `ClearProviders()`; `SetMinimumLevel(LogLevel.Trace)`; `AddNLog()`, nessa ordem.
4. **Saúde:** `ConfigureHealthChecks()` (método **local** da Presentation, em `Presentation/Extensions`, como o do `Service`; **não** é da Foundation) com o registro da verificação da API do Passo 4, usando `LumiaHealthCheckTags.Ready`.
5. **Blazor:** `AddRazorComponents()` com `AddInteractiveServerComponents()`. **Sem** render mode global (D1).
6. **Antiforgery:** `AddAntiforgery()` com os padrões (D13).

**Não incluir** (decididos nos ADRs e nas decisões D5, D10, D13): `AddLumiaApiClient`, `AddSessionTokenStore`, `AddApiSessionCookie`, `AddApiSignInService`, `AddSession`, `AddAuthentication`, `AddCascadingAuthenticationState`, `AddExceptionHandler<ApiUnauthorizedExceptionHandler>`, `ActivitySource`/`ActivityListener`.

### 3.2 Pipeline (depois de `builder.Build()`), na ordem

1. `UseExceptionHandler("/Error", createScopeForErrors: true)` (a opção de escopo é a do template; conferir no Passo 0, item 6).
2. `UseStatusCodePagesWithReExecute("/status/{0}", createScopeForStatusCodePages: true)` (D8; **antes** do roteamento e do futuro limitador).
3. *(ponto reservado, spec 0008: limitador de taxa por IP)* — comentário no código.
4. *(ponto reservado, fase 2: `UseAuthentication`, `UseAuthorization` e o middleware que grava o dono)* — comentário no código.
5. `UseAntiforgery()`
6. Ativos estáticos pelo mecanismo do template (`MapStaticAssets()`).
7. `MapRazorComponents<App>()` com `AddInteractiveServerRenderMode()`.
8. `MapLumiaHealthChecks()` (do pacote `AspNetCore`, spec 0007; `using LumiaFoundation.AspNetCore.Commons.Extensions;`).

**Não incluir:** `UseHsts`, `UseHttpsRedirection`, `UseForwardedHeaders`, `UseCors`, `UseSession`.

No final do arquivo, `public partial class Program` (D12).

### 3.3 `Presentation/nlog.config`

Mesmo conteúdo do `Service/nlog.config` (spec 0004, seção 3.3): `<extensions>` com o assembly `LumiaFoundation.Logger`; variável `minLevel` padrão `Info`; apenas os alvos `jsonFile` (`${basedir}/logs/current.json`, 10 MB, 30 arquivos, rotação `Rolling`) e `console`, com o mesmo `JsonLayout` (`time` em UTC, `level`, `logger`, `message`, `traceId`, `ownerId`, `exception`; `includeEventProperties="true"` e **sem** `properties`); as três regras na mesma ordem (`Microsoft.Hosting.Lifetime` com `final`, `Microsoft.*` e `System.*` em `Warning` com `final`, e `*` pela variável); proibido `Debug` ou `Trace` literal; log interno em `${basedir}/logs/internal/internallog.txt`. **Não** inventar diferenças entre os dois arquivos: se uma divergência for necessária, registrar o motivo no README.

> `ownerId` aparecerá vazio na Presentation até a fase 2 (não há middleware do dono nem autenticação). Isso é esperado e tem teste (7.5).

### 3.4 `appsettings.json`, `appsettings.Development.json` e `launchSettings.json`

- **Remover** a seção `Logging` do template (seção 5, item 1). Manter `AllowedHosts`.
- **Nenhuma** chave `FlashcardApi`, connection string, senha ou segredo nos `appsettings` (seção 5, item 5).
- `launchSettings.json`: apenas o perfil `http`, sem `https://` em `applicationUrl` (D2), com `environmentVariables` contendo `ASPNETCORE_ENVIRONMENT=Development` e `FlashcardApi__BaseAddress` apontando para a URL do `Service` em desenvolvimento (usar a porta do `launchSettings` do `Service`).

**Critério de pronto:** `dotnet run --project Presentation` sobe com `FlashcardApi__BaseAddress` definida e **falha com a mensagem do Passo 2** se não estiver; as rotas de saúde respondem; `logs/current.json` aparece com linhas JSON válidas.

---

## Passo 4: Verificação de saúde da API

Em `Presentation/Saude/` (criar a pasta):

- **`ApiProntaHealthCheck`** (implementa `IHealthCheck`): usa `IHttpClientFactory` para criar o cliente **nomeado** (constante `NomeDoClienteDeSaude`), chama o caminho de readiness da API (a constante `LumiaHealthCheckPaths.Ready` do pacote `AspNetCore`, **sem literal próprio**) com o `CancellationToken` recebido, e devolve `Healthy` quando o status é 2xx, `Unhealthy` caso contrário. Falha de rede, tempo esgotado ou resposta não 2xx devolvem `Unhealthy` com a **exceção anexada ao resultado** (para o log do próprio framework), sem texto de erro no corpo da resposta de saúde. **Cancelamento por `CancellationToken` não é engolido**: se o token foi cancelado, a exceção de cancelamento sobe.
- **Registro** (extensão `AddSaudeDaPresentation`, chamada no Passo 3): cria o cliente nomeado com `BaseAddress` vindo das opções do Passo 2, **tempo limite de 5 segundos** (constante), **sem** `AddLumiaApiClient` e **sem** handler de autenticação (a rota de saúde é anônima); registra o `ApiProntaHealthCheck` com o nome `api` e a tag `LumiaHealthCheckTags.Ready`.
- A **liveness** não executa nenhuma verificação (comportamento do `MapLumiaHealthChecks`).
- O check **não** registra log próprio: a falha já aparece pelo log do framework (categoria `Microsoft.*`, em `Warning`, visível). Isso evita ruído a cada sondagem do `compose`.

**Critério de pronto:** compila; testes de 7.4 passam.

---

## Passo 5: Páginas globais e `TraceId`

Em `Presentation/Components/` (seguir a organização do template; criar `Pages` e `Layout` se faltarem). Texto sempre em português. Páginas **sem render mode** (SSR estático).

- **`IdentificadorDeRastreio`** (classe estática ou serviço, a definir pelo padrão do repositório): método que recebe o `HttpContext` (pode ser nulo) e devolve o **`TraceId` da `Activity` atual** (`Activity.Current.TraceId`, texto de 32 caracteres hexadecimais) quando existe `Activity` com `TraceId` válido; senão, o `TraceIdentifier` do `HttpContext`; senão, texto vazio. **Nunca lança.**
- **`Home`:** rota `/`; título "Flashcard" e uma frase dizendo que o aplicativo está em construção. **Sem** `@rendermode`. **Sem** link para páginas que ainda não existem.
- **`Error`:** rota `/Error`; **exclui do roteamento interativo**; **dispensa antiforgery** (seção 5, item 3, mecanismo do Passo 0, item 7); mensagem fixa, a mesma do Vault ("Ocorreu um erro. Não foi possível concluir a operação. Tente novamente em instantes."); mostra o **código de rastreio** ("Informe este código ao reportar o problema: ...") vindo do `IdentificadorDeRastreio`. **Nunca** mostra mensagem, tipo ou pilha da exceção, em nenhum ambiente. Mantém o status 500 da resposta original.
- **`NotFound`:** a página usada pelo `Router` do template para rota inexistente; texto "Página não encontrada." e um link para a `Home`. Status 404.
- **`Status`:** rota `/status/{Codigo:int}`; **exclui do roteamento interativo**. Para `404` mostra o mesmo conteúdo da `NotFound` (compartilhar um componente, não duplicar texto); para os demais códigos mostra "Não foi possível concluir a solicitação (código {Codigo}).". **Mantém o código HTTP original** na resposta (a reexecução do `UseStatusCodePagesWithReExecute` já preserva; não definir outro status na página). Código fora de 400 a 599 mostra a mensagem genérica sem repetir o número.
- **Layout mínimo** (`MainLayout`): cabeçalho com o nome do aplicativo e a área de conteúdo. **Sem** menu, **sem** `Counter`/`Weather`/`NavMenu` do template, **sem** estilo próprio além do necessário (o visual é de outra fase).
- **`_Imports.razor`** e `App.razor`/`Routes.razor` ajustados para o que ficou; remover `using` e referências a páginas apagadas e a `Presentation.Client`.

**Critério de pronto:** o app sobe, `/` mostra a Home, uma rota inexistente mostra `NotFound` com status 404, e uma falha provocada em teste mostra a `Error` com o código de rastreio.

---

## Passo 6: Infraestrutura de teste

Em `Presentation.Test/Suporte/`:

- **`ApiFalsa`:** `HttpMessageHandler` de teste que responde a `health/ready` com o status configurado pelo teste (200 por padrão), pode simular **demora** maior que o tempo limite e **falha de rede**, e registra as requisições recebidas (método, caminho, **presença** de cabeçalho `Authorization`, **sem** guardar valores).
- **`PresentationFactory`:** herda `WebApplicationFactory` do `Program` da Presentation. Ambiente `Testing`. Aplica `FlashcardApi:BaseAddress` por configuração em memória (valor fictício `http://api.teste`) e **sem** ler variável de ambiente do desenvolvedor; permite **omitir** ou **alterar** essa chave nos testes de inicialização. Substitui o handler primário do cliente de saúde pela `ApiFalsa`. Registra um `ActivityListener` (`ShouldListenTo` verdadeiro, `Sample` com `AllData`) e o remove ao descartar. Provê um **alvo de log em memória** do NLog (`MemoryTarget`) acoplado à configuração carregada, e o remove ao descartar. Chama `LogManager.Shutdown()` ao descartar.
- **`RotasDeTesteStartupFilter`:** `IStartupFilter` registrado só nos testes. Adiciona, **depois** do pipeline do app (para o `UseExceptionHandler` do app cobrir a exceção), um middleware que atende rotas sob `/teste/`: uma que **lança** exceção com mensagem identificável (por exemplo, contendo "segredo-interno"), com `GET` e com `POST`; uma que grava um log pelo `ILoggerManager` e outra pelo `ILogger<T>`; uma que devolve o esquema e o IP remoto vistos pela requisição.
- **Coleção `Log`** do xUnit para os testes que alteram a configuração do NLog.
- **Duplicação aceita:** a `PresentationFactory` e o ajudante de log repetem ideias da `FlashcardApiFactory` do `Test.Suporte`, porque `Presentation.Test` não pode referenciá-lo (R8, R9, R12). Registrar isso no README do `Presentation.Test`.

**Critério de pronto:** compila; a fábrica sobe o host com a API falsa.

---

## Passo 7: Testes do host

Todos em `Presentation.Test`, nomes `<Membro>_When<Condicao>_<Resultado>`. **Nenhum exige Docker.** Os de log usam a coleção `Log`.

### 7.1 `InicializacaoDoHostTests` e `ApiOptionsValidadorTests`

- `Host_WhenBaseAddressAusente_FalhaNaInicializacaoComMensagemClara` (a mensagem cita `FlashcardApi:BaseAddress` e `FlashcardApi__BaseAddress`)
- `Host_WhenBaseAddressVazio_FalhaNaInicializacao`
- `Host_WhenBaseAddressRelativo_FalhaNaInicializacao`
- `Host_WhenBaseAddressComEsquemaInvalido_FalhaNaInicializacao` (por exemplo, `ftp://...`)
- `Host_WhenBaseAddressValido_Inicia`
- `Validar_WhenValorInvalido_MensagemNaoRepeteOValor`
- `Configuracao_WhenArquivosAppsettings_NaoContemSegredoNemEnderecoDaApi` (varre `appsettings*.json` da Presentation por `Password=`, `ConnectionStrings` e `FlashcardApi`)
- `Configuracao_WhenLaunchSettings_NaoTemPerfilHttps` (nenhum `applicationUrl` com `https://`)

### 7.2 `PipelineSemHttpsTests`

- `Get_WhenRequisicaoHttp_Retorna200SemRedirecionamentoESemHsts` (rota `/`; sem `Location` e sem `Strict-Transport-Security`)
- `Get_WhenCabecalhosEncaminhadosEnviados_NaoAlteraEsquemaNemIp`
- `Respostas_WhenQualquerRotaDoSite_NaoTemContentSecurityPolicy`
- `Get_WhenHome_RetornaHtmlComTituloFlashcard`

### 7.3 `PaginasGlobaisTests`

- `Get_WhenRotaInexistente_Retorna404ComPaginaDeNaoEncontrado`
- `Get_WhenStatus404_MostraMesmoConteudoDaNaoEncontrada`
- `Get_WhenStatusGenerico_MostraCodigoEMantemStatusHttp` (reexecução de uma resposta 403 sem corpo vinda da rota de teste: o código HTTP final continua 403 e a página cita o código)
- `Get_WhenExcecaoNaoTratada_Retorna500ComPaginaDeErroSemDetalhesInternos` (o corpo **não** contém "segredo-interno", " at " nem o nome do tipo da exceção)
- `Post_WhenExcecaoNaoTratada_Retorna500ComPaginaDeErro` (a reexecução como `POST` **não** falha por antiforgery; seção 5, item 3)
- `Erro_WhenExcecaoNaoTratada_TelaMostraOTraceIdDaActivity` (o código exibido tem 32 caracteres hexadecimais e é igual ao `TraceId` da linha de log do mesmo pedido, lida do alvo em memória)
- `IdentificadorDeRastreio_WhenSemActivity_UsaOTraceIdentifier`
- `IdentificadorDeRastreio_WhenSemNada_DevolveVazioESemLancar`
- `Erro_WhenAmbienteTesting_NaoMostraPilha`

### 7.4 `SaudeDoHostTests`

- `Liveness_WhenProcessoVivo_Retorna200` (a API falsa **não** recebe nenhuma requisição)
- `Readiness_WhenApiPronta_Retorna200`
- `Readiness_WhenApiRetorna503_Retorna503`
- `Readiness_WhenApiDemoraMaisQueOTempoLimite_Retorna503` (tempo limite de 5 s; o teste usa a demora simulada e não espera tempo real se a fábrica permitir reduzir o limite por configuração de teste, caso contrário aceita ~5 s)
- `Readiness_WhenFalhaDeRede_Retorna503`
- `Readiness_WhenChamaApi_NaoEnviaCabecalhoAuthorization`
- `Readiness_WhenRequisicaoCancelada_NaoEngoleOCancelamento` (teste no nível da classe `ApiProntaHealthCheck`)
- `Saude_WhenResposta_ContemApenasOEstado` (corpo exatamente `Healthy` ou `Unhealthy`, texto puro, **sem** nome de check, endereço da API nem exceção)
- `Saude_WhenRotasDeSaude_SaoAnonimas` (sem cookie nem cabeçalho de autenticação, responde 200)

### 7.5 `LogEstruturadoTests`

- `Providers_WhenHostIniciado_NaoTemProvedorDeConsoleDoFramework` (os `ILoggerProvider` registrados não incluem o do console padrão; incluem o do NLog)
- `Log_WhenFrameworkLoga_ChegaAoNLogUmaUnicaVez`
- `Log_WhenILoggerManagerLoga_ChegaAoNLog`
- `Log_WhenRequisicaoSemDono_OwnerIdVazioETraceIdPreenchido`
- `Log_WhenArquivoJson_EhJsonValidoPorLinha` (lido do disco numa pasta temporária)
- `NlogConfig_WhenCarregado_TemSomenteOsAlvosJsonEConsole`
- `NlogConfig_WhenCarregado_NaoTemNivelDebugOuTraceLiteral`
- `NlogConfig_WhenCarregado_VariavelMinLevelPadraoEInfo`
- `NlogConfig_WhenRegraDoHostingLifetime_EhFinal`
- `NlogConfig_WhenAmbienteDevelopment_EscreveDebug` e `NlogConfig_WhenAmbienteTesting_NaoEscreveDebug`
- `NlogConfig_WhenComparadoComOService_TemOMesmoConteudo` (compara os arquivos `nlog.config` da Presentation e do Service como texto, ignorando espaços; se o teste não puder localizar o arquivo do Service sem referenciar o projeto, **remover** este teste e registrar a divergência manualmente no README, sem criar referência entre projetos)

### 7.6 `CircuitoBlazorTests`

- `Circuito_WhenNegociacaoDoHub_Responde200` (a infraestrutura Server está mapeada; se o resultado depender de detalhe do template, registrar e perguntar em vez de remover o teste). O circuito autenticado é coberto pelo spike da fase 2.

Testes do ADR 0019 que **não** cabem nesta spec, porque dependem de fluxos que ainda não existem: tradução de `ApiException`, `ErrorBoundary` das ilhas, 401 no circuito, limite de cadastro/login/refresh e interruptor de cadastro (spec 0008), cookies com `HttpOnly` e `SameSite` (fase 2), corpus de XSS (fase 4).

**Critério de pronto:** `dotnet test Presentation.Test` verde, **sem** Docker; teste de arquitetura da spec 0001 verde.

---

## Passo 8: READMEs

- `Presentation/README.md`: propósito (Blazor Web App, SSR por padrão, interatividade Server por componente); como rodar localmente (definir `FlashcardApi__BaseAddress` apontando para o `Service`; **sem** senha, nem é segredo); onde ficam os logs (`logs/current.json`) e o log interno; rotas de saúde e o que a readiness verifica; as páginas globais e o `TraceId`; a premissa de implantação (HTTP, sem proxy, ADR 0021); o que **não** está nesta fase (autenticação, limitador, ilhas, `ActivitySource`).
- `Presentation.Test/README.md`: o que a fábrica e a API falsa entregam, por que **não** usa o `Test.Suporte` (R8, R9, R12) e a duplicação aceita.
- README da raiz: acrescentar a Presentation à seção "Como rodar localmente", com a ordem (primeiro o `Service`, depois a `Presentation`).

---

## Passo 9: Fechamento

- **ADR 0020:** registrar que a readiness da Presentation verifica a API pelo `health/ready`; o item 2 em aberto (`Activity` nas ilhas) **continua em aberto**.
- **ADR 0018:** registrar a existência das páginas globais de erro, não encontrado e status.
- **Guia de Integração:** nada a alterar (as respostas do guia foram usadas aqui). Se o Passo 0 mostrar que a Foundation precisa de mudança (por exemplo, algo faltando no pacote compartilhado `AspNetCore`), abrir a pendência na Foundation com sinalização de impacto.
- Marcar o **Status** desta spec como "implementada (data)".
- Commits em português, um por passo.

---

## 7. Validação ponta a ponta

1. `dotnet build` na solution: sem erros nem avisos novos.
2. `dotnet test` na solution (Docker em execução por causa do `Service.Test` e do `Persistence.Test`): tudo verde.
3. `FlashcardApi__BaseAddress='http://localhost:<porta-do-service>' dotnet run --project Presentation`: sobe em HTTP; `/` mostra a Home; `logs/current.json` e o console mostram o mesmo JSON, **uma linha por evento**.
4. Sem a variável: o processo termina na inicialização com a mensagem em português.
5. `curl -i` em `/`: `200`, sem `Location`, sem `Strict-Transport-Security`, sem `Content-Security-Policy`.
6. `curl -i` em `/rota-que-nao-existe`: `404` com a página de não encontrado.
7. Com o `Service` **parado**: `/health/ready` da Presentation devolve `503` em até ~5 s, e `/health/live` continua `200`. Com o `Service` e o banco no ar: ambos `200`.
8. `dotnet publish Presentation -c Release -o <pasta-temporária>`: a pasta contém `nlog.config` e os ativos estáticos; **nenhum** `appsettings` com segredo.
9. `git grep -n -i "password=" -- '*.json' '*.cs'`: nenhum resultado fora de comentário de exemplo.
10. `dotnet list Presentation package --vulnerable --include-transitive`: sem pacote vulnerável.

## 8. Riscos e pontos de atenção

- **Dependência da spec 0007.** Sem o `AspNetCore` compartilhado publicado com health checks (e o `Web` dependendo dele), esta spec não compila. O Passo 0 confere e para.
- **Antiforgery na reexecução do `/Error`.** É o ponto mais provável de surpresa: o teste `Post_WhenExcecaoNaoTratada_Retorna500ComPaginaDeErro` existe para pegá-lo cedo.
- **`Activity.Current` em produção.** O ASP.NET Core só cria a `Activity` da requisição com ouvinte ou com log habilitado. Com o `AddNLog()` ligado, o log do framework a cria. Se o código de rastreio aparecer vazio em produção, registrar e perguntar (a solução seria um `ActivityListener` no host, que o spike da fase 2 já avalia).
- **Ativos estáticos em teste e em publicação.** O `MapStaticAssets` lê um manifesto gerado no build. Se a fábrica de teste ou o publish não o encontrar, registrar o erro e perguntar; não trocar para `UseStaticFiles` por conta própria.
- **Readiness depende do `Service`.** No `compose`, a ordem `depends_on` com `service_healthy` (spec 0009) evita a Presentation ficar `unhealthy` durante a subida. O tempo de 5 s é constante (igual ao tempo limite padrão da verificação do banco no `Service`; com o banco fora, a API já responde `503` em até 5 s e a Presentation, ao estourar o seu limite, também fica `Unhealthy`, sem diferença para o usuário); se a API ficar lenta sob carga, ajustar por spec, não por configuração.
- **Duplicação de `nlog.config` e do suporte de teste** entre `Service` e `Presentation`. Aceita: extrair para a Foundation ou para um arquivo compartilhado seria dependência nova entre projetos. Reavaliar se um terceiro host surgir.
- **Sem autenticação nesta fase.** A Presentation só expõe a Home, as páginas globais e a saúde; não há dado de usuário. **Não** adicionar página de negócio antes da fase 2.

## 9. Fora de escopo

- Autenticação, cookie, sessão, store por `sid`, `AddLumiaApiClient`, clientes de recurso e tradutor de `ApiException` (fases 2 e 3).
- Limitador de taxa por IP, políticas de cadastro, login e refresh, e o interruptor de cadastro (spec 0008).
- `ActivitySource`, `ActivityListener` e a propagação do `traceparent` nas ilhas (spike da fase 2).
- Middleware do dono na `Presentation` (fase 2).
- Ilhas, `ErrorBoundary`, bUnit e paginação em componente (fases 3 em diante).
- Cabeçalhos da resposta de imagem e endpoint de imagens (fase 7).
- Dockerfile, `docker compose` e `.env.example` (spec 0009).
