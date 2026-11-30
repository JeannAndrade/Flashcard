# Flashcard

## Como rodar localmente

Defina as variáveis do PostgreSQL antes de iniciar o host:

```bash
export FLASHCARD_DB_HOST=localhost
export FLASHCARD_DB_PORT=5432
export FLASHCARD_DB_USER=flashcard
export FLASHCARD_DB_PASS=defina-localmente
export FLASHCARD_DB_NAME=flashcard
dotnet run --project Service
```

Com o `Service` em execução, inicie a Presentation em outro terminal:

```bash
export FlashcardApi__BaseAddress=http://localhost:5194
dotnet run --project Presentation
```

## Como rodar os testes

Execute `dotnet test`. Os testes de `Persistence.Test` exigem o Docker em execução e acessível para subir o PostgreSQL de teste.

## Estrutura dos projetos

| Projeto | Responsabilidade | Pode depender de |
| --- | --- | --- |
| `Domain` | Regras e tipos do domínio | Nenhum projeto interno |
| `Application` | Casos de uso e portas | `Domain` |
| `Persistence` | Banco e implementações de persistência | `Application`, `Domain` |
| `Service` | Host da API | `Application`, `Persistence` |
| `Presentation` | Host Blazor Web | Nenhum projeto interno |

Cada projeto de produção possui um projeto de teste correspondente. `Test.Suporte` é compartilhado pelos testes e nunca é referenciado por produção; `Presentation.Test` referencia somente `Presentation`.

Consulte o [índice dos ADRs](Docs/adr/README.md) para as decisões de arquitetura.
