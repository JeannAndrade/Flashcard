# Especificação técnica: Health checks no pacote `AspNetCore.Web` (LumiaFoundation)

- Data: 2026-11-27
- Status: **rascunho para aprovação** (D1, D2 e D3 são *Proposta*)
- ADRs relacionados: 0020 (item 5, health checks da Presentation), 0013 (isenção do limite de taxa), 0021
- Repositórios afetados: **LumiaFoundation** (`AspNetCore.Web`). O Flashcard **não** é alterado nesta spec; ele consome a nova versão na spec 0006 (host da `Presentation`).
- Necessária para a spec 0006: a Presentation referencia `AspNetCore.Web`, e o `MapLumiaHealthChecks` hoje só existe em `AspNetCore.Api` (Guia de Integração, seção 15). Decidido pelo usuário em 2026-11-27: criar a extensão no pacote `Web`.

> Este documento é uma especificação para outro dev implementar. Não contém código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório.

---

## 1. Resumo

Acrescenta ao `Lumia.Foundation.AspNetCore.Web` o mesmo contrato de health checks que o `AspNetCore.Api` já oferece: **liveness** (`/health/live`, sem executar verificações) e **readiness** (`/health/ready`, só verificações com a tag de readiness), ambas anônimas, com resposta **mínima** em texto puro (`Healthy` ou `Unhealthy`, sem detalhes) e **503** quando `Unhealthy`. Assim, hosts Web (como a Presentation do Flashcard) ganham o mesmo comportamento sem referenciar o pacote da API. Os caminhos e a tag passam a ter constantes também no `Web`, para quem **consulta** a saúde de outro serviço (a Presentation consulta o `health/ready` da API) não precisar de um literal.

Mudança **aditiva**: nada existente no `Web` nem no `Api` é alterado ou removido. Nenhum impacto no Vault.

## 2. Decisões

| Item | Decisão | Situação / origem |
|---|---|---|
| D1 | **Implementar no `Web` com namespace e nomes de tipo próprios** (`LumiaFoundation.AspNetCore.Web.HealthChecks`), com o **mesmo comportamento** do `Api` (rotas, tag, resposta, códigos). Não mover o código existente do `Api` nem criar pacote novo | **Proposta** (alternativas na seção 3) |
| D2 | Os nomes dos **métodos de extensão** seguem os do `Api` (`ConfigureHealthChecks`, `MapLumiaHealthChecks`), para o `Program.cs` dos hosts ficar igual. Por serem extensões em tipos diferentes de namespaces diferentes, **um host que referencie os dois pacotes e importe os dois namespaces terá ambiguidade**; isso é documentado e **não** é um caso suportado (um host é Api ou Web) | **Proposta** |
| D3 | Versão do pacote `Lumia.Foundation.AspNetCore.Web`: **0.33.0** (de 0.32.1; adição de tipos públicos, sem quebra). O `Api` **não** muda de versão. A numeração é decisão sua; se `Api` e `Web` devem andar juntos, a alternativa é publicar os dois em 0.33.0 | **Proposta** (decisão do usuário) |
| D4 | Nenhuma dependência nova: só `Microsoft.AspNetCore.App` (health checks e roteamento já fazem parte do framework) | regras do projeto |
| D5 | O mapeamento devolve o construtor de convenções do endpoint (como o do `Api`, se for o caso), para o host poder aplicar convenções como a **isenção do limitador de taxa** (spec 0008 do Flashcard). O Passo 0 confirma o tipo de retorno do `Api` e o `Web` o **iguala** | consequência do ADR 0013 |

## 3. Opções consideradas para D1

- **A (recomendada): copiar o contrato para o `Web`, em namespace próprio.** Prós: zero risco para o Vault e para o `Api`; sem pacote novo; sem dependência entre `Web` e `Api`; reversível. Contras: pequena duplicação (dezenas de linhas); duas fontes do mesmo contrato, que podem divergir. Mitigação: testes de paridade (Passo 4) e uma nota nos dois READMEs apontando para o outro.
- **B: mover o código para um pacote comum** (por exemplo `Core` ou um novo pacote `AspNetCore.Common`) e fazer `Api` e `Web` referenciá-lo. Prós: uma fonte única. Contras: o `Core` provavelmente **não** tem referência ao framework ASP.NET (a ser conferido no Passo 0); um pacote novo é dependência nova para os dois; e **mover tipo público do `Api` quebra o Vault** (muda namespace ou assembly). Só vale como passo à parte, com sinalização de impacto.
- **C: o `Web` referenciar o `Api`.** Contras: arrasta controllers, filtros e OpenAPI para hosts que não os usam, e acopla dois pacotes hoje independentes. Desaconselhada.

A opção A não impede a B depois: quando houver um terceiro consumidor, unifica-se com o impacto sinalizado.

## 4. Verificações já feitas (não repetir)

Vindas do Guia de Integração atualizado (2026-11-27), seção 15:

- No `Api`, `MapLumiaHealthChecks()` **não aceita rotas configuráveis**; as rotas são constantes (`LumiaHealthCheckPaths.Live` e `.Ready`), valores `/health/live` e `/health/ready`.
- **Liveness:** anônima; não executa nenhuma verificação; texto simples `Healthy` enquanto o processo responde.
- **Readiness:** anônima; executa **somente** as verificações com a tag de readiness (`LumiaHealthCheckTags.Ready`); texto simples `Healthy` ou `Unhealthy`, **sem** detalhes das verificações; `Unhealthy` resulta em HTTP **503**.
- A Foundation não atribui a tag de readiness automaticamente; o host a passa ao registrar a verificação.
- O `EFRepository` tem `AddDbContextHealthCheck<TContext>(name, failureStatus, tags, timeout)`, com tempo limite padrão de 5 s.
- O ADR 0020 já registra que o `MapLumiaHealthChecks` do `Api` "devolve só `Healthy` ou `Unhealthy` em texto puro, sem detalhes (conferido no código, com testes)".

**Não verificado por mim** (o código da Foundation não estava acessível): namespace e assembly dos tipos `LumiaHealthCheckPaths` e `LumiaHealthCheckTags`; a assinatura exata de `ConfigureHealthChecks()` e do tipo de retorno de `MapLumiaHealthChecks()`; como a resposta de texto puro é escrita (escritor próprio ou `ResponseWriter`); o mapeamento de `Degraded`; o projeto de testes do `Web`. O Passo 0 levanta tudo.

## 5. Atenção antes de começar

1. **Não alterar nada no `AspNetCore.Api`** nem em tipo público existente do `Web`. Se achar que precisa, **parar e perguntar**.
2. **Paridade é o requisito.** O `Web` deve responder **exatamente** como o `Api`: mesmos caminhos, mesma tag, mesmo texto, mesmos códigos HTTP, mesmo `Content-Type`. Copiar o comportamento do código existente, **não** reinterpretá-lo a partir desta spec.
3. **Resposta mínima.** Nunca escrever nome de verificação, descrição, duração, exceção ou dado da conexão no corpo ou em cabeçalho. É decisão de segurança (a Presentation é publicada).
4. **Anônimo por desenho.** As duas rotas ficam acessíveis sem autenticação, **mesmo** quando o host definir uma política de autorização padrão (fallback policy) na fase 2.
5. **A tag e os caminhos são constantes públicas**, em um lugar só. Nenhum literal `"ready"`, `"/health/live"` ou `"/health/ready"` fora delas, nem nos testes.
6. **Não registrar nenhuma verificação por padrão.** `ConfigureHealthChecks()` só prepara o serviço; cada host registra as suas.
7. **Publicar o pacote antes** de a spec 0006 ser implementada. O mantenedor usa o NuGet e uma pasta local (`~/NuGetPackages`); seguir o procedimento das versões anteriores.

## 6. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Onde |
|---|---|---|
| 0 | Inventário do `Api` e do `Web` | LumiaFoundation (sem alterações) |
| 1 | Constantes de caminho e de tag | `AspNetCore.Web` |
| 2 | `ConfigureHealthChecks` | `AspNetCore.Web` |
| 3 | `MapLumiaHealthChecks` | `AspNetCore.Web` |
| 4 | Testes | projeto de testes do `Web` |
| 5 | Documentação | README do `Web`, README do `Api`, guias |
| 6 | Versão e publicação | `AspNetCore.Web` |
| 7 | Fechamento | docs do Flashcard |

---

## Passo 0: Inventário

**Não alterar nada.** Responder e anexar ao PR:

1. **Implementação atual no `Api`:** colar (ou listar) os arquivos `HealthCheckEndpointExtensions` e `ConfigureHealthChecks`, com **namespace, assinatura, tipo de retorno, constantes, predicados de liveness e readiness, escritor da resposta, códigos de status (inclusive para `Degraded`) e uso de `AllowAnonymous`**.
2. **Onde ficam `LumiaHealthCheckPaths` e `LumiaHealthCheckTags`** (assembly e namespace). O `EFRepository` os referencia? Se estiverem num pacote que o `Web` **já** referencia (por exemplo `Core`), **parar e perguntar**: pode haver uma opção melhor que a cópia (seção 3, opção B).
3. **`AspNetCore.Web`:** `TargetFramework`, `FrameworkReference` (`Microsoft.AspNetCore.App`), versão atual do pacote (esperada 0.32.1), pastas e namespaces existentes (convenção para onde entra `HealthChecks`).
4. **Projeto de testes do `Web`:** existe? Nome, pacotes (`Microsoft.AspNetCore.Mvc.Testing` ou equivalente) e como os testes de host são feitos hoje. Se **não** existir, **parar e perguntar** (criar um projeto de teste é decisão).
5. **Testes do `Api` sobre saúde:** nomes e o que cobrem (servem de modelo para a paridade, Passo 4).
6. **Como as versões de `Api` e `Web` são numeradas** (juntas ou separadas) e como se publica na pasta local.
7. **README e guia de uso** onde a saúde é descrita hoje.

**Critério de pronto:** respostas anexadas; divergências em relação às seções 4 e 5 listadas, sem corrigir.

---

## Passo 1: Constantes de caminho e de tag

Em `AspNetCore.Web/HealthChecks/` (pasta e namespace conforme o Passo 0, item 3):

- **`LumiaWebHealthCheckPaths`:** classe estática com duas constantes de texto, `Live` (`/health/live`) e `Ready` (`/health/ready`). Os valores são **iguais** aos do `Api` (Passo 0, item 1). Comentário em português dizendo que o contrato espelha o do `AspNetCore.Api` e que **hosts Web também usam estas constantes para consultar a saúde de outro serviço** (sem o `Api`).
- **`LumiaWebHealthCheckTags`:** classe estática com a constante `Ready` (texto igual ao do `Api`).
- **Nomes** com o prefixo `LumiaWeb...` para **não colidirem** com `LumiaHealthCheckPaths` e `LumiaHealthCheckTags` do `Api` (D1, D2). Se o Passo 0 mostrar outra convenção de nomes no `Web`, **seguir a convenção** e avisar.

**Critério de pronto:** compila; os testes de 4 passam.

---

## Passo 2: `ConfigureHealthChecks`

- Extensão em `IServiceCollection`, **assinatura e retorno iguais** aos do `Api` (Passo 0, item 1), no mesmo estilo (por exemplo, devolver o `IServiceCollection` ou o `IHealthChecksBuilder`, o que o `Api` fizer).
- Efeito: registra o serviço de health checks do ASP.NET Core, **sem nenhuma verificação**. Idempotente: chamar duas vezes não duplica registros nem lança exceção.
- Sem leitura de configuração.

---

## Passo 3: `MapLumiaHealthChecks`

- Extensão em `IEndpointRouteBuilder`, **assinatura e retorno iguais** aos do `Api` (D5), **sem parâmetros de rota** (os caminhos são as constantes do Passo 1).
- Mapeia **duas** rotas:
  - `Live`: predicado que **não executa nenhuma verificação** (`_ => false`, ou o equivalente do `Api`); 200 e `Healthy` enquanto o processo responde;
  - `Ready`: predicado que executa **somente** as verificações com a tag `Ready`.
- **Resposta** idêntica à do `Api`: texto puro, só `Healthy` ou `Unhealthy`, mesmo `Content-Type`, mesmo mapeamento de status (`Unhealthy` → 503; o resto como no `Api`, inclusive `Degraded`, conforme o Passo 0).
- Ambas as rotas **anônimas** (seção 5, item 4).
- Mapear as duas rotas **uma única vez**; chamar o método duas vezes no mesmo host deve falhar de forma clara (comportamento padrão de rotas duplicadas) ou ser idempotente, **igual ao `Api`**.

**Critério de pronto:** compila; um host mínimo responde nas duas rotas; os testes do Passo 4 passam.

---

## Passo 4: Testes

No projeto de testes do `Web` (Passo 0, item 4), com xUnit e hosts mínimos de teste (`WebApplication` com `UseTestServer` ou `WebApplicationFactory`, conforme o padrão existente). Nomes `<Membro>_When<Condicao>_<Resultado>`. **Sem Docker.**

### 4.1 Constantes

- `Caminhos_WhenComparadosAoApi_SaoIguais` (valores literais esperados `"/health/live"` e `"/health/ready"`, escritos **só neste teste**, como contrato)
- `Tag_WhenComparadaAoApi_EhIgual` (valor literal esperado, só neste teste)

### 4.2 Comportamento

- `Liveness_WhenProcessoVivo_Retorna200ComHealthy`
- `Liveness_WhenHaVerificacaoQueFalha_NaoExecutaAVerificacao_Retorna200` (a verificação de teste conta quantas vezes foi executada; zero)
- `Readiness_WhenSemVerificacoes_Retorna200ComHealthy`
- `Readiness_WhenVerificacaoComTagFalha_Retorna503ComUnhealthy`
- `Readiness_WhenVerificacaoComTagPassa_Retorna200ComHealthy`
- `Readiness_WhenVerificacaoSemTagFalha_Retorna200` (a sem tag **não** entra na readiness)
- `Readiness_WhenVerificacaoDemoraEDepoisFalha_NaoExecutaNaLiveness` (a verificação com tag **não** roda na liveness)
- `Saude_WhenResposta_ContemApenasOEstado` (corpo exatamente `Healthy` ou `Unhealthy`; **não** contém o nome da verificação, o texto da exceção nem a descrição)
- `Saude_WhenResposta_TemContentTypeTextoPuro` (mesmo valor do `Api`, Passo 0)
- `Saude_WhenHostComPoliticaDeAutorizacaoPadrao_RotasContinuamAnonimas` (host de teste com fallback policy exigindo usuário; as duas rotas respondem sem credencial)
- `Saude_WhenOutraRota_NaoResponde` (por exemplo `/health` e `/health/outra` dão 404: nenhuma rota além das duas)
- `ConfigureHealthChecks_WhenChamadoDuasVezes_NaoLancaENaoDuplica`
- `MapLumiaHealthChecks_WhenRetornoRecebeConvencao_AplicaNasDuasRotas` (se o retorno for construtor de convenções: aplicar uma convenção de teste, por exemplo um metadado, e conferir nos dois endpoints; é o que permite à spec 0008 do Flashcard isentar a saúde do limitador)

### 4.3 Paridade com o `Api`

- **Se o projeto de testes do `Web` puder referenciar o `Api` só em teste** (sem criar referência de produção): `Paridade_WhenMesmasVerificacoes_RespostasIguaisAsDoApi` roda o mesmo cenário nos dois hosts e compara status, `Content-Type` e corpo, para liveness e readiness (ok e falha).
- **Se não puder** (criaria dependência nova entre projetos), **não referenciar**: o teste é substituído por uma **tabela de valores esperados copiada do Passo 0, item 1** e documentada no próprio teste, com um comentário apontando o arquivo do `Api`. Registrar a decisão no PR.

**Critério de pronto:** `dotnet test` do projeto de testes do `Web` verde, sem Docker.

---

## Passo 5: Documentação

- **README do `AspNetCore.Web`:** seção "Health checks": o que oferece, as duas rotas, a resposta mínima, a tag de readiness, como registrar uma verificação com a tag, exemplo de uso no `Program.cs` (`ConfigureHealthChecks()` e `MapLumiaHealthChecks()`), e o **aviso de que um host não deve importar os namespaces de saúde do `Web` e do `Api` ao mesmo tempo**.
- **README do `AspNetCore.Api`:** nota curta dizendo que o `Web` espelha este contrato e que mudanças de comportamento devem ser feitas **nos dois** (e nos testes de paridade).
- **Guia de uso da Foundation:** registrar a nova funcionalidade do `Web`.
- **Guia de Integração (`GUIA-INTEGRACAO-API-E-ERROS.md`):** na seção 15, ajustar a frase "as rotas são constantes da Foundation (`LumiaHealthCheckPaths`...)" para citar também as constantes do `Web`, e na seção 18 acrescentar a referência ao novo arquivo.

---

## Passo 6: Versão e publicação

- `Lumia.Foundation.AspNetCore.Web`: **0.33.0** (D3, se aprovado), com nota de versão: "Adiciona `ConfigureHealthChecks` e `MapLumiaHealthChecks` no namespace `LumiaFoundation.AspNetCore.Web.HealthChecks`. Mudança aditiva; sem impacto no Vault."
- Publicar no NuGet e na pasta local, como nas versões anteriores. Conferir com um projeto descartável: `dotnet restore` com a referência à 0.33.0 e uma chamada de cada extensão compila.

---

## Passo 7: Fechamento

- **Flashcard, spec 0006:** o Passo 0 da 0006 passa a confirmar a versão publicada; a 0006 já está ajustada para consumir estas constantes e extensões.
- **ADR 0020:** na seção "Em aberto" ou nas consequências, registrar que a Presentation usa o `MapLumiaHealthChecks` do pacote `Web` (0.33.0 ou a versão publicada).
- Marcar o **Status** desta spec como "implementada (data)".
- Commits em português, um por passo.

---

## 7. Validação ponta a ponta

1. `dotnet build` e `dotnet test` na solution da Foundation: verdes, sem avisos novos.
2. Os testes do `Api` continuam verdes **sem alteração** (prova de que o `Api` não mudou).
3. Num host mínimo que referencia **apenas** o `Web` 0.33.0: `curl -i /health/live` → `200`, corpo `Healthy`; `curl -i /health/ready` com uma verificação com tag que falha → `503`, corpo `Unhealthy`, sem nenhum outro texto.
4. `dotnet list package --vulnerable --include-transitive` no `Web`: sem pacote vulnerável.
5. `git diff` da Foundation: **nenhuma** alteração em arquivos do `AspNetCore.Api` além do README (Passo 5).

## 8. Riscos e pontos de atenção

- **Divergência futura entre `Api` e `Web`.** Aceita (opção A). Os testes de paridade e as notas nos READMEs reduzem o risco; unificar em pacote comum fica para quando houver um terceiro consumidor, com impacto sinalizado.
- **Ambiguidade em host que referencia os dois pacotes.** Documentada como caso não suportado. Se algum host precisar dos dois, **parar e perguntar**.
- **Nomes com prefixo `LumiaWeb`** são menos bonitos que os do `Api`, mas evitam colisão de tipos. Se preferir os mesmos nomes (e aceitar a ambiguidade só em hosts com os dois pacotes), a mudança é de nomenclatura e não de comportamento.
- **Resposta mínima.** Qualquer ajuste futuro que acrescente detalhes à resposta precisa de ADR (a Presentation é publicada).

## 9. Fora de escopo

- Qualquer alteração no `AspNetCore.Api`, no `EFRepository` ou no Vault.
- Verificações específicas (banco, API remota): cada host registra as suas. A verificação "API pronta" da Presentation fica no Flashcard (spec 0006).
- Rotas configuráveis, detalhes na resposta, formato JSON, interface de painel de saúde.
- Pacote comum entre `Api` e `Web` (opção B), em spec e ADR próprios.
