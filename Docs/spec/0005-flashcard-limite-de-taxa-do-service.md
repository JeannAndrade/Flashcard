# Especificação técnica: Limite de taxa do `Service` (Flashcard)

- Data: 2026-11-27
- Status: implementada parcialmente (2026-11-30)
- ADRs relacionados: 0013 (itens 3, 4, 5, 7 e 8, parte da API), 0018 (mensagens em português), 0019, 0020, 0021
- Repositórios afetados: **Flashcard** (`Service`, `Test.Suporte`, `Service.Test`). A `LumiaFoundation` **não** é alterada.
- Depende da spec 0004 (host do `Service`, fábrica da API e middleware do dono).

> Este documento é uma especificação para outro dev implementar. Não contém código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório.

---

## 1. Resumo

Implementa, no `Service`, o limite de taxa da **camada da API** do ADR 0013: um limite **por dono** (`ownerId`) para o uso autenticado em geral, uma política própria de **upload**, e um **teto global** de requisições simultâneas. Usa só o limitador nativo do ASP.NET Core (`Microsoft.AspNetCore.RateLimiting`), com janela deslizante, valores configuráveis e validados na inicialização, resposta **429** com o corpo de erro padrão em português e `Retry-After`. Os endpoints de health check são isentos.

O limite da **Presentation** (por IP: cadastro, login e refresh) é a spec 0007.

## 2. Decisões aprovadas

| Item | Decisão | Origem |
| --- | --- | --- |
| D1 | Limitador nativo do ASP.NET Core, sem dependência nova | ADR 0013, item 3 |
| D2 | **Janela deslizante** nas políticas por dono; o teto global usa **limite de requisições simultâneas** | ADR 0013, item 3 |
| D3 | Uso autenticado em geral: **120 por minuto por dono**. Upload de imagem: **20 por 10 minutos por dono** (política nomeada `upload`, aplicada ao endpoint na fase 7) | ADR 0013, item 5, aprovado em 2026-11-23 |
| D4 | Os valores ficam no `appsettings` (não são segredo), são validados na inicialização, e valor não positivo falha com mensagem que diz qual chave está errada | ADR 0013, item 5 |
| D5 | Requisição **anônima** (sem dono) não entra nas políticas por dono: só no teto global. Quem protege os endpoints anônimos é o limite por IP da Presentation (spec 0007) | ADR 0013, item 4 |
| D6 | Resposta rejeitada: status **429** com `ErrorDetails` em português (mesmo tipo das demais respostas de erro) e `Retry-After` arredondado **para cima**, em segundos | ADR 0013, item 7 |
| D7 | Health checks isentos do limite | ADR 0013, item 5; ADR 0020 |
| D8 | Teto global inicial: **50 requisições simultâneas**, sem fila, a calibrar na fase 8 | aprovada pelo usuário (o ADR 0013 deixou "valor a calibrar" sem número inicial) |
| D9 | Ordem do pipeline: roteamento, autenticação, middleware do dono (spec 0004) e então o limitador | ADR 0013, item 8 |
| D10 | A rejeição é registrada em log como **aviso**, com a política e a rota, **sem** token, sem cabeçalhos e **sem IP** (a API só vê o IP da Presentation, sem valor para análise) | ADR 0020, item 4 |
| D11 | Seção de configuração `LimiteDeTaxa`, com subseção `Api` | proposta do arquiteto, aprovada pelo usuário |

## 3. Verificações já feitas (não repetir)

- O `RejectionStatusCode` do limitador do ASP.NET Core vale **503 por padrão**. Esta spec exige 429 explícito (Passo 3).
- O limitador roda **depois do roteamento**, e no `WebApplication` o roteamento é automático no início do pipeline, então o endpoint já está resolvido quando o limitador executa. Na mesma ordem, o limitador deve vir **depois** da autenticação para enxergar o usuário.
- O limitador de janela deslizante informa o tempo de espera (`RetryAfter`) nos metadados da rejeição; o limitador de **concorrência não informa**. Para a rejeição do teto global, o cabeçalho `Retry-After` **não** é enviado (D6 vale só quando há tempo conhecido).
- O limitador nativo guarda contadores **em memória, por instância** (a v1 tem uma só, ADR 0014); reiniciar o contêiner zera os contadores.
- Cada chave de partição cria um limitador em cache; a chave aqui é o `ownerId`, de conjunto limitado de usuários, e não texto livre.
- Nomes e valores de configuração da seção 2 (D11) são **propostos**; os demais itens vêm do ADR 0013.

**Não verificado por mim** (o código da Foundation não estava disponível): o tipo `ErrorDetails` (campos e nome serializado), o nome do método de aviso do `ILoggerManager` (o ADR 0020 cita `LogWarn`) e as rotas dos health checks. O Passo 0 levanta tudo.

## 4. Atenção antes de começar

1. **Status 429 explícito.** Sem configurar o status de rejeição, o limitador devolve 503. Há teste que prova o 429.
2. **O limitador não captura exceções de domínio.** O 429 sai do limitador, **antes** dos handlers de exceção do `Service`, então o corpo é escrito explicitamente com o **mesmo tipo `ErrorDetails`** da Foundation e o mesmo formato de serialização das outras respostas de erro (Passo 0, item 1).
3. **A ordem do pipeline importa.** Limitador antes da autenticação enxerga sempre um usuário anônimo e nunca aplica o limite por dono.
4. **Isenção de saúde por rota.** A isenção do health check é feita no teste de rota (Passo 3), e **não** por atributo, porque o atributo de desligar limite não se aplica ao limitador global. As rotas vêm do Passo 0.
5. **Uma só leitura do dono.** O middleware do dono (spec 0004) e o limitador devem ler o identificador do usuário **do mesmo jeito**. O Passo 1 extrai essa leitura para uma classe única, usada pelos dois.
6. **Valores nos testes.** Os testes de integração em geral usam limites **altos** (para não interferirem); só os testes de limite os reduzem. O Passo 5 ajusta a fábrica para isso.
7. **Testes de concorrência não podem depender de tempo real.** O teste do teto global usa uma barreira controlada (a requisição lenta só termina quando o teste libera), e não `Task.Delay`.
8. **Nenhuma dependência nova.** Se algo parecer exigir pacote adicional, **parar e perguntar**.

## 5. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Projeto |
| --- | --- | --- |
| 0 | Inventário | (sem alterações) |
| 1 | Leitura única do dono | `Service` |
| 2 | Configuração dos limites e validação | `Service` |
| 3 | Limitador, resposta 429 e pipeline | `Service` |
| 4 | Aviso em log da rejeição | `Service` |
| 5 | Fábrica de testes e endpoints de teste | `Test.Suporte`, `Service.Test` |
| 6 | Testes | `Service.Test` |
| 7 | README, `appsettings` e fechamento | `Service`, docs |

---

## Passo 0: Inventário

**Não alterar nada.** Anexar ao PR:

1. **`ErrorDetails`:** namespace, campos e nomes serializados em JSON. Capturar o corpo real de uma resposta 404 dos testes da spec 0004 (`Get_WhenEntityNotFound_...`) para servir de modelo do corpo do 429.
2. **Rotas dos health checks** (as mesmas usadas nos testes da spec 0004) e, se existir, o jeito de a Foundation marcá-las.
3. Nome exato dos métodos de aviso e de erro do `ILoggerManager`.
4. Código atual do middleware do dono (spec 0004, Passo 4): como ele obtém o `Guid` do usuário.
5. Opções de serialização JSON usadas pelo MVC no `Service` (para escrever o corpo do 429 com o mesmo formato).
6. Estado do `Program.cs` e do `appsettings.json` do `Service` após a spec 0004.

**Critério de pronto:** respostas anexadas; divergências em relação à seção 3 listadas, sem corrigir.

---

## Passo 1: Leitura única do dono

Em `Service/Seguranca/` (criar a pasta se não existir):

- **Classe estática `LeitorDoDono`** com um método `TentarObter(ClaimsPrincipal usuario, out Guid dono)` que devolve verdadeiro e o `Guid` quando o usuário está autenticado e traz a claim do dono (a mesma lida pelo middleware, Passo 0, item 4) com valor que converte em `Guid`; falso em qualquer outro caso (sem usuário, não autenticado, sem claim, valor inválido). Nunca lança exceção.
- **Refatorar o middleware do dono** (spec 0004) para usar `LeitorDoDono.TentarObter`. O comportamento e os testes dele **não mudam**.

**Testes** (`Service.Test/Seguranca/LeitorDoDonoTests`):

- `TentarObter_WhenUsuarioAutenticadoComDonoValido_RetornaVerdadeiroEOGuid`
- `TentarObter_WhenUsuarioNaoAutenticado_RetornaFalso`
- `TentarObter_WhenSemClaim_RetornaFalso`
- `TentarObter_WhenClaimComValorInvalido_RetornaFalso` (inclui valor com quebra de linha)
- `TentarObter_WhenUsuarioNulo_RetornaFalso`

**Critério de pronto:** testes do middleware da spec 0004 continuam verdes.

---

## Passo 2: Configuração dos limites e validação

Em `Service/Configuracao/` (ou a pasta de configuração que o `Service` já tiver):

- **`LimiteDeTaxaOptions`:** classe de opções ligada à seção `LimiteDeTaxa`, com a subseção `Api` contendo:
  - `Geral`: `Limite` (inteiro), `JanelaSegundos` (inteiro);
  - `Upload`: `Limite`, `JanelaSegundos`;
  - `TetoGlobal`: `Simultaneas` (inteiro).
- **Validação na inicialização** (`ValidateOnStart`, com um validador de opções): cada valor deve ser **maior que zero**; valor não positivo faz a aplicação **falhar na inicialização** com mensagem em português que cita a **chave completa**, por exemplo: "Configuração inválida: 'LimiteDeTaxa:Api:Geral:Limite' deve ser maior que zero." Valor ausente (zero por padrão do tipo) cai na mesma regra.
- **Constante `SegmentosPorJanela`** no código (valor 6), documentada: define a granularidade da janela deslizante; **não** é configuração.
- **Nomes das políticas** em constantes: o nome da política de upload (`upload`) fica numa constante pública, usada pelo atributo na fase 7 e pelos testes.

**Valores padrão em `Service/appsettings.json`** (valores não são segredo):

| Chave | Valor |
| --- | --- |
| `LimiteDeTaxa:Api:Geral:Limite` | 120 |
| `LimiteDeTaxa:Api:Geral:JanelaSegundos` | 60 |
| `LimiteDeTaxa:Api:Upload:Limite` | 20 |
| `LimiteDeTaxa:Api:Upload:JanelaSegundos` | 600 |
| `LimiteDeTaxa:Api:TetoGlobal:Simultaneas` | 50 |

**Critério de pronto:** compila; os testes de configuração do Passo 6 passam.

---

## Passo 3: Limitador, resposta 429 e pipeline

### 3.1 Registro dos serviços

Em um método de extensão do `Service` (por exemplo, `AdicionarLimiteDeTaxa`, na pasta `Extensions`), chamado do `Program.cs` na região de configuração:

- Registra `LimiteDeTaxaOptions` com validação (Passo 2).
- Configura o limitador com:
  - **`RejectionStatusCode` = 429** (seção 4, item 1);
  - **Limitador global encadeado** de dois limitadores, avaliados em sequência:
    1. **teto global:** limite de requisições simultâneas com `PermitLimit` = `TetoGlobal:Simultaneas` e **fila zero** (rejeita imediatamente), sem partição, **exceto** para as rotas de saúde, que recebem "sem limite" (seção 4, item 4);
    2. **por dono:** janela deslizante particionada por `ownerId` (lido por `LeitorDoDono`), com `PermitLimit` = `Geral:Limite`, janela = `Geral:JanelaSegundos`, `SegmentsPerWindow` = `SegmentosPorJanela`, **fila zero**, reposição automática ligada. Sem dono (requisição anônima) → "sem limite" (D5). Rotas de saúde também → "sem limite".
  - **Política nomeada `upload`** (nome da constante do Passo 2): janela deslizante por `ownerId` com `Upload:Limite`, `Upload:JanelaSegundos` e os mesmos `SegmentosPorJanela` e fila zero; sem dono → "sem limite".
  - **Tratamento de rejeição:** o do Passo 3.2.

### 3.2 Resposta 429

- Define o status 429, o tipo de conteúdo JSON e escreve o corpo como `ErrorDetails` (Passo 0, item 1), no **mesmo formato de serialização** das outras respostas de erro (Passo 0, item 5).
- **Mensagens em português, em constantes** (um só lugar; ADR 0018): uma para rejeição por **janela** ("Muitas requisições em pouco tempo. Tente novamente em instantes.") e outra para o **teto global** ("O servidor está ocupado. Tente novamente em instantes."). A mensagem do corpo diz nada além disso (sem nome de política, sem contagem).
- **`Retry-After`:** quando os metadados da rejeição trazem o tempo de espera, envia o cabeçalho em **segundos inteiros arredondados para cima**, com **mínimo 1**. Sem tempo conhecido (teto global), **não envia** o cabeçalho.
- O cálculo do arredondamento fica numa **função estática pura e testável** (`CalculadoraDeRetryAfter`), recebendo um `TimeSpan` e devolvendo os segundos (inteiro).
- Respeita o `CancellationToken` da requisição ao escrever o corpo; **nunca** engole exceção.

### 3.3 Pipeline em `Program.cs`

No ponto reservado pela spec 0004 (item 4 do pipeline): depois do middleware do dono e **depois** do ponto reservado da autenticação, chamar `UseRateLimiter()`. Atualizar o comentário do ponto reservado: autenticação (fase 2) → middleware do dono → autorização (fase 2) → **limitador**. Nesta spec, o limitador fica logo depois do middleware do dono.

**Critério de pronto:** o `Service` sobe; os testes dos Passos 5 e 6 passam.

---

## Passo 4: Aviso em log da rejeição

No tratamento de rejeição (Passo 3.2), antes de escrever a resposta:

- Registra **um aviso** pelo `ILoggerManager` (resolvido pelos serviços da requisição), em português, com a **natureza** da rejeição (janela ou teto global) e a **rota** como placeholders nomeados. O `TraceId` e o `OwnerId` já saem pelos renderizadores do `nlog.config` (spec 0004).
- **Não** registra token, cabeçalhos, corpo da requisição nem IP (D10).
- **Sem `try/catch` em volta do log.** O NLog não lança exceção por padrão; se lançar, a exceção segue pelo tratamento normal e não é engolida.

**Critério de pronto:** teste de log do Passo 6 passa.

---

## Passo 5: Fábrica de testes e endpoints de teste

### 5.1 `Test.Suporte/Api/FlashcardApiFactory` (alterar a da spec 0004)

- Passa a aplicar, **por padrão**, limites altos: `Geral:Limite` e `Upload:Limite` iguais a 100000, `TetoGlobal:Simultaneas` igual a 100000, janelas de 60 e 600 segundos.
- O construtor (ou um método de configuração) aceita **sobreposições** de qualquer chave `LimiteDeTaxa:*` para os testes de limite as reduzirem.

### 5.2 `Service.Test/Suporte/`

- **`LimiteDeTaxaDeTesteController`** (só nos testes, registrado por `AddApplicationPart` como o da spec 0004), com rotas sob `/teste/`:
  - `/teste/limitado`: responde 200 (sem política extra; vale o limite geral);
  - `/teste/upload`: com o atributo de política nomeada da constante `upload`; responde 200;
  - `/teste/lento`: espera um **portão** controlado pelo teste (uma barreira assíncrona que o teste libera) antes de responder 200. O portão é um serviço de teste registrado na fábrica.
- Os testes definem o dono pelo cabeçalho de teste da spec 0004 (o filtro de inicialização que preenche `HttpContext.User`). **Verificar que esse filtro roda antes do middleware do dono e do limitador.**

**Critério de pronto:** compila; a fábrica sobe com os limites altos por padrão.

---

## Passo 6: Testes

Em `Service.Test`, nomes `<Membro>_When<Condicao>_<Resultado>`. Os de integração usam a `FlashcardApiFactory` e a coleção do PostgreSQL (exigem Docker), exceto os de configuração e de `CalculadoraDeRetryAfter`, que não precisam de banco.

### 6.1 `LimiteDeTaxaOptionsTests` e inicialização

- `Host_WhenLimiteGeralZero_FalhaCitandoAChave` (e análogos para `Geral:JanelaSegundos`, `Upload:Limite`, `Upload:JanelaSegundos`, `TetoGlobal:Simultaneas`; usar teoria com os valores 0 e -1)
- `Host_WhenValoresPadraoDoAppsettings_Inicia`
- `Host_WhenLimiteInvalido_MensagemNaoContemConnectionString`

### 6.2 `CalculadoraDeRetryAfterTests`

- `Calcular_WhenFracaoDeSegundo_ArredondaParaCima` (0,2 s → 1)
- `Calcular_WhenSegundoExato_MantemOValor` (1,0 s → 1; 60 s → 60)
- `Calcular_WhenFracaoAcimaDeInteiro_ArredondaParaCima` (1,01 s → 2; 59,2 s → 60)
- `Calcular_WhenZeroOuNegativo_RetornaMinimoDeUm`

### 6.3 `LimiteGeralPorDonoTests` (limite geral reduzido para 3 por 60 s)

- `Get_WhenExcedeLimiteGeral_Retorna429`
- `Get_WhenRejeitado_CorpoEhErrorDetailsEmPortugues` (mesmos campos do corpo de um 404; mensagem igual à constante da janela)
- `Get_WhenRejeitadoPorJanela_EnviaRetryAfterInteiroEntre1E60`
- `Get_WhenCotaDeUmDonoEsgotada_OutroDonoNaoEhAfetado`
- `Get_WhenSemUsuario_NaoAplicaLimitePorDono` (mais requisições que o limite, todas 200)

### 6.4 `LimiteDeUploadTests` (upload reduzido para 2 por 600 s)

- `Post_WhenExcedeLimiteDeUpload_Retorna429`
- `Get_WhenUploadEsgotado_LimiteGeralNaoEhAfetado`
- `Post_WhenUploadDeUmDonoEsgotado_OutroDonoNaoEhAfetado`

### 6.5 `TetoGlobalTests` (teto reduzido para 1)

- `Get_WhenTetoGlobalExcedido_Retorna429SemRetryAfter` (uma requisição para `/teste/lento` fica retida no portão; uma segunda recebe 429 com a mensagem do teto global e **sem** `Retry-After`; o teste libera o portão e confere que a primeira conclui com 200)
- `Get_WhenTetoGlobalOcupado_RotaDeSaudeNaoEhLimitada` (com o portão ocupado, a rota de saúde responde 200)
- `Get_WhenPortaoLiberado_NovaRequisicaoPassa`

### 6.6 `IsencaoDeSaudeTests`

- `Get_WhenCotaGeralEsgotada_RotaDeSaudeContinuaRespondendo` (todas as rotas de saúde do Passo 0)

### 6.7 `LogDeRejeicaoTests` (coleção `Log` da spec 0004)

- `Rejeicao_WhenLimiteExcedido_RegistraAvisoComRotaESemDadosSensiveis` (a linha do alvo de log em memória contém a rota, o `OwnerId` do dono do teste e o `TraceId`; **não** contém o valor do cabeçalho de teste do dono como token, nem cabeçalhos, nem IP)
- `Rejeicao_WhenLimiteExcedido_NaoRegistraComoErro` (nível de aviso, não de erro)

### 6.8 `OrdemDoPipelineTests`

- `Get_WhenLimiteExcedido_AntesDeAutorizacaoJaTemDonoDefinido` (a rejeição do limite por dono só acontece **depois** de o middleware do dono ter gravado a tag: a linha de aviso traz o `OwnerId`)

Testes do ADR 0019 relacionados que ficam para a spec 0007 (Presentation): limite de cadastro, de login e de refresh por IP, interruptor de cadastro e ordem do pipeline com a página de status.

**Critério de pronto:** `dotnet test Service.Test` verde com o Docker em execução; teste de arquitetura da spec 0001 verde.

---

## Passo 7: README, `appsettings` e fechamento

- `Service/README.md`: seção "Limite de taxa" com a tabela de chaves (seção 2, D3 e D8), o comportamento por situação (anônimo, por dono, upload, teto global, saúde), o que o cliente recebe (429, mensagem, `Retry-After`) e a **regra de implantação do ADR 0013**: a API só é alcançável pela rede interna do `compose`.
- **ADR 0013:** acrescentar uma linha em "Consequências" ou numa seção "Implementação": a camada da API está implementada (referência a esta spec), com o valor do teto global e a decisão de omitir `Retry-After` na rejeição por teto. **Não** mudar o status (a camada da Presentation ainda não existe).
- **Calibração:** registrar no ADR que os valores iniciais serão calibrados na fase 8, com teste de carga.
- Marcar o **Status** desta spec como "implementada (data)".
- Commits em português, um por passo.

---

## 6. Validação ponta a ponta

1. `dotnet build`: sem erros nem avisos novos.
2. `dotnet test` na solution, com o Docker em execução: tudo verde.
3. Com o `Service` no ar (spec 0004) e limites baixos por variável de ambiente (por exemplo, `LimiteDeTaxa__Api__Geral__Limite=3`), em `Development` e com os endpoints de teste **não** presentes (eles só existem nos testes): a validação manual cobre apenas a **inicialização** (valores inválidos derrubam o processo, valores padrão sobem) e a rota de saúde sob o teto. O comportamento por dono é coberto pelos testes de integração.
4. `LimiteDeTaxa__Api__TetoGlobal__Simultaneas=0 dotnet run --project Service`: o processo termina com a mensagem que cita `LimiteDeTaxa:Api:TetoGlobal:Simultaneas`.
5. `git grep -n "RejectionStatusCode"`: aparece uma só vez, configurado como 429.

## 7. Riscos e pontos de atenção

- **Sem autenticação nesta fase** (spec 0004), o limite por dono só é provado com o principal falso dos testes. O teste de ponta a ponta com JWT real entra na fase 2, junto da autenticação, e **deve ser acrescentado à spec daquela fase**.
- **Contadores em memória por instância.** Com mais de uma instância, o limite efetivo é multiplicado (ADR 0013, consequências). A v1 tem uma só.
- **Usuário legítimo bloqueado por uso intenso** (uma sessão de estudo rápida pode passar de 120 requisições por minuto?). A sessão de estudo faz poucas chamadas por cartão, então o risco é baixo; a calibração da fase 8 confirma.
- **Teto global de 50** é um valor inicial sem medição (D8). Calibrar com teste de carga.
- **Rejeição por teto sem `Retry-After`:** a Presentation mostra a mensagem do 429 (ADR 0018); sem o cabeçalho, ela não sugere tempo de espera.
- **Isenção de saúde por rota depende das rotas do `MapLumiaHealthChecks`.** Se a Foundation mudar as rotas, o teste `IsencaoDeSaudeTests` quebra antes de chegar a produção.

## 8. Fora de escopo

- Limite por IP da Presentation, interruptor de cadastro e 429 da Presentation (spec 0007).
- Aplicar a política `upload` a um endpoint real (fase 7).
- Aplicar o limite aos endpoints de autenticação (fase 2).
- Limitador distribuído ou de várias instâncias (novo ADR se um dia houver mais de uma instância).
- Calibração por teste de carga (fase 8).
