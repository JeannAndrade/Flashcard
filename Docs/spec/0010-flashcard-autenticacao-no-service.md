# Especificação técnica: Autenticação no `Service` (Flashcard)

- Data: 2026-12-02
- Status: **aprovada para implementação (2026-12-02)**: dependências da seção 3 aprovadas; Foundation usada como está (sem alterações); demais decisões *Proposta* valem como estão, salvo objeção
- ADRs relacionados: 0006, 0008, 0009, 0013, 0018, 0019, 0021, 0022 (fase 2, **só o lado do servidor**)
- Repositórios afetados: **Flashcard** (`Persistence`, `Service`, `Test.Suporte`, `Service.Test`). A `LumiaFoundation` **não** é alterada.
- Depende das specs 0001 a 0007 (esqueleto, hosts, health checks). **Não** depende das specs 0008 e 0009, que ficam reservadas e adiadas (limite de taxa da `Presentation` e `docker compose`).

> Especificação para outro dev implementar. Sem código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório.

---

## 1. Resumo

A API passa a ter **cadastro, login e renovação de sessão** (refresh), usando o `Lumia.Foundation.Auth` 0.3.1 (Identity + JWT), com o contexto de Identity no mesmo PostgreSQL e **migration inicial**. Entram também:

- o **segredo JWT obrigatório e validado na inicialização**;
- `[Authorize]` como padrão para todo controller de negócio, com leitura do **dono (`ownerId`) a partir do token**;
- um endpoint autenticado trivial, `GET /api/me`;
- a ordem do pipeline do ADR 0013 (autenticação, dono no log, autorização, limitador).

Ao final, a API reconhece usuários e isola quem chama. A spec seguinte (**Pasta**) já nasce em cima disso.

**Fora desta spec, de propósito:** qualquer tela, cookie, store por `sid` e ilha (spike do lado da `Presentation`, depois da Pasta); bloqueio de tentativas por conta (decisão do usuário em 2026-12-02: uso pessoal, fica fora); roles e perfis; `docker compose`; limite de taxa da `Presentation`.

## 2. Decisões

| Item | Decisão | Situação / origem |
| --- | --- | --- |
| D1 | **Rotas iguais às padrão do cliente da Foundation**, num só `AuthenticationController`: `POST /api/authentication` (cadastro, 201 sem corpo), `POST /api/authentication/login` (200 com tokens ou 401) e `POST /api/authentication/refresh` (200 com tokens ou 401). Assim a `Presentation` não precisa sobrescrever caminho algum (o Vault sobrescreve o refresh para `/api/token/refresh`) | **Proposta** (difere do Vault, que tem `TokenController` separado) |
| D2 | Dois `DbContext` no mesmo banco (ADR 0006): o existente `FlashcardDbContext` (domínio, ainda vazio) e o novo **`FlashcardIdentityDbContext`**, que herda de `IdentityContext`, em `Persistence/Database/`. **Sem roles**: não aplicar `RoleConfiguration` e não semear nada. O domínio continua sem tabela de usuário (só `OwnerId`) | Decidida: ADR 0006 (roles: **Proposta**) |
| D3 | Migrations do Identity em `Persistence/Migrations/Identity/`, migration inicial `IdentidadeInicial`, com `IDesignTimeDbContextFactory` própria que lê as variáveis `FLASHCARD_DB_*` e `DBMAJORVERSION`, `DBMINORVERSION`, `DBBUILDVERSION`, como no Vault. Aplicação por *bundle* (ADR 0006); o bundle no `compose` é da spec 0009 (adiada). Aqui: `dotnet ef database update` documentado para desenvolvimento local e `Migrate` nos testes | Decidida: ADR 0006, ADR 0019 (T1) |
| D4 | **JWT:** `JwtSettings:validIssuer` = `Flashcard.Service`, `JwtSettings:validAudience` = `Flashcard.Presentation` e `JwtSettings:expires` = `15` (minutos) no `appsettings.json` do `Service` (não são segredo). **`JWT_SECRET` só por variável de ambiente**, obrigatória, com **mínimo de 32 caracteres**. O próprio `Service` valida tudo **antes** de criar o `AppConfigurationParameter` e falha com mensagem em português que cita a chave e **não** repete o valor | Decidida: ADR 0009 (valores de issuer, audience e `expires`: **Proposta**) |
| D5 | **Autorização padrão por classe base**, não por política de fallback: `ControleAutenticadoBase` com `[ApiController]` e `[Authorize]`; todo controller de negócio herda dela. Só o `AuthenticationController` é anônimo (`[AllowAnonymous]`). Motivo: a política de fallback também bloquearia `/health/*`, cujo mapeamento (`MapLumiaHealthChecks`) não permite `AllowAnonymous`. Um teste de convenção garante que nenhum controller novo fique sem `[Authorize]` | **Proposta** |
| D6 | **O dono vem do token validado**: `ControleAutenticadoBase.ObterDono()` usa o `LeitorDoDono` que já existe (claim `NameIdentifier`, que a Foundation grava com o `Id` do usuário). **Não** usar `RetrieveUserIdFromTokenAttribute` nem `BaseApiController.GetCurrentUserId` da Foundation: eles reanalisam o cabeçalho `Authorization` à mão (segundo caminho de identidade), falham sem o cabeçalho e dependem de `HttpContext.Items`. Emenda no ADR 0008: o nome do método passa a ser `ObterDono` | **Proposta** |
| D7 | **Cadastro:** o controller recebe o `UserForRegistrationDto` da Foundation (mesmo JSON do `UserRegistration` do cliente: `FirstName`, `LastName`, `UserName`, `Password`, `Email`, `PhoneNumber`), mas **ignora `Roles`**: monta um DTO novo sem roles. O e-mail é obrigatório de fato (o Identity com `RequireUniqueEmail` rejeita e-mail nulo). Falha do Identity vira **422** (`HttpBaseException`) com as descrições em português; duplicidade de usuário ou e-mail também é 422 | **Proposta** (ignorar `Roles` é regra de segurança: o DTO da API aceita roles de qualquer chamador) |
| D8 | **Mensagens do Identity em português** por um `IdentityErrorDescriber` próprio (`DescritorDeErrosDoIdentity`), registrado depois de `ConfigureIdentity()` (o último registro vence). Cobre: senha curta, sem dígito, sem maiúscula, sem minúscula, sem caractere não alfanumérico, usuário duplicado, e-mail duplicado, e-mail inválido e nome de usuário inválido. O restante fica no padrão em inglês (aceito). As mensagens de campo obrigatório dos DTOs da Foundation também ficam em inglês (aceito: a `Presentation` valida localmente, ADR 0018 D4) | **Proposta** |
| D9 | **Refresh inválido vira 401**, não 500. A Foundation lança `RefreshTokenBadRequest` e exceções de token (`SecurityTokenException`), que hoje caem no tratador genérico e viram **500**. O controller: (a) devolve 401 se `AccessToken` ou `RefreshToken` vierem vazios; (b) captura **só** `RefreshTokenBadRequest` e `SecurityTokenException` e relança como `HttpBaseException` 401 com a mensagem "Sessão inválida ou expirada. Entre novamente." (preservando a exceção original como interna). É tradução, não engolir. Alternativa descartada: `IExceptionHandler` dedicado (mais peças, mesmo efeito) | **Proposta** |
| D10 | **`GET /api/me`** (autenticado): 200 com `{ "Id": <guid do dono>, "UserName": <nome> }`, lido das claims do token, **sem consultar o banco**. Serve de endpoint autenticado trivial para os testes e para o spike da `Presentation` | **Proposta** |
| D11 | **Pipeline do `Service`:** `UseExceptionHandler` → **`UseAuthentication`** → `UseDonoNoLog` → **`UseAuthorization`** → `UseRateLimiter` → `MapControllers` → `MapLumiaHealthChecks` (ADR 0013, item 8). Os comentários "Ponto reservado" são removidos | Decidida: ADR 0013 |
| D12 | **Testes de ponta a ponta com JWT real** contra PostgreSQL real (ADR 0019, T4). O `CabecalhoDonoStartupFilter` do `Test.Suporte` continua existindo para os testes que só precisam de um dono sem fazer login (por exemplo, os do limite de taxa); ele só vale no ambiente `Testing`, que só a fábrica de teste usa | Decidida: ADR 0019 |
| D13 | **Foundation usada como está** (decisão do usuário, 2026-12-02): sem alterar o `Lumia.Foundation.Auth`. As correções que o ADR 0009 descreve **não são premissa** desta spec: o refresh token pode estar gravado sem hash e o valor de reserva de `JWT_SECRET` pode existir no código da biblioteca. O `Service` não depende disso (valida o segredo por conta própria, D4) e **não há teste** sobre o hash do refresh token. Riscos aceitos na seção 8 | Decidida pelo usuário |

## 3. Pontos que dependem da sua confirmação

1. ~~**Dependências novas.**~~ **Aprovado (2026-12-02):** `Microsoft.EntityFrameworkCore.Design` `10.0.15` com `PrivateAssets=all` no `Persistence` e a ferramenta local `dotnet-ef` `10.0.15` (`.config/dotnet-tools.json`). Nenhum dos dois entra em produção.
2. ~~**Foundation x ADR 0009.**~~ **Decidido (2026-12-02):** usar a Foundation como está, sem alterações; ignorar o que o ADR 0009 afirma sobre as correções (D13). Observado no `main` da Foundation (commit `21e51b5`): valor de reserva público para `JWT_SECRET` e refresh token gravado sem hash.
3. **Sem roles (D2) e `Roles` ignorado (D7).** Confirmar. Se um dia houver roles (por exemplo, administrador), isso vira outra spec.
4. **`expires` = 15 minutos (D4).** Observação: o `ConfigureJWT` da Foundation não define `ClockSkew`, então vale o padrão de **5 minutos**, e o access token na prática vive cerca de 20 minutos. Não muda nada agora. Confirmar os 15.
5. **Refresh em `/api/authentication/refresh` (D1)** em vez de `/api/token/refresh` como no Vault. Confirmar.

## 4. Verificações já feitas (não repetir)

- `IAuthenticationService` expõe `RegisterUser`, `ValidateUser`, `CreateToken(bool)` e `RefreshToken(TokenDto)`; o controller usa `IServiceManager.AuthenticationService`. O login responde 401 quando `ValidateUser` devolve falso (a Foundation registra o aviso).
- Claims do token: `Name` (nome de usuário) e `NameIdentifier` (`Id` do usuário, texto de um `Guid`). O `LeitorDoDono` do `Service` já lê `NameIdentifier`.
- O refresh token tem 7 dias de validade e é **trocado a cada uso** (`CreateToken` grava um novo); reutilizar o antigo deve falhar.
- `ConfigureIdentity()` devolve `void` (não expõe o `IdentityBuilder`); `ConfigureIdentityServiceManager()` registra `IServiceManager`, `IJwtTokenService` e o filtro de usuário (este último **não será usado**, D6).
- `AppConfigurationParameter` faz `Convert.ToDouble` de `JwtSettings:expires`: **ausente vira 0** e o token nasce expirado (por isso D4 valida `expires > 0`).
- `IAuthenticationService` com `RequireUniqueEmail = true`: cadastro sem e-mail falha.
- O cliente tipado da Foundation (`AddLumiaApiClient`) usa por padrão `/api/authentication`, `/api/authentication/login` e `/api/authentication/refresh`, e envia JSON em camelCase (`JsonSerializerDefaults.Web`); o ASP.NET Core desserializa sem diferenciar maiúsculas.
- `AddPersistence` hoje chama só `ConfigureDatabase` (o `FlashcardDbContext`); há um comentário reservando `ConfigureIdentityDatabase`.
- A `FlashcardApiFactory` já aplica a configuração de banco e do limite de taxa; **ainda não** define JWT, nem aplica migrations.

## 5. Atenção antes de começar

1. **Nunca** ler `JWT_SECRET` de arquivo versionado nem dar valor padrão. Teste de varredura nos `appsettings*.json` (6.1).
2. **A resposta de login não distingue** "usuário inexistente" de "senha errada" (ambos 401, mesmo corpo). Não mudar isso.
3. **Não registrar** senha, token, refresh token nem corpo da requisição em log. Os logs de falha do `AuthenticationService` já não os incluem; não acrescentar.
4. **Todo `catch` novo** só traduz as duas exceções de D9; nada de `catch (Exception)`.
5. **Respeitar o `CancellationToken`** da requisição nos controllers, onde a API da Foundation o aceitar (os métodos de `IAuthenticationService` **não** o recebem: registrar isso no README como limite conhecido, sem contornar).
6. **Existindo teste que dependa do cabeçalho `X-Test-Owner-Id`**, ele continua passando: sem `Authorization`, o `UseAuthentication` não troca o `User` já definido.
7. **Não** criar nenhuma tabela de usuário no `FlashcardDbContext`.
8. **Nenhum pacote além dos do item 1 da seção 3.** Se algo parecer exigir outro, parar e perguntar.

## 6. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Projeto |
| --- | --- | --- |
| 0 | Inventário | (sem alterações) |
| 1 | Pacote e ferramenta de migrations | `Persistence`, raiz |
| 2 | Contexto de Identity, fábrica de design-time e migration | `Persistence` |
| 3 | Configuração e validação do JWT | `Service` |
| 4 | Registro da autenticação e pipeline | `Service` |
| 5 | Controllers | `Service` |
| 6 | Suporte de teste | `Test.Suporte` |
| 7 | Testes | `Service.Test` |
| 8 | READMEs e ADRs | docs |

---

## Passo 0: Inventário

**Não alterar nada.** Anexar ao PR:

1. Versões em uso de `Lumia.Foundation.Auth` (esperado 0.3.1) e do EF Core que chega ao `Persistence`.
2. *(removido: o ADR 0009 não é premissa, D13)*
3. Se `Microsoft.EntityFrameworkCore.Design` já chega de forma transitiva (a `Auth` referencia `Microsoft.EntityFrameworkCore.Tools`) e com quais `PrivateAssets`.
4. Existe `.config/dotnet-tools.json`? Qual `dotnet-ef` está instalado?
5. Estado atual de `Service/Program.cs`, `Persistence/Extensions/ServiceExtensions.cs` e `Test.Suporte/Api/FlashcardApiFactory.cs`.

**Critério de pronto:** respostas anexadas; divergências em relação às seções 4 e 5 listadas, sem corrigir.

---

## Passo 1: Pacote e ferramenta de migrations

(Dependências aprovadas em 2026-12-02.)

- `Persistence/Persistence.csproj`: `Microsoft.EntityFrameworkCore.Design` `10.0.15` com `PrivateAssets=all` e `IncludeAssets` `runtime; build; native; contentfiles; analyzers; buildtransitive`. Se o Passo 0, item 3, mostrar que já chega de forma transitiva sem `PrivateAssets`, registrar e ainda assim declarar explicitamente.
- Criar `.config/dotnet-tools.json` na raiz com `dotnet-ef` `10.0.15`.
- Conferir que `dotnet list Presentation package` e `dotnet list Service package --include-transitive` **não** mostram o `Design` nos projetos de produção.

**Critério de pronto:** `dotnet tool restore` e `dotnet build` verdes; teste de arquitetura (spec 0001) verde.

---

## Passo 2: Contexto de Identity, fábrica e migration

Em `Persistence/`:

- **`Database/FlashcardIdentityDbContext`:** herda de `IdentityContext`, construtor com `DbContextOptions<FlashcardIdentityDbContext>`; sobrescreve `OnModelCreating` chamando `base.OnModelCreating` (obrigatório pela Foundation) e **nada mais** (D2).
- **`Extensions/ServiceExtensions`:** `AddPersistence` passa a chamar também `ConfigureIdentityDatabase`, que registra o contexto pelo **mesmo método privado genérico** já usado pelo domínio (mesma conexão) e registra `IdentityContext` apontando para o `FlashcardIdentityDbContext` (como o Vault). Descomentar o que estiver reservado; **não** registrar `IRepositoryManager` (é da Pasta).
- **`ContextFactory/IdentityContextFactory`** (`IDesignTimeDbContextFactory<FlashcardIdentityDbContext>`): monta a configuração só de variáveis de ambiente (como o `IdentityContextFactory` do Vault), chama `ConfigureIdentityDatabase` e devolve o contexto. Sem valores padrão de segredo.
- **Migration** `IdentidadeInicial` em `Migrations/Identity/`, gerada por: `dotnet ef migrations add IdentidadeInicial --project Persistence --context FlashcardIdentityDbContext --output-dir Migrations/Identity`. Conferir no arquivo gerado que **não há** criação de dados (roles) e que as tabelas são as do Identity mais as colunas `FirstName`, `LastName`, `RefreshToken`, `RefreshTokenExpiryTime`.
- Nada a mudar no `FlashcardDbContext` nem criar migration para ele (ainda sem entidades).

**Critério de pronto:** compila; o teste 7.5 (modelo sem mudanças pendentes e migration aplicável) passa.

---

## Passo 3: Configuração e validação do JWT

Em `Service/Configuracao/`:

- **`ChavesDeConfiguracaoJwt`:** constantes públicas para `JWT_SECRET`, `JwtSettings:validIssuer`, `JwtSettings:validAudience` e `JwtSettings:expires` (um lugar só).
- **`ValidadorDeConfiguracaoJwt`:** classe estática com um método que recebe `IConfiguration` e **lança `InvalidOperationException` com mensagem em português** quando: `JWT_SECRET` está ausente, vazio ou com menos de 32 caracteres; `validIssuer` ou `validAudience` estão ausentes ou vazios; `expires` está ausente, não numérico ou **não positivo**. A mensagem cita a **chave completa** (e, para o segredo, a variável de ambiente) e **nunca** o valor. Exemplo: "Configuração inválida: 'JWT_SECRET' deve ser definido como variável de ambiente com pelo menos 32 caracteres."
- **`appsettings.json` do `Service`:** acrescentar a seção `JwtSettings` com os valores do D4. **Nenhum** `JWT_SECRET` em arquivo nenhum.

**Critério de pronto:** compila; testes de 7.1 passam.

---

## Passo 4: Registro da autenticação e pipeline

- **Extensão `AdicionarAutenticacao(IServiceCollection, IConfiguration)`** em `Service/Extensions/`, que, **nesta ordem**: (1) chama o validador do Passo 3 (falha antes de qualquer registro); (2) `ConfigureIdentity()`; (3) registra o `DescritorDeErrosDoIdentity` como `IdentityErrorDescriber` (D8); (4) `ConfigureIdentityServiceManager()`; (5) cria o `AppConfigurationParameter` com a configuração, `ConfigureAppSettingsReader` e `ConfigureJWT`; (6) `AddAuthorization()`. **Não** chamar `AddAuthentication()` solto depois (o `ConfigureJWT` já define os esquemas; o Vault o repete sem efeito).
- **`DescritorDeErrosDoIdentity`** em `Service/Seguranca/`: herda de `IdentityErrorDescriber` e sobrescreve só os métodos do D8, devolvendo `IdentityError` com `Code` original e `Description` em português, **sem** repetir o valor digitado (senha, usuário ou e-mail).
- **`Program.cs`:** chamar `AdicionarAutenticacao(configuration)` na região de serviços; no pipeline, a ordem do D11. A região de logs e o restante **não mudam**.

**Critério de pronto:** o `Service` sobe com `JWT_SECRET` válido e **falha na inicialização com a mensagem do Passo 3** sem ele; `/health/live` continua 200 sem token.

---

## Passo 5: Controllers

Em `Service/Controllers/` (criar a pasta, se não houver) ou na pasta que o padrão do repositório indicar (conferir no Passo 0):

- **`ControleAutenticadoBase`:** `[ApiController]`, `[Authorize]`, `ControllerBase`; `protected Guid ObterDono()` que usa o `LeitorDoDono` com `HttpContext.User` e lança `InvalidOperationException` se não houver dono (inalcançável sob `[Authorize]`; vira 500, como o `GetCurrentUserId` da Foundation).
- **`AuthenticationController`** (`[Route("api/authentication")]`, `[AllowAnonymous]`):
  - `POST` (cadastro): aplica o filtro de DTO não vazio (`[ServiceFilter(typeof(DtoNotEmptyValidationAttribute))]`, como no Vault); monta o DTO **sem `Roles`** (D7); falha do Identity → `HttpBaseException` 422 com as descrições unidas por `; `; sucesso → 201 sem corpo.
  - `POST login`: igual ao Vault; falha de validação → `Unauthorized()` sem corpo; sucesso → `CreateToken(populateExp: true)` e 200 com o `TokenDto`.
  - `POST refresh`: D9.
- **`MeController`** (`[Route("api/me")]`, herda de `ControleAutenticadoBase`): `GET` devolve 200 com `Id` (de `ObterDono()`) e `UserName` (claim `Name`). **Sem** consulta ao banco.
- Anotar nos controllers os códigos de resposta (`ProducesResponseType`, incluindo `ErrorDetails` em 401 do refresh e 422 do cadastro), como no restante do `Service`.

**Critério de pronto:** compila; testes de 7.2 a 7.4 passam.

---

## Passo 6: Suporte de teste

Em `Test.Suporte/Api/` (a fábrica já pertence a ele):

- **`FlashcardApiFactory`:** passa a definir por configuração em memória o `JWT_SECRET` (valor aleatório de 64 caracteres, **gerado por execução**, exposto numa propriedade para os testes forjarem tokens) e a seção `JwtSettings` com os mesmos valores do `appsettings.json`. Continua aceitando sobrescrita pela configuração do construtor (para os testes de inicialização com segredo ausente ou curto: o construtor precisa permitir **remover** uma chave).
- **Método `AplicarMigrationsAsync`** na fábrica: resolve `FlashcardIdentityDbContext` e `FlashcardDbContext` (este último, se já tiver migrations) e chama `Migrate`. Os testes que precisam de esquema o chamam explicitamente; os atuais **não** mudam.
- Nada de `Test.Suporte` referenciar além do que já referencia (spec 0003); se o novo código exigir referência nova, **parar e perguntar**.

**Critério de pronto:** compila; os testes atuais do `Service.Test` continuam verdes.

---

## Passo 7: Testes

Em `Service.Test/Autenticacao/` (e `Service.Test/Configuracao/` para 7.1). Nomes `<Membro>_When<Condicao>_<Resultado>`. Os de 7.2 em diante exigem Docker (coleção `PostgreSql`).

### 7.1 Configuração do JWT (sem Docker)

- `Validar_WhenSegredoAusente_FalhaCitandoAChave`
- `Validar_WhenSegredoComMenosDe32Caracteres_FalhaSemRepetirOValor`
- `Validar_WhenExpiresAusenteZeroOuNegativo_Falha` (parametrizado)
- `Validar_WhenIssuerOuAudienceAusente_Falha`
- `Validar_WhenConfiguracaoValida_NaoFalha`
- `Host_WhenSegredoAusente_FalhaNaInicializacao` (a mensagem cita `JWT_SECRET`)
- `Configuracao_WhenAppsettings_NaoContemSegredoNemJwtSecret` (varre os `appsettings*.json` do `Service` por `JWT_SECRET` e por valores longos de chave)

### 7.2 Cadastro, login e refresh (PostgreSQL real, JWT real)

- `Cadastro_WhenDadosValidos_Retorna201`
- `Cadastro_WhenSenhaFraca_Retorna422ComMensagemEmPortugues`
- `Cadastro_WhenUsuarioDuplicado_Retorna422`
- `Cadastro_WhenSemEmail_Retorna422`
- `Cadastro_WhenRolesNoCorpo_NaoAtribuiNenhumaRole` (o teste cria uma role no contexto, envia `Roles` com ela e prova que o usuário não a recebeu)
- `Login_WhenCredenciaisValidas_RetornaTokens`
- `Login_WhenSenhaErrada_Retorna401`
- `Login_WhenUsuarioInexistente_Retorna401ComMesmaRespostaDaSenhaErrada`
- `Login_WhenSucesso_TokenTemClaimsEExpiracaoEsperadas` (`NameIdentifier` é um `Guid`; expiração próxima de 15 minutos; issuer e audience do D4)
- `Refresh_WhenParValido_RetornaNovoPar`
- `Refresh_WhenRefreshTokenReutilizado_Retorna401` (usa o par antigo depois de renovar)
- `Refresh_WhenAccessTokenAdulterado_Retorna401` (e **não** 500)
- `Refresh_WhenCamposVazios_Retorna401`
- `Refresh_WhenRefreshExpirado_Retorna401` (ajusta `RefreshTokenExpiryTime` no passado pelo contexto)
- `Refresh_WhenAccessDeUmUsuarioERefreshDeOutro_Retorna401`

### 7.3 Endpoint autenticado e dono (PostgreSQL real, JWT real)

- `Me_WhenSemToken_Retorna401`
- `Me_WhenTokenValido_RetornaIdEUsuarioDoToken`
- `Me_WhenDoisUsuarios_CadaUmVeSoOProprio`
- `Me_WhenTokenExpirado_Retorna401` (forjado no teste com o segredo da fábrica e `exp` de **mais de 10 minutos** atrás, por causa do `ClockSkew` de 5 minutos)
- `Me_WhenTokenAssinadoComOutraChave_Retorna401`
- `Me_WhenIssuerOuAudienceDiferentes_Retorna401`
- `Log_WhenRequisicaoAutenticada_OwnerIdDoLogEhODoToken` (alvo de log em memória da fábrica)

### 7.4 Convenção e saúde

- `Controllers_WhenNaoSaoDeAutenticacao_ExigemAutorizacao` (reflexão sobre os controllers do assembly do `Service`: todos, exceto `AuthenticationController`, têm `[Authorize]` herdado ou direto; lista de exceções explícita e vazia)
- `Saude_WhenSemToken_ContinuaAnonima` (`/health/live` e `/health/ready` respondem sem `Authorization`)

### 7.5 Migrations

- `Migrations_WhenAplicadasEmBancoVazio_CriamATabelaDeUsuarios`
- `Modelo_WhenContextoDeIdentidade_NaoTemMudancasPendentes` (ADR 0019: o modelo não difere do snapshot)

Os testes do limite de taxa e demais testes atuais do `Service.Test` **continuam verdes** sem alteração.

**Critério de pronto:** `dotnet test Service.Test` verde (com Docker); teste de arquitetura da spec 0001 verde.

---

## Passo 8: READMEs e ADRs

- **`Service/README.md`:** variáveis obrigatórias (`FLASHCARD_DB_*`, `DBMAJORVERSION`, `DBMINORVERSION`, `DBBUILDVERSION`, `JWT_SECRET` com mínimo de 32 caracteres, sem valor padrão e sem arquivo); as rotas de autenticação; que o `JwtSettings` mora no `appsettings.json`; limites conhecidos (a Foundation não aceita `CancellationToken` em `IAuthenticationService`; `ClockSkew` padrão de 5 minutos).
- **`Persistence/README.md`:** como criar e aplicar migrations do Identity: `dotnet tool restore`, comandos de `migrations add` e `database update --context FlashcardIdentityDbContext`, com as variáveis `FLASHCARD_DB_*` definidas no ambiente. Exemplo de PostgreSQL local descartável com `docker run`, com **placeholder** no lugar da senha (nunca uma senha real versionada).
- **`Service.Test/README.md`:** os testes de autenticação exigem Docker.
- **ADR 0023 (novo, curto, em português):** "Autenticação no Service". Registrar D1, D4 (segredo obrigatório e validado pelo próprio `Service`), D5/D6 (`[Authorize]` na classe base e dono pelo token) e D9 (refresh inválido é 401). Referenciar ADR 0006, 0008, 0009 e 0013.
- **ADR 0008:** emenda de uma linha: o controller lê o dono por `ObterDono()` (D6), não por `GetCurrentUserId`.
- **ADR 0009:** emenda curta: em 2026-12-02 o usuário decidiu usar a Foundation como está; as correções descritas (valor de reserva do `JWT_SECRET`, hash do refresh token) **não foram confirmadas no código** e passam a risco aceito, com os gatilhos de reavaliação desta spec (seção 8). O restante do ADR (segredos sem valor padrão no Flashcard, falha clara na ausência de configuração) continua valendo.
- **ADR 0022:** nota na fase 2: o lado do servidor foi entregue pela spec 0010; o spike da `Presentation` (cookie, store por `sid`, ilha) continua pendente e vem **depois** da Pasta no `Service`.
- **`Docs/spec/README.md`:** acrescentar a spec 0010 e registrar que 0008 e 0009 estão reservadas e adiadas (e atualizar a tabela, que hoje só lista a 0001).
- Marcar o **Status** desta spec como "implementada (data)". Commits em português, um por passo.

---

## 7. Validação ponta a ponta

1. `dotnet build` e `dotnet test` na solution (Docker em execução): tudo verde, sem avisos novos.
2. Sem `JWT_SECRET`: `dotnet run --project Service` termina na inicialização com a mensagem em português citando a chave.
3. Com PostgreSQL local, variáveis `FLASHCARD_DB_*` e `JWT_SECRET` definidas: `dotnet ef database update --project Persistence --context FlashcardIdentityDbContext` e depois `dotnet run --project Service`.
4. Pelo `Service.http` ou pelo Scalar (só em Development): cadastro (201), login (200 com os dois tokens), `GET /api/me` com o `AccessToken` no cabeçalho `Authorization: Bearer ...` (200) e sem ele (401), refresh com o par (200 com par novo) e de novo com o par antigo (401).
5. `curl -i http://localhost:5194/health/live`: 200 sem token.
6. `git grep -n -i "JWT_SECRET" -- '*.json'`: nenhum resultado.
7. `dotnet list Service package --include-transitive` e `dotnet list Persistence package`: sem pacote vulnerável; o `Design` **só** no `Persistence`, privado.

## 8. Riscos e pontos de atenção

- **Foundation sem as correções do ADR 0009 (D13, risco aceito).** O refresh token pode estar em texto puro na tabela de usuários e a biblioteca pode ter valor de reserva para `JWT_SECRET`. Mitigação: o `Service` exige o segredo próprio e o valida. Em uso pessoal e rede interna o risco é baixo. Gatilho de reavaliação: exposição externa, mais de um usuário real ou implantação fora do ambiente local; nesse caso, corrigir na Foundation (hash do refresh token e remoção do valor de reserva) e publicar nova versão.
- **Cadastro aberto na API.** O limite por IP vive na `Presentation` (ADR 0013), cuja spec foi adiada; enquanto isso, quem alcançar a API pela rede interna pode cadastrar e tentar senhas sem limite por IP (o limite por dono da API só vale depois do login). Aceito pela premissa do ADR 0021 (uso pessoal, rede interna); reavaliar ao expor ou ao implementar a spec 0008.
- **Sem bloqueio por conta** (decisão de 2026-12-02): sem proteção contra força bruta além da rede interna. Gatilho de reavaliação: exposição externa ou mais de um usuário real.
- **`ClockSkew` de 5 minutos** estende a vida do access token. Se incomodar, é mudança aditiva na Foundation (`ConfigureJWT` aceitar o valor).
- **Mensagens em inglês residuais** (DTOs da Foundation e erros raros do Identity). Aceitas; tratar quando houver tela de cadastro, se incomodar.
- **`Roles` aceito pelo DTO da API.** Mitigado no controller (D7). Se a Foundation passar a expor um DTO sem `Roles` ou uma opção para desligá-las, simplificar.
- **Segredo curto ou fraco.** O mínimo de 32 caracteres evita o pior caso, mas não mede entropia; a geração do segredo é responsabilidade de quem implanta (documentar um comando de geração aleatória no README do `Service`).

## 9. Fora de escopo

- Cookie, sessão, store por `sid`, `AddLumiaApiClient`, páginas de Login e Cadastro e ilhas (spike da `Presentation`, depois da Pasta).
- Bloqueio de tentativas por conta e confirmação de e-mail.
- Roles, perfis, alteração e redefinição de senha, exclusão de conta.
- Limite de taxa da `Presentation` (spec 0008, adiada) e `docker compose` (spec 0009, adiada).
- Qualquer entidade de domínio (Pasta é a spec seguinte).
