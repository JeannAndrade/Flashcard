# Service

Host HTTP da API do Flashcard. Nesta fase expõe apenas os health checks e a documentação OpenAPI em `Development`.

Antes de iniciar, defina as cinco variáveis de ambiente:

```bash
export FLASHCARD_DB_HOST=localhost
export FLASHCARD_DB_PORT=5432
export FLASHCARD_DB_USER=flashcard
export FLASHCARD_DB_PASS=defina-localmente
export FLASHCARD_DB_NAME=flashcard
dotnet run --project Service
```

Em `Development`, a versão atual do `DbConnectionHelper` imprime a connection string no console. Não use credenciais reais nesse ambiente e não copie essa saída para logs ou commits.

Os logs ficam em `logs/current.json` e o log interno do NLog em `logs/internal/internallog.txt`. As rotas são `/health/live` e `/health/ready`. O OpenAPI fica disponível somente em `Development`.

O host usa HTTP na rede interna, sem HTTPS, proxy encaminhado ou cabeçalhos de site. A API só deve ser alcançável pela rede interna do `docker compose`.

## Limite de taxa

O `Service` aplica o limite nativo do ASP.NET Core por instância:

| Chave | Padrão |
| --- | ---: |
| `LimiteDeTaxa:Api:Geral:Limite` | 120 |
| `LimiteDeTaxa:Api:Geral:JanelaSegundos` | 60 |
| `LimiteDeTaxa:Api:Upload:Limite` | 20 |
| `LimiteDeTaxa:Api:Upload:JanelaSegundos` | 600 |
| `LimiteDeTaxa:Api:TetoGlobal:Simultaneas` | 50 |

Requisições autenticadas são limitadas por `ownerId`; uploads usam a política própria `upload`. Requisições anônimas não entram nas cotas por dono, mas passam pelo teto global de requisições simultâneas. As rotas `/health/live` e `/health/ready` são isentas.

Quando rejeitada, a API responde `429` com `ErrorDetails` em português. Rejeições por janela incluem `Retry-After` em segundos; rejeições pelo teto global não incluem esse cabeçalho. Os valores iniciais serão calibrados posteriormente com teste de carga.

## Pode depender de / Não pode depender de

Pode depender de `Application` e `Persistence`. Não pode depender de `Presentation` ou projetos de teste.

## Como rodar os testes

`dotnet test Service.Test` — não exige Docker para os testes atuais.

## ADRs relacionados

[ADR 0002](../Docs/adr/0002-estrutura-da-solution-e-nomes-dos-projetos.md), [ADR 0008](../Docs/adr/0008-isolamento-multi-tenant.md), [ADR 0019](../Docs/adr/0019-estrategia-de-testes.md).
