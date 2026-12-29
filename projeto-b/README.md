# LLM Cost Calculator

[![projeto-b](https://github.com/charleseleven/eleven-ai-engineering/actions/workflows/projeto-b.yml/badge.svg)](https://github.com/charleseleven/eleven-ai-engineering/actions/workflows/projeto-b.yml)

**Problem:** teams guess what an AI feature will cost.
**Solution:** describe a use case once (requests per month, tokens in and out, share of cached input) and see its monthly cost on every registered model, cheapest first, next to latency that was actually measured.

![Comparison of one scenario across three models, with 40% of the input cached](docs/screenshot.png)

*The interface is in Portuguese. The screenshot shows 50,000 requests/month with a what-if of 40% cached input.*

## Features

- Register models (price per 1M input, cached input and output tokens, context window, local or hosted) and scenarios.
- Compare a scenario across all models, sorted by cost, with a warning when it does not fit the context window.
- Count the tokens of a sample text and use the result in a new scenario.
- What-if: traffic growth (×2, ×5) and a different cache share, with the savings per model.
- Export the comparison as CSV.

## Architecture

```text
Nuxt 4 + Tailwind (:3010)  ──HTTP──▶  .NET 10 minimal API (:5090)  ──Dapper──▶  SQL Server
                                      cost formula, o200k_base tokenizer         ModelCatalog   (Lab 4, plus cached price)
                                                                                 LlmCalls       (Lab 4, measured latency)
                                                                                 CostScenarios  (new)
```

| Method | Route | Description |
|---|---|---|
| GET, POST | `/api/models` | List or register models |
| GET, POST | `/api/scenarios` | List or register scenarios |
| GET | `/api/scenarios/{id}/compare` | Cost per model and measured latency. Optional: `volume=1..100`, `cache=0..100`, `format=csv` |
| POST | `/api/tokens/estimate` | Count the tokens of `{"text": "..."}` |

The cost formula, where *c* is the share of input tokens served from cache:

```text
C = N × (t_in·(1−c)·P_in + t_in·c·P_cache + t_out·P_out) / 10⁶
```

A model with no cached price gets no discount: cached tokens are charged at the normal input price.

## How to run

You need the .NET 10 SDK, Node 24 and SQL Server. The commands use a local SQL Server Express with Windows authentication. For another server, set `SQL_CONNECTION`.

```powershell
cd projeto-b

# 1. Database (safe to run again; it never overwrites your data)
sqlcmd -S .\SQLEXPRESS -E -C -Q "IF DB_ID('JornadaIA') IS NULL CREATE DATABASE JornadaIA"
sqlcmd -S .\SQLEXPRESS -E -C -b -d JornadaIA -i schema.sql

# 2. API: http://localhost:5090
dotnet run --project api

# 3. Web, in another terminal: http://localhost:3010
cd web
npm install
npm run dev
```

Latency appears after you run the [Lab 4 benchmark](../lab-4/). Without it, the table shows costs only.

## Tests

```powershell
dotnet test CostCalculator.slnx                                        # everything
dotnet test CostCalculator.slnx --filter "Category!=Integration"       # no SQL Server needed
```

- **Formula:** reproduces the course example (50,000 requests × 1,200/300 tokens = US$ 48 and US$ 405) and covers cached input.
- **Tokens:** two Portuguese texts match a reference split produced by OpenAI's `tiktoken`.
- **API:** every endpoint runs against a temporary database, which is dropped at the end. Your data is not touched. To use another server, set `TEST_SQL_CONNECTION`.

**Response time** on a laptop with SQL Server Express, 100 sequential calls per endpoint: median of 2 to 4 ms, maximum of 48 ms. The first comparison after startup took 160 to 210 ms (target: under 300 ms).

## Limitations

- **Prices are typed in, not synced.** The Groq prices were checked on 2026-12-29. Check the provider's page before you decide anything.
- **Latency comes from one short prompt** (about 83 tokens in, 160 out), 10 runs per model. Longer scenarios will be slower. The Groq averages include one call that was probably slowed by a rate limit, so the median is shown too.
- **Local models show US$ 0** because hardware, energy and operations are not modelled.
- **Token counts are exact only for `o200k_base` models**, such as gpt-oss. Chat formatting and hidden reasoning tokens are not counted, and reasoning is billed as output.
- **The cache share is an assumption.** The app does not check whether a provider would cache your prompt, and it does not model cache-write fees.
- **The CSV uses the Brazilian Excel format:** `;` as separator and a decimal comma.
- **No authentication, editing or deletion.** It is meant for local use.
