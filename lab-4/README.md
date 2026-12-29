# Lab 4 — Model Bench (TTFT, tokens/s, custo) com SQL Server

Mede, com **streaming**, três números que decidem a escolha de um modelo em produção. Cada chamada é gravada
no SQL Server e o relatório sai em T-SQL:

| Métrica | O que é | Por que importa |
|---|---|---|
| **TTFT** (*Time To First Token*) | tempo até o 1º pedaço de texto visível | é o que o usuário sente como "demora para começar" |
| **tokens/s** | velocidade de geração depois que começou | define o tempo total de respostas longas |
| **custo** | `(in × preço_in + out × preço_out) / 1M` | multiplica por milhões de chamadas em produção |

Mesmo prompt para todos: *"Explique em 5 frases o que é um embedding."*, com `Temperature = 0.2` e
`MaxOutputTokens = 400`.

## Como rodar

```bash
cd lab-4
sqlcmd -S .\SQLEXPRESS -E -C -i schema.sql   # cria JornadaIA, tabelas, índice e o catálogo (idempotente)
dotnet run                                   # 1 cold start + 10 runs por modelo; imprime o relatório
dotnet run -- 20                             # 20 runs por modelo
dotnet run -- report                         # só o relatório
sqlcmd -S .\SQLEXPRESS -E -C -i relatorio.sql
```

- **Conexão:** usa `SQL_CONNECTION` se existir (ex.: o SQL Server 2025 em Docker do Lab 0); senão, o SQL Express
  local com autenticação do Windows. Este lab não usa `VECTOR`, então qualquer SQL Server 2012+ serve
  (`PERCENTILE_CONT` existe desde o 2012). **Rodei no SQL Server 2019 Express**, porque o Docker estava parado.
- **Groq:** requer `GROQ_API_KEY`. Sem ela, roda só o modelo local.
- **Pacotes:** `Microsoft.Extensions.AI`, `Microsoft.Extensions.AI.OpenAI`, `OllamaSharp`, `Dapper`,
  `Microsoft.Data.SqlClient`, `Microsoft.ML.Tokenizers` (+ `O200kBase`, o tokenizador do Lab 2).

## Arquivos

| Arquivo | Conteúdo |
|---|---|
| [schema.sql](schema.sql) | Schema do enunciado (`ModelCatalog`, `LlmCalls`, índice) + `MERGE` com os 3 modelos e preços |
| [ModelBench.cs](ModelBench.cs) | Medição com streaming (`BenchResult`, `RunAsync`) + fallback de tokens |
| [Program.cs](Program.cs) | Roda cold start + N runs por modelo, calcula custo, grava com Dapper, imprime relatório |
| [relatorio.sql](relatorio.sql) | Relatório do enunciado + p50/p95 com `PERCENTILE_CONT` + cold start |

## O que foi feito (passo a passo)

1. **Schema:** igual ao enunciado, com `IF ... IS NULL` para rodar várias vezes. O catálogo é preenchido com `MERGE`:

   | Provider | Modelo | US$/1M in | US$/1M out | Local |
   |---|---|---:|---:|:---:|
   | Ollama | `llama3.2` (3.2B, Q4_K_M) | 0 | 0 | ✔ |
   | Groq | `openai/gpt-oss-20b` | 0,17 | 0,36 | |
   | Groq | `openai/gpt-oss-120b` | 0,33 | 0,71 | |

   Preços do Groq conferidos em 29/12/2026 nas páginas do
   [20B](https://console.groq.com/docs/model/openai/gpt-oss-20b) e do
   [120B](https://console.groq.com/docs/model/openai/gpt-oss-120b). Eles mudam: confira antes de usar e rode o
   `schema.sql` de novo para atualizar o catálogo. O modelo local tem custo de API zero, mas o custo real é
   hardware e energia.

2. **Medição com streaming** ([ModelBench.cs](ModelBench.cs)): o código do enunciado, com quatro acréscimos:
   - **Fallback de tokens (nota 1):** se o provedor não mandar `UsageContent`, conto com o `o200k_base` do Lab 2.
     Na prática **os dois provedores enviaram usage no streaming**, então o fallback não foi acionado. A saída
     marca com `*` quando ele é usado.
   - **`FirstChunkMs`:** tempo até o 1º chunk de *qualquer* tipo, inclusive raciocínio, além do TTFT (1º texto visível).
   - **`ReasoningTokens`:** `UsageDetails.ReasoningTokenCount`, a parte dos tokens de saída que é "pensamento" do gpt-oss.
   - **Janela do tok/s:** veja a [pegadinha 2](#2-tokss-em-modelo-de-raciocínio-a-fórmula-do-enunciado-infla).

3. **Cold start (nota 2):** antes do llama3.2, o programa descarrega o modelo da memória (`POST /api/generate`
   com `keep_alive: 0`) para medir o carregamento de verdade. A 1ª chamada de **cada** modelo é gravada com
   `Scenario = 'cold-start'`, e as 10 seguintes com `Scenario = 'explicacao-curta'`. Os relatórios filtram por cenário.

4. **Persistência com Dapper:** `QuerySingleAsync` busca `ModelId` e preços no catálogo, o custo é calculado em
   `decimal`, e `ExecuteAsync` faz o `INSERT` parametrizado (como no enunciado).

5. **Relatório:** a consulta de médias do enunciado (com `CAST` para o `AVG` de `INT` não truncar) e os percentis:

   ```sql
   -- PERCENTILE_CONT é função de JANELA (OVER), não agregada: por isso DISTINCT em vez de GROUP BY.
   SELECT DISTINCT m.Provider, m.ModelName,
          PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY c.TtftMs) OVER (PARTITION BY c.ModelId) AS P50TtftMs,
          PERCENTILE_CONT(0.95) WITHIN GROUP (ORDER BY c.TtftMs) OVER (PARTITION BY c.ModelId) AS P95TtftMs
   FROM dbo.LlmCalls c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
   WHERE c.Scenario = N'explicacao-curta';
   ```

## Resultados (10 runs por modelo, cold start à parte)

Máquina: notebook, llama3.2 rodando **83% CPU / 17% GPU** (saída do `ollama ps`).

### Percentis

| Provider | Modelo | TTFT p50 | TTFT p95 | Total p50 | tok/s p50 | Custo / chamada ¹ |
|---|---|---:|---:|---:|---:|---:|
| Ollama | llama3.2 | **149 ms** | 245 ms | 19.779 ms | 8,0 | US$ 0 |
| Groq | gpt-oss-20b | 316 ms | 3.682 ms ⚠ | **490 ms** | **938** | US$ 0,000055 |
| Groq | gpt-oss-120b | 392 ms | 3.868 ms ⚠ | 708 ms | 468 | US$ 0,000116 |

⚠ p95 distorcido por rate limit. Veja a [pegadinha 1](#1-o-p95-do-groq-é-rate-limit-não-o-modelo).

### Relatório do enunciado (médias)

| Provider | Modelo | Runs | TTFT médio | tok/s médio | Custo total (10 runs) ¹ |
|---|---|---:|---:|---:|---:|
| Ollama | llama3.2 | 10 | 169 ms | 7,8 | US$ 0,000000 |
| Groq | gpt-oss-20b | 10 | 917 ms | 834 | US$ 0,000547 |
| Groq | gpt-oss-120b | 10 | 1.007 ms | 468 | US$ 0,001163 |

A **média** do TTFT do Groq (917 ms) é três vezes o p50 (316 ms) por causa de **uma** chamada lenta. Esse é o
motivo de o enunciado pedir percentis: média esconde cauda.

### Custo aos preços atuais

¹ Os custos das duas tabelas acima são os gravados em `LlmCalls` na medição de 17/12/2026, com o catálogo anterior
(20B: 0,075 / 0,30; 120B: 0,15 / 0,60). O custo é calculado no `INSERT`, então atualizar o catálogo só afeta chamadas
novas. Os mesmos tokens aos preços de 29/12/2026:

| Modelo | Tokens in / out (10 runs) | Custo gravado | Custo atual | Por chamada | Variação |
|---|---:|---:|---:|---:|---:|
| gpt-oss-20b | 830 / 1.615 | US$ 0,000547 | US$ 0,000723 | US$ 0,000072 | +32% |
| gpt-oss-120b | 830 / 1.731 | US$ 0,001163 | US$ 0,001503 | US$ 0,000150 | +29% |

### Cold start

| Modelo | TTFT cold | Total cold | TTFT aquecido (p50) |
|---|---:|---:|---:|
| llama3.2 (Ollama) | **12.003 ms** | 30.795 ms | 149 ms (**80× menor**) |
| gpt-oss-20b (Groq) | 1.115 ms | 1.389 ms | 316 ms |
| gpt-oss-120b (Groq) | 731 ms | 1.061 ms | 392 ms |

No local, o cold start é **carregar 2 GB de pesos do disco para a RAM/VRAM**. No Groq, é só abrir a conexão
(DNS + TLS + HTTP/2): o modelo já está carregado no servidor.

### Comparação com `ollama run --verbose`

```text
ollama run llama3.2 --verbose "Explique em 5 frases o que é um embedding."
```

| Execução | eval count | eval duration | **eval rate** |
|---|---:|---:|---:|
| 1 | 187 | 22,31 s | 8,38 tok/s |
| 2 | 64 | 8,01 s | 7,99 tok/s |
| 3 | 143 | 17,88 s | 8,00 tok/s |
| **Bench C# (p50)** | | | **8,00 tok/s** |

**Batem.** O `eval rate` é `eval_count / eval_duration`, medido **dentro** do servidor e só durante a geração.
O bench mede do lado do cliente, de `(total − 1º chunk)`, então inclui o HTTP e a desserialização de cada chunk.
Mesmo assim a diferença ficou abaixo de 3% (média 7,8 × eval rate 8,0–8,4). Na geração local o gargalo é a CPU,
e o overhead de rede no localhost é desprezível.

Detalhe do `--verbose`: `prompt eval count: 38` com `prompt eval cached: 37`. O Ollama reaproveita o KV cache
do prefixo, por isso o TTFT local aquecido é tão baixo (~150 ms).

## Análise

1. **TTFT: o local ganha, aquecido.** 149 ms contra 316–392 ms. Sem rede e com prompt curto e em cache, o
   primeiro token sai quase na hora. Mas isso só vale **aquecido**: frio são 12 s.
2. **Throughput: o Groq ganha por duas ordens de grandeza.** 938 tok/s (20B) contra 8 tok/s (3B local): **~117×**.
   Por isso a resposta inteira leva **0,5 s no Groq e 20 s local**, mesmo com o local começando antes. Para o
   usuário, o tempo total pesa mais que o TTFT em respostas acima de umas poucas frases.
3. **Modelo maior, mais lento e mais caro:** o 120B gera na metade da velocidade do 20B (468 × 938 tok/s) e custa
   quase o dobro por token. As respostas tiveram tamanho parecido (~750 caracteres). A qualidade não foi avaliada aqui (isso
   é assunto de evals), mas para uma explicação curta o 20B parece suficiente.
4. **Custo é irrisório por chamada e relevante em escala.** Com esse prompt, 1 milhão de chamadas custaria
   **~US$ 72 (20B)** ou **~US$ 150 (120B)** aos preços atuais. O local tem custo de API zero, mas, com 8 tok/s, 1 milhão de chamadas
   levaria ~230 dias de máquina dedicada.
5. **O que eu escolheria:** gpt-oss-20b no Groq para respostas ao usuário (rápido e barato), llama3.2 local para
   dados sensíveis, offline ou testes sem custo, e o 120B só onde um eval mostrar ganho de qualidade que pague o 2×.

## Pegadinhas encontradas

### 1. O p95 do Groq é rate limit, não o modelo

Nos dois modelos Groq, **exatamente a 11ª chamada** (a #10, depois do cold start) teve TTFT de ~6,4 s, contra ~300 ms
nas outras. Os cabeçalhos da API mostram o motivo:

```text
x-ratelimit-limit-tokens: 8000        ← tokens por minuto, por modelo (free tier)
x-ratelimit-limit-requests: 100
```

Cada chamada pede 83 tokens de entrada + até 400 de saída. Com 11 chamadas em ~30 s, a explicação mais provável é o
limite por minuto: o SDK da OpenAI recebe **429** e **repete sozinho** depois do `retry-after`, e essa espera entra
no TTFT medido. Não registrei os 429, então isso é inferência a partir dos cabeçalhos e do padrão (mesma chamada,
nos dois modelos, ~6 s a mais). O código não
falhou, mas a métrica ficou contaminada.

**Lição:** num benchmark de API, um p95 alto pode ser **limite da sua conta**, não latência do modelo. Em produção é
o mesmo efeito: sob carga, o p95 que o usuário vê inclui a fila do rate limit. Para medir só o modelo: espaçar mais as
chamadas, usar um tier pago, ou registrar os 429 (por exemplo, com um `HttpClient` próprio e um handler que conte os retries).

### 2. tok/s em modelo de raciocínio: a fórmula do enunciado infla

O gpt-oss "pensa" antes de responder, e o `OutputTokenCount` **inclui** esses tokens de raciocínio
(`ReasoningTokenCount` = 8 no 20B e 10 no 120B, com `ReasoningEffortLevel.Low`). Eles são gerados **antes** do 1º
texto visível. A fórmula do enunciado, `outTok / (total − ttft)`, divide tokens gerados antes do TTFT por uma janela
que começa no TTFT, e o tok/s sai inflado. No teste inicial, a 20B apareceu com 1.061 tok/s.

Correção: a janela começa no **1º chunk de qualquer tipo** (`total − FirstChunkMs`). Para o llama3.2, que não raciocina,
`FirstChunkMs == TtftMs` e o resultado é idêntico ao do enunciado.

Com esforço de raciocínio **padrão**, o gpt-oss gastaria parte dos 400 tokens pensando e o TTFT subiria. Por isso usei
`ReasoningEffortLevel.Low` via `RawRepresentationFactory`, a mesma porta de escape do Lab 3.

### 3. Cold start local passa do timeout padrão do `HttpClient`

A 1ª execução **quebrou** com `TaskCanceledException: HttpClient.Timeout of 100 seconds elapsing`. Carregar o modelo e
gerar 400 tokens em CPU passou de 100 s. Solução: passar ao `OllamaApiClient` um `HttpClient` com `Timeout` de 10 min.
Na execução final, o cold start foi de 12 s de TTFT. Observação: quando o cliente desiste por timeout, o Ollama continua
gerando a resposta abandonada e ocupa a CPU das chamadas seguintes.

### 4. Pacote vulnerável transitivo

`Microsoft.Data.SqlClient 8.0.0` trazia `Microsoft.Bcl.Cryptography 10.0.15`, com vulnerabilidade alta
([GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)). Corrigi fixando `11.0.1` direto no `.csproj`.

## Limitações

- **10 amostras** dão um p95 instável: ele é interpolado entre a 9ª e a 10ª amostra ordenadas. Para um p95 confiável,
  use 100+ runs (respeitando o rate limit).
- **Uma máquina, um prompt, um horário.** A latência do Groq varia com a carga do serviço, e a do local com o que mais
  está rodando no notebook.
- Os tokens do llama3.2 vêm do próprio Ollama (tokenizador do Llama). Comparar contagens entre famílias de modelos é
  aproximado (Lab 2).
- Os dados se acumulam em `LlmCalls`. Para medir do zero: `DELETE dbo.LlmCalls`.
