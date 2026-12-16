# Jornada Engenharia de IA

## Lab 0 — Ambiente (adaptado: Groq + Ollama só para embeddings)

| Função      | Provedor              | Modelo                     | Pacote .NET                       |
|-------------|-----------------------|----------------------------|-----------------------------------|
| Chat        | Groq (gratuito)       | `openai/gpt-oss-120b`      | `Microsoft.Extensions.AI.OpenAI`  |
| Embeddings  | Ollama (local)        | `bge-m3`                   | `OllamaSharp`                     |
| Banco       | SQL Server 2025 (Docker) | —                       | `Microsoft.Data.SqlClient` + `Dapper` |

Decisão registrada em [docs/adr/0001-escolha-de-modelo.md](m01-fundamentos/docs/adr/0001-escolha-de-modelo.md).

### 1. Chave do Groq

Crie em https://console.groq.com/keys e grave como variável de ambiente do usuário (PowerShell):

```powershell
[Environment]::SetEnvironmentVariable("GROQ_API_KEY", "gsk_...", "User")
# reabra o terminal/VS Code depois
```

### 2. SQL Server 2025

```powershell
cd m01-fundamentos
docker compose up -d sql2025
```

Equivalente ao comando do curso (no PowerShell a quebra de linha é com crase, não `\`):

```powershell
docker run -d --name sql2025 -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=SuaSenhaForte!2026" `
  -p 1433:1433 mcr.microsoft.com/mssql/server:2025-latest
```

### 3. Ollama (apenas embeddings)

Opção A — app nativo (recomendado em CPU): instale em https://ollama.com/download e:

```powershell
ollama pull bge-m3
```

Opção B — Docker:

```powershell
docker compose --profile ollama up -d ollama
docker exec ollama ollama pull bge-m3
```

`ollama pull llama3.2` não é necessário: o chat roda no Groq.
O `ollama run llama3.2 --verbose` (eval rate) é substituído pela medição de tokens/s
que o `M01.Labs` imprime a partir do `Usage` da resposta do Groq.

### 4. Rodar o smoke test

```powershell
cd m01-fundamentos/src/M01.Labs
dotnet run
```

Saída esperada: resposta do Groq com tokens e tokens/s, contagem de tokens local (o200k),
similaridade de cosseno entre embeddings e a versão do SQL Server.

### Pacotes do projeto (diferença em relação ao curso)

```powershell
dotnet new console -n M01.Labs -o src/M01.Labs -f net10.0
cd src/M01.Labs
dotnet add package Microsoft.Extensions.AI
dotnet add package Microsoft.Extensions.AI.OpenAI     # NOVO: cliente para o Groq (API compatível com OpenAI)
dotnet add package OllamaSharp                        # mantido: embeddings bge-m3
dotnet add package Microsoft.ML.Tokenizers
dotnet add package Microsoft.ML.Tokenizers.Data.O200kBase
dotnet add package System.Numerics.Tensors
dotnet add package Microsoft.Data.SqlClient
dotnet add package Dapper
dotnet add package Microsoft.Bcl.Cryptography         # NOVO: corrige vulnerabilidade transitiva do SqlClient
```

### Estrutura

```
jornada-engenharia-ia/
  m01-fundamentos/
    src/M01.Labs/                 # console app com os labs
    src/M01.CostCalculator.Api/   # (a criar)
    web/                          # Nuxt (a criar)
    db/001_schema.sql
    docs/adr/0001-escolha-de-modelo.md
    docker-compose.yml
    .env.example
  README.md
```
