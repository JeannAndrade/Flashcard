# Especificação técnica: Limite de taxa da `Presentation` (Flashcard)

- Data: 2026-11-27
- Status: **rascunho para aprovação** (as decisões marcadas *Proposta* na seção 2 precisam da sua confirmação antes de implementar)
- ADRs relacionados: 0013 (itens 2, 3, 4, 5, 6, 7 e 8, parte da Presentation), 0018 (mensagens em português), 0019, 0020 (IP só em eventos de segurança), 0021
- Repositórios afetados: **Flashcard** (`Presentation`, `Presentation.Test`, raiz). A `LumiaFoundation` **não** é alterada.
- Depende da spec 0006 (host da `Presentation`: pipeline com os pontos reservados, `PresentationFactory`, `Presentation.Test`). A parte da API é a spec 0005.

> Este documento é uma especificação para outro dev implementar. Não contém código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório.

---

## 1. Resumo

Implementa, na `Presentation`, a **infraestrutura** do limite de taxa **por IP** do ADR 0013: três políticas nomeadas (**cadastro**, **login** e **refresh**, esta com contador **separado** do login), janela deslizante, valores configuráveis e validados na inicialização, resposta **429** com `Retry-After` e mensagem em português, aviso em log da rejeição e o **interruptor de cadastro**. Usa só o limitador nativo do ASP.NET Core, sem dependência nova.

**Fora desta spec, de propósito:** as páginas de **Login** e **Cadastro** e o endpoint de **refresh** (fase 2, ADR 0014) e, portanto, a aplicação real das políticas por atributo e o teste "cadastro fechado não processa o envio". Esta spec entrega as políticas prontas, testadas em um host mínimo de teste; a fase 2 apenas as aplica.

## 2. Decisões

| Item | Decisão | Situação / origem |
|---|---|---|
| D1 | Limitador nativo do ASP.NET Core (`Microsoft.AspNetCore.RateLimiting`), sem dependência nova; **janela deslizante** com `SegmentosPorJanela` = 6 (constante, igual à da spec 0005) e **fila zero** | Decidida: ADR 0013, itens 3 e 5; spec 0005 |
| D2 | Três **políticas nomeadas**, particionadas por IP: `cadastro` (**5 por hora**), `login` (**10 por 5 minutos**) e `refresh` (**10 por 5 minutos**, contador **separado** do login). Nomes em constantes públicas. **Não** há limitador global na Presentation: só as três políticas, aplicadas por atributo nas páginas e no endpoint (fase 2) | Decidida: ADR 0013, item 5 |
| D3 | A política é aplicada à **página** (atributo na classe), **nunca** aos métodos `OnGet`/`OnPost` | Decidida: ADR 0013, item 5 |
| D4 | **Chave de partição = IP da conexão** (`RemoteIpAddress`), **normalizada**: IPv4 como está; IPv6 mapeado para IPv4 vira o IPv4; **IPv6 vira o prefixo `/64`** (últimos 64 bits zerados, sem identificador de escopo); IP nulo vira uma **chave fixa** (`sem-ip`). Sem `UseForwardedHeaders` | **Proposta** (a normalização `/64` é acréscimo meu; ver seção 3, item 2) |
| D5 | Valores no `appsettings` (não são segredo), validados na inicialização; valor não positivo falha com mensagem que cita a **chave completa**. Seção `LimiteDeTaxa:Presentation` com `Cadastro`, `Login` e `Refresh` (cada um com `Limite` e `JanelaSegundos`) | Decidida: ADR 0013, item 5; nomes: **Proposta** |
| D6 | **Resposta rejeitada:** status **429**, `Retry-After` em segundos **arredondados para cima**, mínimo 1. O corpo depende do que o cliente aceita: se o cabeçalho `Accept` inclui `text/html` (navegador), uma **página HTML mínima e autônoma** em português; caso contrário, **`ErrorDetails` em JSON**, como na API. A mesma mensagem nos dois | **Proposta** (alternativas na seção 3, item 1) |
| D7 | **Aviso em log** na rejeição, em português, com a **política**, a **rota (padrão da rota, nunca o caminho da requisição)** e o **IP**, como placeholders nomeados. Sem token, cabeçalhos, corpo nem caminho | Decidida: ADR 0020, item 4 (o IP **entra** aqui: é evento de segurança); detalhe da rota: **Proposta** |
| D8 | **Interruptor de cadastro:** chave booleana `Cadastro:Aberto` no `appsettings` da Presentation, **padrão aberto** (ausente = `true`). Fechado, a página de cadastro (fase 2) informa que o cadastro está indisponível e **não processa o envio**. Esta spec entrega só a opção e o teste de ligação da configuração | Decidida: ADR 0013, item 2; nome da chave: **Proposta** |
| D9 | Ordem do pipeline: página de status (spec 0006) → **limitador** → autenticação (fase 2) → antiforgery → endpoints. O limitador ocupa o **ponto reservado** da spec 0006 | Decidida: ADR 0013, item 8 |
| D10 | Os testes usam um **host mínimo de teste** (`WebApplication` com `TestServer`) que registra as mesmas políticas e mapeia rotas de teste com as políticas. O `Program.cs` real só recebe a chamada de registro e o `UseRateLimiter()`; a ordem real no pipeline é provada na fase 2, com as páginas de login e cadastro | **Proposta** (seção 3, item 5) |
| D11 | O **IP real do cliente** em contêiner pode ser o do gateway do Docker (ADR 0021): o limite por IP passa a funcionar como limite global, o que é aceitável em uso pessoal. Conferir na implantação (spec 0009) | Decidida: ADR 0021 |

## 3. Pontos que dependem da sua confirmação

1. **Corpo da resposta 429 (D6).** Opções:
   - **A: sempre `ErrorDetails` em JSON**, como na API. Prós: um só formato. Contras: o usuário que estourar o limite no **navegador** (por exemplo, ao tentar entrar várias vezes) vê um texto JSON cru.
   - **B (recomendada): negociar pelo `Accept`.** Navegador (`text/html`) recebe uma página mínima em português com o tempo de espera; os demais recebem `ErrorDetails`. Prós: boa experiência no uso real e contrato JSON preservado. Contras: dois caminhos de resposta para testar.
   - **C: reexecutar a página de status `/status/429`** da spec 0006. Prós: usa o layout do site. Contras: depende de a reexecução preservar o `Retry-After` e acopla a rejeição à página de status; não foi verificado.
2. **Normalização do IPv6 em `/64` (D4).** Sem ela, quem tem um bloco IPv6 (comum em residências e provedores) escolhe entre milhões de endereços e **cria um limitador novo por requisição**, burlando o limite e consumindo memória (o risco que o ADR 0013 descreve para chaves ilimitadas). Com a normalização, todo o bloco `/64` compartilha um contador. Contra: dois usuários no mesmo `/64` dividem a cota (aceitável em uso pessoal).
3. **Nomes de configuração (D5, D8):** `LimiteDeTaxa:Presentation:{Cadastro|Login|Refresh}:{Limite|JanelaSegundos}` e `Cadastro:Aberto`. O interruptor é lido por `IOptions` (a mudança exige reiniciar o contêiner, por exemplo trocando a variável de ambiente `Cadastro__Aberto`), o que basta para parar um abuso sem trocar de versão. Se preferir mudar **sem reiniciar**, usa-se `IOptionsMonitor` e um arquivo de configuração montado como volume.
4. **Log com a rota pelo padrão da rota (D7).** O caminho da requisição vem do usuário e pode conter quebra de linha depois de decodificado (injeção em log). Por isso o log usa o **padrão da rota** (`/Login`, `/Cadastro`), e não `Request.Path`. A spec 0005 (API) diz apenas "a rota": se ela usar o caminho, vale corrigi-la do mesmo jeito; registrei no Passo 9.
5. **Testes com host mínimo (D10).** Não dá para registrar endpoints com política dentro do `Program.cs` real sem uma página de login ou cadastro, que são da fase 2. O host mínimo prova o **comportamento** das políticas; a **ordem real do pipeline** fica coberta por um teste da fase 2 (o item do ADR 0019 "ordem do pipeline" fica registrado como pendência desta spec).

## 4. Verificações já feitas (não repetir)

- O `RejectionStatusCode` do limitador vale **503 por padrão**; esta spec exige 429 explícito (como a 0005).
- O limitador roda **depois do roteamento**, que no `WebApplication` é automático no início do pipeline; o endpoint já está resolvido quando ele executa.
- O limitador de janela deslizante informa o tempo de espera (`RetryAfter`) nos metadados da rejeição.
- Os contadores ficam **em memória, por instância** (a v1 tem uma só, ADR 0014); reiniciar o contêiner os zera.
- O ADR 0013 já fixa: IP é o da conexão (`RemoteIpAddress`), sem `UseForwardedHeaders` (ADR 0013, item 6, e spec 0006); login e refresh têm contadores **separados**, com os mesmos valores; **não** há limite por nome de usuário (risco de memória); health checks **não** entram no limite (não recebem política, pois esta spec não cria limitador global).
- `ErrorDetails` (`LumiaFoundation.Abstractions.ErrorModel`) tem `StatusCode`, `Message` e `ExceptionType`, e `ToString()` o serializa em PascalCase (Guia de Integração, seção 14, com o exemplo de resposta manual de 429).
- A Presentation usa `ILoggerManager` (`LumiaFoundation.Logger.Contracts`): `LogWarn` aceita mensagem e parâmetros; `TraceId` e `OwnerId` saem pelos renderizadores do `nlog.config` (spec 0006). Sem dono autenticado, `OwnerId` sai vazio.
- A Presentation (spec 0006) **ainda não** tem `AddRazorPages`: Login e Cadastro como Razor Pages e o endpoint de refresh são da fase 2.

**Não verificado por mim:** se o pacote `Abstractions` (onde fica `ErrorDetails`) já chega à Presentation de forma transitiva; o tipo de retorno exato dos metadados de rejeição do limitador no .NET 10. O Passo 0 levanta.

## 5. Atenção antes de começar

1. **Status 429 explícito** e **`Retry-After` só com tempo conhecido** (na janela deslizante o tempo existe sempre).
2. **A resposta sai do limitador, antes de qualquer tratador de exceção**, então o corpo é escrito explicitamente. Em HTML, **todo texto dinâmico é codificado** (`HtmlEncode`); só entram na página as constantes de mensagem e o tempo de espera **numérico**. Nenhum valor vindo da requisição aparece na resposta.
3. **A rejeição HTML não deve passar pelas páginas de status**: a resposta **tem corpo**, então o `UseStatusCodePagesWithReExecute` da spec 0006 não a reexecuta. Há teste.
4. **`Accept` não é confiável**, e isso é aceitável: ele só escolhe o formato da mensagem, nunca afeta a decisão de limitar.
5. **Chave de partição nunca vem de texto livre.** Só o IP normalizado (D4); nunca nome de usuário, cabeçalho ou caminho.
6. **Testes não dependem de tempo real.** Os limites são baixos e as janelas longas (por exemplo, 2 por 60 s); **nenhum teste espera a janela passar**. A reposição é do limitador nativo; o que é nosso (cálculo e formatação do tempo) é testado em funções puras.
7. **Nenhuma dependência nova.** Se algo parecer exigir pacote, **parar e perguntar**.
8. **Sem `try/catch` em volta do log** e sem engolir exceção (regras do projeto). Respeitar o `CancellationToken` da requisição ao escrever o corpo.

## 6. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Projeto |
|---|---|---|
| 0 | Inventário | (sem alterações) |
| 1 | Configuração, validação e valores padrão | `Presentation` |
| 2 | Chave de partição por IP | `Presentation` |
| 3 | Limitador e políticas | `Presentation` |
| 4 | Resposta de rejeição e aviso em log | `Presentation` |
| 5 | Interruptor de cadastro | `Presentation` |
| 6 | Pipeline em `Program.cs` | `Presentation` |
| 7 | Infraestrutura de teste (host mínimo) | `Presentation.Test` |
| 8 | Testes | `Presentation.Test` |
| 9 | READMEs e fechamento | docs |

---

## Passo 0: Inventário

**Não alterar nada.** Anexar ao PR:

1. **Spec 0006 implementada?** Estado do `Program.cs` da Presentation (pontos reservados 3 e 4 do pipeline) e da `PresentationFactory`.
2. **`ErrorDetails` acessível** a partir da Presentation (namespace e pacote de origem), com um exemplo do corpo serializado por `ToString()`.
3. **Nome exato do método de aviso** do `ILoggerManager` e se aceita parâmetros nomeados como placeholders.
4. **`Microsoft.AspNetCore.RateLimiting`** disponível sem pacote novo (faz parte do framework); como ler o `RetryAfter` nos metadados da rejeição no .NET 10 (`MetadataName.RetryAfter`).
5. **`appsettings.json` da Presentation** atual (deve ter só `AllowedHosts`) e opções de configuração já existentes (`ApiOptions` da spec 0006, como padrão de validação).
6. **Como a spec 0005 (API) validou as opções** (`ValidateOnStart` e o validador): o mesmo padrão vale aqui.

**Critério de pronto:** respostas anexadas; divergências em relação às seções 4 e 5 listadas, sem corrigir.

---

## Passo 1: Configuração, validação e valores padrão

Em `Presentation/Configuracao/` (a pasta da spec 0006):

- **`LimiteDeTaxaOptions`:** ligada à seção `LimiteDeTaxa:Presentation`, com três subseções, `Cadastro`, `Login` e `Refresh`, cada uma com `Limite` (inteiro) e `JanelaSegundos` (inteiro). Constante `SegmentosPorJanela` = 6, documentada (granularidade da janela deslizante; **não** é configuração).
- **Validador** (`IValidateOptions`) com `ValidateOnStart`: cada valor deve ser **maior que zero**; valor não positivo ou ausente faz a aplicação **falhar na inicialização** com mensagem em português que cita a **chave completa**, por exemplo: "Configuração inválida: 'LimiteDeTaxa:Presentation:Login:Limite' deve ser maior que zero." A mensagem **não** repete o valor.
- **Valores padrão em `Presentation/appsettings.json`** (não são segredo):

| Chave | Valor |
|---|---|
| `LimiteDeTaxa:Presentation:Cadastro:Limite` | 5 |
| `LimiteDeTaxa:Presentation:Cadastro:JanelaSegundos` | 3600 |
| `LimiteDeTaxa:Presentation:Login:Limite` | 10 |
| `LimiteDeTaxa:Presentation:Login:JanelaSegundos` | 300 |
| `LimiteDeTaxa:Presentation:Refresh:Limite` | 10 |
| `LimiteDeTaxa:Presentation:Refresh:JanelaSegundos` | 300 |

- **Nomes das políticas em constantes públicas** (uma classe só, por exemplo `PoliticasDeLimite`): `Cadastro` = `cadastro`, `Login` = `login`, `Refresh` = `refresh`. Usadas pelos atributos da fase 2 e pelos testes; **nenhum literal** de nome de política fora dela.

**Critério de pronto:** compila; testes de configuração do Passo 8 passam.

---

## Passo 2: Chave de partição por IP

Em `Presentation/LimiteDeTaxa/` (criar a pasta):

- **`ChaveDeParticaoPorIp`:** classe estática pura com um método que recebe um `IPAddress?` e devolve o **texto** da chave (D4):
  - nulo → `sem-ip`;
  - IPv4 → o endereço em texto;
  - IPv6 **mapeado para IPv4** → o IPv4 correspondente em texto;
  - IPv6 → o endereço com os **últimos 64 bits zerados**, **sem** identificador de escopo, em forma canônica de texto.
- **Nunca lança exceção.** O resultado é limitado em tamanho por construção (nenhum texto livre entra).

**Critério de pronto:** compila; os testes de 8.2 passam.

---

## Passo 3: Limitador e políticas

Em um método de extensão da Presentation (por exemplo, `AdicionarLimiteDeTaxa`, chamado na região de serviços do `Program.cs`, após as opções da API):

- Registra `LimiteDeTaxaOptions` com a validação do Passo 1.
- Configura o limitador com:
  - **`RejectionStatusCode` = 429** (seção 5, item 1);
  - **uma política nomeada para cada uma das três constantes** do Passo 1, cada uma com **janela deslizante particionada** pela chave do Passo 2 (IP de `HttpContext.Connection.RemoteIpAddress`), com `PermitLimit` = `Limite`, janela = `JanelaSegundos`, `SegmentsPerWindow` = `SegmentosPorJanela`, **fila zero** e reposição automática ligada. Como cada política tem o **seu** limitador, os contadores de `login` e `refresh` são **independentes** (D2);
  - **sem limitador global** (D2) e **sem** política padrão;
  - **tratamento de rejeição:** o do Passo 4.

**Critério de pronto:** compila; os testes do Passo 8 passam.

---

## Passo 4: Resposta de rejeição e aviso em log

Em `Presentation/LimiteDeTaxa/`:

### 4.1 Cálculo e formatação do tempo de espera (funções puras)

- **`CalculadoraDeRetryAfter`:** recebe um `TimeSpan` e devolve os **segundos inteiros arredondados para cima, com mínimo 1** (mesma regra da spec 0005; implementação independente, porque a Presentation não referencia o `Service`).
- **`FormatadorDeEspera`:** recebe os segundos e devolve o texto em português para a página: até 59 segundos → "N segundo(s)" (singular para 1); a partir de 60 → "N minuto(s)" **arredondado para cima** (singular para 1). Sem texto livre, só números.

### 4.2 Mensagem

- **Uma constante** em português para a mensagem do corpo (ADR 0018; um lugar só): "Muitas tentativas em pouco tempo. Tente novamente em instantes." **Sem** nome de política, contagem ou IP.

### 4.3 Rejeição (tratamento do limitador)

Para cada requisição rejeitada, **nesta ordem**:

1. Obtém o tempo de espera dos metadados da rejeição; calcula os segundos (4.1). Define o status 429 e o cabeçalho **`Retry-After`** com os segundos.
2. Registra o **aviso** (4.4).
3. Escolhe o formato pelo `Accept` (D6): **HTML** somente se o cabeçalho **inclui `text/html` explicitamente** (`*/*` e ausência de `Accept` resultam em JSON).
   - **HTML:** `Content-Type: text/html; charset=utf-8`, `Cache-Control: no-store`; corpo com documento HTML5 mínimo e **autônomo**: `lang="pt-BR"`, `meta charset`, título curto, a mensagem (4.2), o tempo de espera formatado (4.1) e um link para a página inicial (`/`). Texto dinâmico codificado; **sem** script, **sem** recurso externo, estilo mínimo em linha.
   - **JSON:** `Content-Type: application/json`; corpo `ErrorDetails` com `StatusCode` 429, `Message` da constante e `ExceptionType` `RateLimitExceeded`, serializado por `ToString()` (mesmo formato dos erros da API; Guia de Integração, seção 14).
4. Respeita o `CancellationToken` da requisição ao escrever o corpo; **nunca** engole exceção.

### 4.4 Aviso em log

- Um aviso pelo `ILoggerManager` (resolvido pelos serviços da requisição), em português, com **placeholders nomeados** para a **política**, o **padrão da rota** e o **IP** (D7). A política vem do metadado da rejeição ou, se indisponível, `desconhecida`; o padrão da rota vem do endpoint (`RoutePattern.RawText`); sem endpoint, `desconhecida`. **Nunca** usa `Request.Path`, a query string, cabeçalhos, token ou corpo.
- O IP é o texto de `RemoteIpAddress` (ou `sem-ip` quando nulo).
- **Sem `try/catch` em volta do log** (seção 5, item 8).

**Critério de pronto:** compila; os testes de 8.3 e 8.4 passam.

---

## Passo 5: Interruptor de cadastro

Em `Presentation/Configuracao/`:

- **`CadastroOptions`:** seção `Cadastro` com a propriedade booleana `Aberto`, **padrão `true`** (valor ausente = cadastro aberto). Registro com `IOptions` (D8).
- Valor não booleano falha na ligação da configuração, na inicialização, com a mensagem padrão do .NET; **não** criar validação própria.
- **Em `appsettings.json`:** **não** acrescentar a chave (padrão aberto); documentá-la no README, com o exemplo de fechar por variável de ambiente (`Cadastro__Aberto=false`).
- **Nenhum uso nesta spec:** a página de cadastro (fase 2) lê a opção e, fechada, mostra a mensagem de indisponibilidade e não processa o envio.

**Critério de pronto:** compila; o teste de 8.5 passa.

---

## Passo 6: Pipeline em `Program.cs`

- Na região de serviços: chamar `AdicionarLimiteDeTaxa` (Passo 3) e registrar `CadastroOptions` (Passo 5).
- No pipeline: substituir o comentário do **ponto reservado 3** da spec 0006 por `UseRateLimiter()`, **depois** de `UseStatusCodePagesWithReExecute` e **antes** do ponto reservado da autenticação e de `UseAntiforgery()`. Atualizar o comentário do ponto reservado 4: autenticação (fase 2) → antiforgery → endpoints.
- **Nenhum atributo é aplicado ainda** (sem página de login ou cadastro): o limitador fica ativo no pipeline, mas nenhuma rota usa política.

**Critério de pronto:** a Presentation sobe e responde como antes (os testes da spec 0006 continuam verdes).

---

## Passo 7: Infraestrutura de teste

Em `Presentation.Test/Suporte/`:

- **`HostDeLimiteDeTeste`:** cria um `WebApplication` com `TestServer`, em memória, que:
  - aplica configuração em memória com os limites desejados (padrão baixo: **2** por **60 s** em cada política) e o interruptor;
  - chama **a mesma extensão** `AdicionarLimiteDeTaxa` e `UseRateLimiter()` da Presentation;
  - registra um **`ILoggerManager` falso** (singleton) que **guarda** as chamadas de aviso (mensagem e parâmetros);
  - tem um middleware, **antes** do limitador, que define `Connection.RemoteIpAddress` a partir de um cabeçalho de teste (por exemplo, `X-Teste-Ip`), para simular IPs diferentes (e a ausência de IP);
  - mapeia rotas de teste (endpoints mínimos que respondem 200) com `RequireRateLimiting` das três políticas: `/teste/cadastro`, `/teste/login`, `/teste/refresh`, e uma rota **sem política** (`/teste/livre`) e uma de **saúde** simulada (`/health/ready`, sem política);
  - descarta tudo no `Dispose`.
- **Cliente de teste** com método auxiliar para enviar requisição com IP e `Accept` escolhidos.

**Critério de pronto:** compila; o host sobe com os limites baixos.

---

## Passo 8: Testes

Todos em `Presentation.Test`, nomes `<Membro>_When<Condicao>_<Resultado>`. **Nenhum exige Docker.** Nenhum espera a janela passar.

### 8.1 `LimiteDeTaxaOptionsTests` (configuração e inicialização)

- `Validar_WhenValoresPositivos_NaoFalha`
- `Validar_WhenLimiteZeroOuNegativo_FalhaCitandoAChaveCompleta` (parametrizado pelas três políticas e pelos dois campos; a mensagem **não** contém o valor informado)
- `Validar_WhenValorAusente_Falha`
- `Host_WhenLimiteInvalido_FalhaNaInicializacao` (usa a `PresentationFactory` da spec 0006 com a chave alterada)
- `Configuracao_WhenAppsettings_TemOsValoresPadraoDoAdr` (5/3600, 10/300, 10/300)
- `Politicas_WhenNomesLidos_SaoOsDoContrato` (literais `cadastro`, `login` e `refresh` escritos **só neste teste**)

### 8.2 `ChaveDeParticaoPorIpTests`

- `Obter_WhenIpv4_DevolveOProprioEndereco`
- `Obter_WhenIpv6MapeadoParaIpv4_DevolveOIpv4`
- `Obter_WhenDoisEnderecosNoMesmoPrefixo64_DevolvemAMesmaChave`
- `Obter_WhenPrefixos64Diferentes_DevolvemChavesDiferentes`
- `Obter_WhenIpv6ComEscopo_IgnoraOEscopo`
- `Obter_WhenLoopback_DevolveChaveEstavel` (IPv4 e IPv6)
- `Obter_WhenIpNulo_DevolveSemIp`

### 8.3 `PoliticasDeLimiteTests` (host mínimo)

- `Requisicao_WhenDentroDoLimite_Retorna200` (por política)
- `Requisicao_WhenAcimaDoLimite_Retorna429` (por política; 3ª requisição com limite 2)
- `Requisicao_WhenRejeitada_TemRetryAfterEntre1EAJanela` (valor inteiro, ≥ 1 e ≤ janela)
- `Limite_WhenIpsDiferentes_SaoIndependentes` (o IP A esgota; o IP B ainda passa)
- `Limite_WhenMesmoPrefixoIpv6_CompartilhaOContador`
- `Limite_WhenLoginEsgotado_RefreshContinuaDisponivel` (contadores separados, mesmo IP)
- `Limite_WhenCadastroEsgotado_LoginContinuaDisponivel`
- `Limite_WhenSemIp_UsaChaveFixaECompartilhada`
- `Limite_WhenRotaSemPolitica_NaoLimita` (muitas requisições a `/teste/livre`)
- `Limite_WhenRotaDeSaude_NaoLimita` (muitas requisições a `/health/ready`, com limites baixos)
- `Limite_WhenStatusDeRejeicao_E429` (e **não** 503)

### 8.4 `RespostaDeRejeicaoTests` (host mínimo)

- `Rejeicao_WhenAcceptTextHtml_RetornaHtmlComMensagemETempo` (`Content-Type` `text/html`, `lang="pt-BR"`, a mensagem da constante, o tempo formatado; **sem** `<script>`)
- `Rejeicao_WhenAcceptNavegadorCompleto_RetornaHtml` (valor típico de navegador, com `text/html` entre outros)
- `Rejeicao_WhenAcceptJson_RetornaErrorDetails` (corpo com `StatusCode` 429, `Message` da constante e `ExceptionType`; chaves em PascalCase como a API)
- `Rejeicao_WhenAcceptCoringa_RetornaJson`
- `Rejeicao_WhenSemAccept_RetornaJson`
- `Rejeicao_WhenHtml_NaoRefleteNenhumValorDaRequisicao` (cabeçalhos, query string e caminho com `<script>` enviados; **nada** aparece no corpo)
- `Rejeicao_WhenHtml_TemCacheControlNoStore`
- `Rejeicao_WhenHtml_NaoPassaPelaPaginaDeStatus` (o corpo é o da rejeição, e não o da página `Status`; o teste usa o host mínimo com `UseStatusCodePagesWithReExecute` antes do limitador, apontando para uma rota de teste que devolve um texto marcador)
- `Rejeicao_WhenMensagem_NaoContemNomeDePoliticaNemIp`
- `CalculadoraDeRetryAfter_WhenSegundosFracionados_ArredondaParaCima` (0,2 s → 1; 1,0 s → 1; 1,01 s → 2; 59,5 s → 60)
- `CalculadoraDeRetryAfter_WhenZeroOuNegativo_DevolveUm`
- `FormatadorDeEspera_WhenSegundos_FormataSingularEPlural` (1, 2, 59)
- `FormatadorDeEspera_WhenAPartirDeUmMinuto_ArredondaMinutosParaCima` (60, 61, 119, 120)

### 8.4b Log da rejeição (host mínimo, `ILoggerManager` falso)

- `Rejeicao_WhenAcontece_RegistraUmAvisoComPoliticaRotaEIp`
- `Rejeicao_WhenRotaTemPadrao_LogaOPadraoENaoOCaminho` (rota com parâmetro: o log traz o **padrão**, e não o valor recebido)
- `Rejeicao_WhenCaminhoComQuebraDeLinha_NaoApareceNoLog` (requisição a uma rota inexistente não é limitada; o teste usa uma rota com parâmetro e um valor com `%0A`, e confere que o log **não** o contém)
- `Rejeicao_WhenAcontece_NaoRegistraTokenCabecalhosNemCorpo` (envia `Authorization` e corpo; nada disso aparece nos parâmetros do aviso)
- `Rejeicao_WhenSemIp_LogaSemIp`

### 8.5 `InterruptorDeCadastroTests`

- `CadastroOptions_WhenChaveAusente_CadastroAberto`
- `CadastroOptions_WhenAbertoFalso_CadastroFechado`
- `CadastroOptions_WhenAbertoVerdadeiro_CadastroAberto`
- `Host_WhenAbertoNaoBooleano_FalhaNaInicializacao`

Testes do ADR 0013 e 0019 que **não** cabem nesta spec (ficam para a fase 2, quando existirem a página de login, a de cadastro e o endpoint de refresh): **ordem real do pipeline** (limitador depois da página de status e antes da autenticação, com o `Program.cs` real), **limite de cadastro, de login e de refresh nas rotas reais**, e **cadastro fechado não processa o envio**.

**Critério de pronto:** `dotnet test Presentation.Test` verde, sem Docker; teste de arquitetura da spec 0001 verde.

---

## Passo 9: READMEs e fechamento

- **`Presentation/README.md`:** seção "Limite de taxa": as três políticas, os valores padrão e as chaves de configuração; a normalização do IP (`/64` para IPv6); que o IP vem da conexão (sem proxy, ADR 0021) e que em contêiner pode ser o do gateway; a resposta 429 (HTML para navegador, `ErrorDetails` para os demais) e o `Retry-After`; o interruptor de cadastro (`Cadastro:Aberto`, padrão aberto, como fechar por variável de ambiente `Cadastro__Aberto=false`); que os contadores são em memória e zeram ao reiniciar; o que **não** está nesta fase (as páginas e o endpoint de refresh, onde as políticas são aplicadas).
- **`Presentation.Test/README.md`:** o host mínimo de teste e por que ele existe (D10).
- **ADR 0013:** acrescentar, nas consequências, (a) a **normalização do IPv6 em `/64`** e o motivo, e (b) o formato da resposta 429 da Presentation (HTML para navegador, JSON para os demais), registrando que a reexecução da página de status **não** é usada.
- **Spec 0005 (API):** conferir se o log de rejeição usa o **padrão da rota** e não o caminho (seção 3, item 4); se usar o caminho, corrigir a spec antes da implementação.
- **Pendência registrada para a fase 2:** os testes de pipeline real, de aplicação das políticas nas páginas e do interruptor de cadastro (listados no Passo 8).
- Marcar o **Status** desta spec como "implementada (data)". Commits em português, um por passo.

---

## 7. Validação ponta a ponta

1. `dotnet build` e `dotnet test` na solution (Docker em execução por causa do `Service.Test` e do `Persistence.Test`): tudo verde, sem avisos novos.
2. A Presentation sobe como antes (`/`, `/health/live`, `/health/ready`, páginas de erro): **nada mudou** para quem não usa política.
3. Com `LimiteDeTaxa__Presentation__Login__Limite=0` no ambiente: o processo termina na inicialização com a mensagem em português citando a chave completa.
4. `Cadastro__Aberto=falso` (valor inválido): o processo termina na inicialização.
5. Nenhum teste exige a janela passar; a suíte de limite roda em poucos segundos.
6. `git grep -n -i "x-forwarded" -- '*.cs'` na Presentation: nenhum resultado (sem cabeçalhos encaminhados).
7. `dotnet list Presentation package --vulnerable --include-transitive`: sem pacote vulnerável; **nenhum pacote novo** no `Presentation.csproj` e no `Presentation.Test.csproj`.

## 8. Riscos e pontos de atenção

- **IP do gateway do Docker (D11).** Em contêiner, todos os usuários podem parecer o mesmo IP. O limite de cadastro (5 por hora) vira global. Aceitável em uso pessoal; conferir na spec 0009 e, se atrapalhar, ajustar os valores por configuração (nunca aceitar `X-Forwarded-For` sem proxy confiável).
- **Pipeline real não provado nesta spec (D10).** A ordem é simples e está descrita; o teste definitivo entra com as páginas da fase 2. Até lá, `UseRateLimiter()` sem nenhuma política aplicada não tem efeito.
- **`Accept` e HTML na rejeição.** A página é autônoma e mínima de propósito (sem layout nem script). Se o produto passar a querer a mesma aparência do site, reavaliar a opção C com teste de preservação do `Retry-After`.
- **Contadores em memória.** Reiniciar o contêiner os zera, e várias instâncias multiplicariam o limite (ADR 0013). A v1 tem uma só.
- **Lockout por conta continua pendente** (ADR 0013, lacuna confirmada): a única proteção contra força bruta é este limite por IP. Decidir antes da fase 2.
- **Sem limite para quem não passa por política.** Páginas e endpoints sem atributo ficam sem limite na Presentation; é decisão do ADR 0013 (limite só nos três pontos anônimos), e a API protege o uso autenticado.

## 9. Fora de escopo

- Páginas de Login e Cadastro (Razor Pages), endpoint de refresh, aplicação dos atributos de política e o uso do interruptor de cadastro (fase 2).
- Lockout por conta (decisão própria, antes da fase 2).
- Limitador global ou por usuário na Presentation; limite para as ações das ilhas (que são chamadas à API e já são limitadas por dono lá, spec 0005).
- Cabeçalhos encaminhados, proxy reverso e IP real atrás de proxy (novo ADR se o proxy aparecer).
- Armazenamento compartilhado dos contadores e várias instâncias.
- Dockerfile e `docker compose` (spec 0009).
