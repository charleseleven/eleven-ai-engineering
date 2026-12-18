# Lab 5 — Nuxt: painel comparativo + CI mínimo

Leva o relatório do [Lab 4](../lab-4/) do terminal para o navegador: uma **API mínima em .NET** lê
`dbo.LlmCalls` e uma **página Nuxt + Tailwind** mostra TTFT, tokens/s e custo por modelo. Um **pipeline do
Azure** compila e roda os testes da fórmula de custo a cada push.

![Página /bench](docs/bench.png)

```text
SQL Server (JornadaIA)  ──Dapper──▶  Lab5.Api  ──GET /api/bench/summary──▶  Nuxt /bench (tabela + gráfico)
   dbo.LlmCalls (Lab 4)              :5080                                   :3000
```

## Como rodar

Pré-requisito: o banco `JornadaIA` com medições do Lab 4 (`lab-4/schema.sql` + `dotnet run` no lab-4).

```bash
# 1) API (http://localhost:5080)
cd lab-5
dotnet run --project api
curl http://localhost:5080/api/bench/summary

# 2) Web (http://localhost:3000/bench), em outro terminal
cd lab-5/web
npm install
npm run dev

# 3) Testes (o mesmo que o CI roda)
dotnet test Lab5.slnx -c Release
```

- **Conexão:** `ConnectionStrings:Jornada` em [api/appsettings.json](api/appsettings.json) (SQL Express local com
  autenticação do Windows). Se a variável `SQL_CONNECTION` existir, ela tem prioridade, igual ao Lab 4.
- **URL da API no Nuxt:** `runtimeConfig.public.apiBase` (padrão `http://localhost:5080`). Para trocar:
  `NUXT_PUBLIC_API_BASE=http://...`.
- **CORS:** a API libera só `Web:Origin` (`http://localhost:3000`) e só `GET`.

## Arquivos

| Arquivo | Conteúdo |
|---|---|
| [api/Program.cs](api/Program.cs) | API mínima: `SqlConnection` por requisição (DI), CORS, `GET /api/bench/summary`, `GET /health` |
| [api/BenchSummary.cs](api/BenchSummary.cs) | Record do enunciado + `Provider`, `Runs`, `P50TtftMs`, `P95TtftMs` |
| [api/CostCalculator.cs](api/CostCalculator.cs) | Fórmula da seção 7.2: `N × (t_in·P_in + t_out·P_out) / 10⁶` |
| [tests/CostTests.cs](tests/CostTests.cs) | Teste do enunciado (US$ 48 e US$ 405) + 3 casos extras |
| [web/app/pages/bench.vue](web/app/pages/bench.vue) | Página do enunciado com `useFetch`, estados de carregando, erro e vazio |
| [web/app/components/TtftChart.client.vue](web/app/components/TtftChart.client.vue) | Stretch: barras de TTFT p50 × p95 com `vue-echarts` |
| [../azure-pipelines.yml](../azure-pipelines.yml) | CI: build + testes .NET e build do Nuxt |

## O que foi feito (passo a passo)

1. **API mínima.** O endpoint do enunciado, com três mudanças que vieram do Lab 4:
   - **Filtra o cenário** (`?scenario=`, padrão `explicacao-curta`). Sem isso, a chamada *cold start* do llama3.2
     (12 s de TTFT) entraria na média.
   - **Devolve p50 e p95**, além da média. O Lab 4 mostrou que a média engana: 917 ms de média contra 316 ms de p50
     no gpt-oss-20b, por causa de uma única chamada lenta.
   - **Arredonda a média em vez de truncar.** `AVG` de `INT` no SQL Server devolve `INT` truncado (168 em vez de 169).

   `PERCENTILE_CONT` é função de janela, não agregada. Por isso o cálculo fica numa CTE e o `GROUP BY` pega o
   `MAX` do valor, que é igual em todas as linhas do modelo.

2. **Página Nuxt.** É o `bench.vue` do enunciado, com colunas extras (runs, p50, p95), números em pt-BR e um aviso
   quando não há medições. O `useFetch` roda no servidor na primeira carga (SSR) e no navegador nas navegações.

3. **Gráfico (stretch).** Barras agrupadas de TTFT p50 × p95. Usei as duas primeiras cores de uma paleta categórica
   validada para daltonismo, legenda, tooltip com o valor e a tabela logo abaixo, que dá os números exatos.

4. **CI.** [azure-pipelines.yml](../azure-pipelines.yml) na raiz: `UseDotNet@2` (10.x), `dotnet build`,
   `dotnet test --no-build` (com resultados publicados) e `npm ci && npm run build` do Nuxt. Rodei os mesmos
   comandos localmente: 0 avisos, 5/5 testes passando. **O pipeline ainda não rodou no Azure DevOps.**

## Resultado

O que a API devolve com as medições do Lab 4 (10 runs por modelo, sem cold start):

| Modelo | TTFT médio | TTFT p50 | TTFT p95 | tok/s | Custo médio / chamada |
|---|---:|---:|---:|---:|---:|
| llama3.2 (Ollama) | 169 ms | 149 ms | 245 ms | 7,8 | US$ 0 |
| gpt-oss-20b (Groq) | 917 ms | 316 ms | 3.681 ms | 834,2 | US$ 0,000055 |
| gpt-oss-120b (Groq) | 1.007 ms | 392 ms | 3.868 ms | 467,8 | US$ 0,000116 |

Os números batem com o relatório do Lab 4. No gráfico, a cauda (p95) dos modelos Groq fica muito maior que o p50.
No Lab 4 vimos que isso vem do rate limit do free tier, e não do modelo.

## Pegadinhas encontradas

### 1. O PDF usa a estrutura do Nuxt 3

O enunciado coloca a página em `web/pages/bench.vue`. No **Nuxt 4** (4.7), o código da aplicação fica em `app/`,
então o arquivo correto é `web/app/pages/bench.vue`. O **Tailwind v4** também mudou: não existe mais
`tailwind.config.js` nem o módulo `@nuxtjs/tailwindcss`. Basta o plugin `@tailwindcss/vite` no `nuxt.config.ts` e
`@import "tailwindcss";` no CSS.

### 2. O gráfico aparecia com altura zero

O `vue-echarts` 8 renderiza um custom element (`<x-vue-echarts>`) e injeta o CSS `x-vue-echarts { height: 100% }`
**fora de qualquer `@layer`**. O Tailwind v4 coloca as utilities dentro de `@layer utilities`, e pela regra de
cascata o CSS sem layer **sempre vence**, qualquer que seja a especificidade. O `class="h-72"` no componente era
ignorado, e o gráfico ficava com 0 px de altura sem nenhum erro no console. A correção foi dar a altura a um `div`
pai e deixar o gráfico ocupar 100% dele. Só descobri porque tirei um screenshot da página.

### 3. `border-b` preto no Tailwind v4

No v3, a cor padrão da borda era `gray-200`. No v4 ela passou a ser `currentColor`, e as linhas da tabela saíam
pretas. Resolvi com `border-slate-200` explícito.

### 4. Arredondamento "do banqueiro" no teste

Um teste extra (custo de 1M de chamadas do gpt-oss-20b) esperava `54.83` com `Assert.Equal(..., precision: 2)`.
O valor exato é `54,825`, e o xUnit arredonda com `MidpointRounding.ToEven` para `54,82`. Por isso o teste compara
o valor exato em `decimal`.

## Limitações

- **Avisos do `npm audit`.** Restam vulnerabilidades em `tar` e `minimatch`, que vêm de ferramentas de build do
  próprio Nuxt (`nitropack → @vercel/nft → @mapbox/node-pre-gyp`). Não há correção compatível sem `--force`.
  Elas afetam a extração de pacotes durante o build, não a página servida.
- **Sem testes da API nem da página.** Só a fórmula de custo é testada. Um teste de integração do endpoint
  precisaria de um SQL Server no CI (por exemplo, um container de serviço).
- **O gráfico só mostra TTFT.** Tokens/s (8 × 938) tem outra escala e ficaria num segundo gráfico. Não coloquei os
  dois no mesmo eixo de propósito.
- **Sem autenticação.** A API é só para uso local.
