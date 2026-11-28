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

O host usa HTTP na rede interna, sem HTTPS, proxy encaminhado ou cabeçalhos de site. Autenticação e limite de taxa entram em fases posteriores.
