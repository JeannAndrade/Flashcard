# Especificação técnica: Health checks compartilhados no pacote `AspNetCore` (LumiaFoundation)

- Data: 2026-11-27
- Status: **rascunho para aprovação** (D2, D3, D4 e D6 são *Proposta*)
- ADRs relacionados: 0020 (item 5, health checks da Presentation), 0013 (isenção do limite de taxa), 0021
- Repositórios afetados: **LumiaFoundation** (`AspNetCore`, `AspNetCore.Web`). O Flashcard **não** é alterado nesta spec; ele consome as novas versões na spec 0006 (host da `Presentation`).
- Necessária para a spec 0006: a Presentation referencia `AspNetCore.Web`, e o `MapLumiaHealthChecks` hoje só existe em `AspNetCore.Api` (Guia de Integração, seção 15).
- Decisões do usuário (2026-11-27): criar a extensão para hosts Web e **reaproveitar o pacote `Lumia.Foundation.AspNetCore`** (hoje obsoleto e praticamente vazio: só tem `LegacyPackageMarker`) como lar do **código compartilhado entre `Api` e `Web`**.

> Este documento é uma especificação para outro dev implementar. Não contém código de implementação: descreve o que fazer em cada classe, a ordem, os testes e a documentação.
> Todo código, comentário, commit e documentação em português. Nomes de tipos e membros seguem o padrão do repositório.

---

## 1. Resumo

O pacote `Lumia.Foundation.AspNetCore` deixa de ser "legado" e passa a ser o **pacote de código ASP.NET Core compartilhado entre `Api` e `Web`**. Esta spec inaugura esse papel com o contrato de **health checks**: **liveness** (`/health/live`, sem executar verificações) e **readiness** (`/health/ready`, só verificações com a tag de readiness), ambas anônimas, com resposta **mínima** em texto puro (`Healthy` ou `Unhealthy`, sem detalhes) e **503** quando `Unhealthy`. O pacote `Web` passa a depender dele, e os hosts Web (a Presentation do Flashcard) ganham o mesmo comportamento do `Api` sem referenciar o pacote da API. As constantes de caminho e de tag ficam disponíveis para quem **consulta** a saúde de outro serviço (a Presentation consulta o `health/ready` da API).

Mudança **aditiva** nos pacotes `AspNetCore` e `Web`. O **`Api` não é alterado** nesta spec (D3): nenhum impacto no Vault.

## 2. Decisões

| Item | Decisão | Situação / origem |
|---|---|---|
| D1 | `Lumia.Foundation.AspNetCore` passa a ser o pacote de **código compartilhado entre `Api` e `Web`** (a marca de legado deixa de valer para as versões novas) | Decidida pelo usuário (2026-11-27) |
| D2 | Conteúdo inicial, no namespace **`LumiaFoundation.AspNetCore.HealthChecks`**: `LumiaHealthCheckPaths` (`Live`, `Ready`), `LumiaHealthCheckTags` (`Ready`), `ConfigureHealthChecks` e `MapLumiaHealthChecks`, com o **mesmo comportamento** do `Api`. **Sem** prefixo `LumiaWeb`: os nomes são os do `Api`, em namespace diferente | **Proposta** (namespace e nomes) |
| D3 | O **`Api` não muda** nesta spec. A etapa seguinte (o `Api` passar a **delegar** ao pacote compartilhado, mantendo os tipos públicos atuais como camadas finas, **sem** `TypeForwardedTo`) é **spec própria**, com sinalização de impacto no Vault e teste de paridade | **Proposta** |
| D4 | **Remover** `LegacyPackageMarker` e a mensagem de obsoleto nas versões novas; atualizar descrição e README do pacote. A depreciação do NuGet é **por versão**: a 0.31.0 pode continuar marcada | **Proposta** |
| D5 | `AspNetCore.Web` passa a **depender** de `AspNetCore` (referência de projeto na solution da Foundation, dependência de pacote ao publicar) | consequência de D1 |
| D6 | Versões: `Lumia.Foundation.AspNetCore` e `Lumia.Foundation.AspNetCore.Web` em **0.33.0** (adição de tipos públicos, sem quebra); `Api` permanece em 0.32.1. Se `Api` e `Web` devem andar juntos, a alternativa é publicar os três em 0.33.0 | **Proposta** (decisão do usuário) |
| D7 | Nenhuma dependência de pacote nova: o `AspNetCore` ganha só a `FrameworkReference` a `Microsoft.AspNetCore.App` (health checks e roteamento fazem parte do framework) | regras do projeto |
| D8 | `MapLumiaHealthChecks` devolve o construtor de convenções do endpoint (como o do `Api`, se for o caso), para o host aplicar convenções como a **isenção do limitador de taxa** (spec 0008 do Flashcard). O Passo 0 confirma o tipo de retorno do `Api` e o pacote compartilhado o **iguala** | ADR 0013 |

## 3. Como o `Api` e o pacote compartilhado convivem (D3)

- Nesta spec existem **duas** implementações do mesmo contrato: a do `Api` (inalterada) e a do pacote compartilhado (nova). O comportamento é o mesmo e o **teste de paridade** (Passo 6) o garante.
- Um host que seja `Api` (Vault, `Service` do Flashcard) continua importando o namespace do `Api` e **não** o do pacote compartilhado. Um host `Web` importa só o do compartilhado. **Importar os dois namespaces no mesmo arquivo gera ambiguidade** de tipo e de extensão; isso é documentado e não é um caso suportado.
- Na etapa seguinte (fora desta spec), o `Api` passa a chamar o código compartilhado por dentro e **mantém seus tipos públicos atuais**, então o Vault continua compilando sem alteração e sem `TypeForwardedTo`. Os valores das constantes são iguais, e o namespace antigo continua válido.

## 4. Verificações já feitas (não repetir)

- O pacote `Lumia.Foundation.AspNetCore` (0.31.0) contém **apenas** `LumiaFoundation.AspNetCore.LegacyPackageMarker` (classe estática vazia com `[Obsolete]`), informado pelo usuário em 2026-11-27. O Guia de Integração (seção 6) registra que nenhum projeto de produção do Vault o referencia; o projeto de testes legado da própria Foundation ainda o referencia.
- Contrato atual do `Api` (Guia de Integração, seção 15): `MapLumiaHealthChecks()` **não aceita rotas configuráveis**; constantes `LumiaHealthCheckPaths.Live` e `.Ready` (`/health/live` e `/health/ready`). **Liveness:** anônima, não executa nenhuma verificação, texto `Healthy`. **Readiness:** anônima, executa **somente** verificações com a tag `LumiaHealthCheckTags.Ready`, texto `Healthy` ou `Unhealthy` sem detalhes, `Unhealthy` resulta em 503. A Foundation não atribui a tag automaticamente; o host a passa.
- O `EFRepository` tem `AddDbContextHealthCheck<TContext>(name, failureStatus, tags, timeout)` (tempo limite padrão 5 s). Ele continua usando a tag do `Api`/compartilhada pelo **valor**, que é igual.
- O ADR 0020 registra que a resposta do `Api` é mínima, "conferido no código, com testes".

**Não verificado por mim** (o código da Foundation não estava acessível): namespace e assembly de `LumiaHealthCheckPaths` e `LumiaHealthCheckTags` no `Api`; assinatura exata de `ConfigureHealthChecks()`; tipo de retorno de `MapLumiaHealthChecks()`; como o texto puro é escrito; mapeamento de `Degraded`; metadados do `.csproj` do `AspNetCore` (descrição, depreciação, `IsPackable`); projetos de teste existentes. O Passo 0 levanta tudo.

## 5. Atenção antes de começar

1. **Não alterar nada no `AspNetCore.Api`** (D3), nem em tipo público existente do `Web`. Se achar que precisa, **parar e perguntar**.
2. **Paridade é o requisito.** O pacote compartilhado deve responder **exatamente** como o `Api`: mesmos caminhos, mesma tag, mesmo texto, mesmos códigos HTTP, mesmo `Content-Type`. Copiar o comportamento do código existente, **não** reinterpretá-lo a partir desta spec.
3. **Resposta mínima.** Nunca escrever nome de verificação, descrição, duração, exceção ou dado da conexão no corpo ou em cabeçalho. É decisão de segurança (a Presentation é publicada).
4. **Anônimo por desenho.** As duas rotas ficam acessíveis sem autenticação, **mesmo** quando o host definir uma política de autorização padrão (fallback policy) na fase 2.
5. **A tag e os caminhos são constantes públicas**, em um lugar só (neste pacote). Nenhum literal `"ready"`, `"/health/live"` ou `"/health/ready"` fora delas, nem nos testes (exceto o teste de paridade, que fixa os valores esperados como contrato).
6. **Não registrar nenhuma verificação por padrão.** `ConfigureHealthChecks()` só prepara o serviço; cada host registra as suas.
7. **Remover o `LegacyPackageMarker` é a única remoção** desta spec (D4) e só depois de o Passo 0 confirmar que **nada** o referencia (nem o projeto de testes legado). Se algo o referenciar, **parar e perguntar**.
8. **Publicar os pacotes antes** de a spec 0006 ser implementada. O mantenedor usa o NuGet e uma pasta local (`~/NuGetPackages`); seguir o procedimento das versões anteriores. Publicar **primeiro o `AspNetCore`** e **depois o `Web`** (o `Web` depende dele).

## 6. Ordem de implementação

Cada passo termina com build e testes verdes antes do seguinte.

| # | Passo | Onde |
|---|---|---|
| 0 | Inventário | LumiaFoundation (sem alterações) |
| 1 | Preparar o pacote `AspNetCore` | `AspNetCore` |
| 2 | Constantes de caminho e de tag | `AspNetCore` |
| 3 | `ConfigureHealthChecks` | `AspNetCore` |
| 4 | `MapLumiaHealthChecks` | `AspNetCore` |
| 5 | `Web` passa a depender do `AspNetCore` | `AspNetCore.Web` |
| 6 | Testes | projeto de testes do `AspNetCore` |
| 7 | Documentação | READMEs e guias |
| 8 | Versão e publicação | `AspNetCore`, `AspNetCore.Web` |
| 9 | Fechamento | docs |

---

## Passo 0: Inventário

**Não alterar nada.** Responder e anexar ao PR:

1. **Implementação atual no `Api`:** colar (ou listar) os arquivos de `HealthCheckEndpointExtensions` e de `ConfigureHealthChecks`, com **namespace, assinatura, tipo de retorno, constantes, predicados de liveness e readiness, escritor da resposta, códigos de status (inclusive para `Degraded`) e uso de `AllowAnonymous`**.
2. **Onde ficam `LumiaHealthCheckPaths` e `LumiaHealthCheckTags`** hoje (assembly e namespace) e **quem os referencia** (`EFRepository`, `Api`, testes).
3. **Pacote `AspNetCore`:** conteúdo completo (confirmar que só tem o `LegacyPackageMarker`), `.csproj` (`TargetFramework`, `FrameworkReference`, descrição, `PackageReadmeFile`, propriedades de depreciação ou de obsoleto), versão (0.31.0) e **quem referencia o pacote ou o marcador** (projeto de testes legado, qualquer outro).
4. **Projeto de testes do `AspNetCore`:** existe (o legado)? Nome, pacotes (`Microsoft.AspNetCore.Mvc.Testing` ou equivalente) e o que testa hoje. Se **não** existir ou **não servir**, **parar e perguntar** (criar projeto de teste é decisão).
5. **`AspNetCore.Web`:** `TargetFramework`, `FrameworkReference`, versão atual (esperada 0.32.1), convenção de referência a outros projetos da solution.
6. **Testes do `Api` sobre saúde:** nomes e o que cobrem (modelo da paridade, Passo 6).
7. **Como as versões são numeradas e publicadas** (juntas ou separadas; pasta local).
8. **README e guia de uso** onde a saúde é descrita hoje.

**Critério de pronto:** respostas anexadas; divergências em relação às seções 4 e 5 listadas, sem corrigir.

---

## Passo 1: Preparar o pacote `AspNetCore`

- **`FrameworkReference`** a `Microsoft.AspNetCore.App` no `.csproj` (D7), se ainda não houver. **Nenhum `PackageReference` novo.**
- **Remover** `LegacyPackageMarker` (D4), depois de o Passo 0, item 3, confirmar que ninguém o usa.
- **Metadados do pacote:** descrição nova ("Código ASP.NET Core compartilhado entre `Lumia.Foundation.AspNetCore.Api` e `Lumia.Foundation.AspNetCore.Web`"); remover qualquer propriedade ou texto que declare o pacote obsoleto; criar ou atualizar o README do pacote com a **política do pacote**: "só entra aqui código usado por **ambos** `Api` e `Web`; código usado por um só vai para o pacote dele".
- **Pasta e namespace:** `HealthChecks/` e `LumiaFoundation.AspNetCore.HealthChecks` (D2); se a Foundation tiver convenção de pastas, seguir a convenção e avisar.

**Critério de pronto:** o pacote compila, sem o marcador e sem aviso de obsoleto.

---

## Passo 2: Constantes de caminho e de tag

Em `AspNetCore/HealthChecks/`:

- **`LumiaHealthCheckPaths`:** classe estática com duas constantes de texto, `Live` (`/health/live`) e `Ready` (`/health/ready`). Valores **iguais** aos do `Api` (Passo 0, item 1). Comentário em português: o contrato espelha o do `AspNetCore.Api`; hosts Web também usam estas constantes para **consultar** a saúde de outro serviço.
- **`LumiaHealthCheckTags`:** classe estática com a constante `Ready`, texto **igual** ao do `Api`.
- Mesmos nomes dos tipos do `Api`, em namespace diferente (D2). Registrar no comentário a nota da seção 3 sobre a ambiguidade.

**Critério de pronto:** compila; os testes de 6.1 passam.

---

## Passo 3: `ConfigureHealthChecks`

- Extensão em `IServiceCollection`, **assinatura e retorno iguais** aos do `Api` (Passo 0, item 1).
- Efeito: registra o serviço de health checks do ASP.NET Core, **sem nenhuma verificação**. Idempotente: chamar duas vezes não duplica registros nem lança exceção.
- Sem leitura de configuração.

---

## Passo 4: `MapLumiaHealthChecks`

- Extensão em `IEndpointRouteBuilder`, **assinatura e retorno iguais** aos do `Api` (D8), **sem parâmetros de rota** (os caminhos são as constantes do Passo 2).
- Mapeia **duas** rotas:
  - `Live`: predicado que **não executa nenhuma verificação**; 200 e `Healthy` enquanto o processo responde;
  - `Ready`: predicado que executa **somente** as verificações com a tag `LumiaHealthCheckTags.Ready`.
- **Resposta** idêntica à do `Api`: texto puro, só `Healthy` ou `Unhealthy`, mesmo `Content-Type`, mesmo mapeamento de status (`Unhealthy` → 503; o resto como no `Api`, inclusive `Degraded`, conforme o Passo 0).
- Ambas as rotas **anônimas** (seção 5, item 4).
- Chamar o método duas vezes no mesmo host deve se comportar **igual ao `Api`** (falha clara por rota duplicada ou idempotente).

**Critério de pronto:** compila; um host mínimo responde nas duas rotas; os testes do Passo 6 passam.

---

## Passo 5: `Web` passa a depender do `AspNetCore`

- **`AspNetCore.Web`:** acrescentar a referência de projeto ao `AspNetCore` (D5), pelo padrão de referências da solution (Passo 0, item 5). **Nenhum código novo no `Web`:** os hosts Web usam os tipos e as extensões do pacote compartilhado, que chegam de forma transitiva.
- Conferir que o `.nuspec`/pacote gerado do `Web` declara a dependência de `Lumia.Foundation.AspNetCore` na versão do Passo 8.
- Não duplicar nem reexportar os tipos de saúde dentro do `Web`.

**Critério de pronto:** a solution compila; o pacote `Web` gerado lista a dependência.

---

## Passo 6: Testes

No projeto de testes do `AspNetCore` (Passo 0, item 4), com xUnit e hosts mínimos de teste (`WebApplication` com `UseTestServer` ou `WebApplicationFactory`, conforme o padrão existente). Nomes `<Membro>_When<Condicao>_<Resultado>`. **Sem Docker.** Se o projeto legado de testes tiver testes do `LegacyPackageMarker`, **removê-los** junto com o marcador.

### 6.1 Constantes

- `Caminhos_WhenLidos_TemOsValoresDoContrato` (literais `"/health/live"` e `"/health/ready"` escritos **só neste teste**, como contrato)
- `Tag_WhenLida_TemOValorDoContrato` (literal esperado, só neste teste)

### 6.2 Comportamento

- `Liveness_WhenProcessoVivo_Retorna200ComHealthy`
- `Liveness_WhenHaVerificacaoQueFalha_NaoExecutaAVerificacao_Retorna200` (a verificação de teste conta quantas vezes foi executada; zero)
- `Readiness_WhenSemVerificacoes_Retorna200ComHealthy`
- `Readiness_WhenVerificacaoComTagFalha_Retorna503ComUnhealthy`
- `Readiness_WhenVerificacaoComTagPassa_Retorna200ComHealthy`
- `Readiness_WhenVerificacaoSemTagFalha_Retorna200` (a sem tag **não** entra na readiness)
- `Liveness_WhenHaVerificacaoComTag_NaoExecutaNaLiveness`
- `Saude_WhenResposta_ContemApenasOEstado` (corpo exatamente `Healthy` ou `Unhealthy`; **não** contém o nome da verificação, o texto da exceção nem a descrição)
- `Saude_WhenResposta_TemContentTypeTextoPuro` (mesmo valor do `Api`, Passo 0)
- `Saude_WhenHostComPoliticaDeAutorizacaoPadrao_RotasContinuamAnonimas` (host de teste com fallback policy exigindo usuário; as duas rotas respondem sem credencial)
- `Saude_WhenOutraRota_NaoResponde` (por exemplo `/health` e `/health/outra` dão 404: nenhuma rota além das duas)
- `ConfigureHealthChecks_WhenChamadoDuasVezes_NaoLancaENaoDuplica`
- `MapLumiaHealthChecks_WhenRetornoRecebeConvencao_AplicaNasDuasRotas` (se o retorno for construtor de convenções: aplicar uma convenção de teste, por exemplo um metadado, e conferir nos dois endpoints; é o que permite à spec 0008 do Flashcard isentar a saúde do limitador)

### 6.3 Paridade com o `Api`

- **Se o projeto de testes puder referenciar o `Api` só em teste** (sem criar referência de produção): `Paridade_WhenMesmasVerificacoes_RespostasIguaisAsDoApi` roda o mesmo cenário nos dois hosts (em hosts separados, cada um importando só o seu namespace) e compara status, `Content-Type` e corpo, para liveness e readiness (ok e falha), e compara os valores das constantes.
- **Se não puder**, **não referenciar**: o teste é substituído por uma **tabela de valores esperados copiada do Passo 0, item 1**, documentada no próprio teste com um comentário apontando o arquivo do `Api`. Registrar a decisão no PR.

### 6.4 Pacote

- `Pacote_WhenWebGerado_DeclaraDependenciaDoAspNetCore` (se houver como testar o `.nuspec` sem criar dependência nova; senão, é conferência manual da validação, seção 7).

**Critério de pronto:** `dotnet test` verde para o `AspNetCore` e para o restante da solution, sem Docker.

---

## Passo 7: Documentação

- **README do `AspNetCore`:** propósito novo (D1), a política do pacote (Passo 1), seção "Health checks" (rotas, resposta mínima, tag, como registrar uma verificação com a tag, exemplo de `Program.cs` com `ConfigureHealthChecks()` e `MapLumiaHealthChecks()`), e o **aviso de ambiguidade** de importar os dois namespaces (seção 3).
- **README do `AspNetCore.Web`:** nota curta dizendo que os health checks vêm do pacote `AspNetCore` e como usá-los.
- **README do `AspNetCore.Api`:** nota curta dizendo que existe um **espelho** do contrato no `AspNetCore` e que uma spec futura fará o `Api` delegar a ele; até lá, mudanças de comportamento devem ser feitas **nos dois** (e nos testes de paridade).
- **Guia de uso da Foundation:** registrar a nova função do pacote `AspNetCore` e a funcionalidade de saúde.
- **Guia de Integração (`GUIA-INTEGRACAO-API-E-ERROS.md`):** na seção 6, ajustar a frase sobre o pacote legado (agora é compartilhado, e não legado); na seção 15, citar as constantes do pacote compartilhado; na seção 18, acrescentar a referência aos novos arquivos.

---

## Passo 8: Versão e publicação

- `Lumia.Foundation.AspNetCore` **0.33.0** e `Lumia.Foundation.AspNetCore.Web` **0.33.0** (D6, se aprovado), com notas de versão:
  - `AspNetCore`: "O pacote deixa de ser legado e passa a conter código compartilhado entre `Api` e `Web`. Adiciona `ConfigureHealthChecks`, `MapLumiaHealthChecks`, `LumiaHealthCheckPaths` e `LumiaHealthCheckTags` em `LumiaFoundation.AspNetCore.HealthChecks`. Remove `LegacyPackageMarker`."
  - `Web`: "Passa a depender de `Lumia.Foundation.AspNetCore` 0.33.0. Sem mudança de API pública."
- Publicar nesta ordem: `AspNetCore`, depois `Web`, no NuGet e na pasta local. **Não** marcar as versões novas como obsoletas.
- Conferir com um projeto descartável que referencia **apenas** o `Web` 0.33.0: `dotnet restore` traz o `AspNetCore` 0.33.0 e uma chamada de cada extensão (com `using LumiaFoundation.AspNetCore.HealthChecks;`) compila.

---

## Passo 9: Fechamento

- **Flashcard, spec 0006:** o Passo 0 da 0006 confirma as versões publicadas; a 0006 já está ajustada para consumir estas constantes e extensões.
- **ADR 0020:** registrar que a Presentation usa o `MapLumiaHealthChecks` do pacote compartilhado.
- **Pendência registrada (não implementada aqui):** spec futura para o `Api` delegar ao pacote compartilhado (D3), com sinalização de impacto no Vault.
- Marcar o **Status** desta spec como "implementada (data)".
- Commits em português, um por passo.

---

## 7. Validação ponta a ponta

1. `dotnet build` e `dotnet test` na solution da Foundation: verdes, sem avisos novos (inclusive **nenhum aviso de obsoleto** vindo do `AspNetCore`).
2. Os testes do `Api` continuam verdes **sem alteração** (prova de que o `Api` não mudou).
3. Num host mínimo que referencia **apenas** o `Web` 0.33.0: `curl -i /health/live` → `200`, corpo `Healthy`; `curl -i /health/ready` com uma verificação com tag que falha → `503`, corpo `Unhealthy`, sem nenhum outro texto.
4. `dotnet list package --include-transitive` do host mínimo mostra `Lumia.Foundation.AspNetCore` 0.33.0.
5. `dotnet list package --vulnerable --include-transitive` no `AspNetCore` e no `Web`: sem pacote vulnerável.
6. `git diff` da Foundation: **nenhuma** alteração em arquivos do `AspNetCore.Api` além do README (Passo 7).

## 8. Riscos e pontos de atenção

- **Duas implementações do mesmo contrato até a etapa seguinte.** Aceito (D3). Mitigações: teste de paridade e notas nos READMEs; a spec futura do `Api` fecha a duplicação.
- **Ambiguidade em host que importa os dois namespaces.** Documentada como caso não suportado. Se algum host precisar dos dois, **parar e perguntar**.
- **Reaproveitar um pacote antes obsoleto.** Quem tiver a 0.31.0 em cache continua vendo o aviso até atualizar; versões novas não têm. A política do pacote (só código usado por `Api` e `Web`) evita que ele vire depósito.
- **`Web` ganha uma dependência de pacote.** Todo host Web a recebe de forma transitiva. Para o Vault, que usa o `Web` na Presentation, isso significa um pacote a mais restaurado, sem uso e sem mudança de comportamento; sinalizar na nota de versão do `Web`.
- **Resposta mínima.** Qualquer ajuste futuro que acrescente detalhes à resposta precisa de ADR (a Presentation é publicada).

## 9. Fora de escopo

- Qualquer alteração no `AspNetCore.Api`, no `EFRepository` ou no Vault (inclusive a etapa de delegação do `Api`, spec futura).
- Verificações específicas (banco, API remota): cada host registra as suas. A verificação "API pronta" da Presentation fica no Flashcard (spec 0006).
- Rotas configuráveis, detalhes na resposta, formato JSON, interface de painel de saúde.
- Mover outros códigos (por exemplo `ErrorDetails` ou handlers) para o pacote compartilhado: cada um exige spec e análise de impacto próprias.
