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
