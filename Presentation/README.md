# Presentation

Host Blazor Web App do Flashcard, com SSR estático por padrão e infraestrutura de interatividade Server preparada.

Para executar localmente, inicie primeiro o `Service` e depois defina `FlashcardApi__BaseAddress` apontando para ele:

```bash
FlashcardApi__BaseAddress=http://localhost:5194 dotnet run --project Presentation
```

O host usa HTTP, sem HTTPS, HSTS ou cabeçalhos encaminhados. Os logs ficam em `logs/current.json` e `logs/internal/internallog.txt`.

As rotas `/health/live` e `/health/ready` vêm do pacote compartilhado da Foundation. A readiness consulta o `/health/ready` da API, com limite de cinco segundos.

Esta fase contém somente a Home e as páginas globais de erro, não encontrado e status. Autenticação, limitador, ilhas e `ActivitySource` ficam para fases posteriores.

## Pode depender de / Não pode depender de

Pode depender somente de pacotes aprovados da Foundation e terceiros aprovados. Não pode depender de projetos internos, `EFRepository`, `Auth` ou projetos de teste.

## Como rodar os testes

`dotnet test Presentation.Test` — não exige Docker.

## ADRs relacionados

[ADR 0002](../Docs/adr/0002-estrutura-da-solution-e-nomes-dos-projetos.md), [ADR 0007](../Docs/adr/0007-front-blazor-web-app-com-ssr-e-ilhas-interativas.md), [ADR 0015](../Docs/adr/0015-renderizacao-e-sanitizacao-de-markdown.md).
