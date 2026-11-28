# Persistence

Contém o `FlashcardDbContext` vazio e o registro da persistência PostgreSQL por meio do `Lumia.Foundation.EFRepository`.

As variáveis obrigatórias são `FLASHCARD_DB_HOST`, `FLASHCARD_DB_PORT`, `FLASHCARD_DB_USER`, `FLASHCARD_DB_PASS` e `FLASHCARD_DB_NAME`. O provedor e a montagem da connection string são fornecidos pela Foundation (`EFRepository` e `DbConnectionHelper`).

As entidades e migrations entram em fases posteriores.
