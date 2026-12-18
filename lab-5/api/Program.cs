// Lab 5 — API mínima que expõe o relatório do Model Bench (dados do Lab 4 em dbo.LlmCalls).
//
//   dotnet run --project api          → http://localhost:5080/api/bench/summary
//
// Conexão: ConnectionStrings:Jornada (appsettings.json) ou a variável SQL_CONNECTION (mesma do Lab 4).

using Dapper;
using Lab5.Api;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var csb = new SqlConnectionStringBuilder(
    builder.Configuration["SQL_CONNECTION"]
    ?? builder.Configuration.GetConnectionString("Jornada")
    ?? throw new InvalidOperationException("Defina ConnectionStrings:Jornada ou SQL_CONNECTION."));
if (string.IsNullOrEmpty(csb.InitialCatalog)) csb.InitialCatalog = "JornadaIA";
string connString = csb.ConnectionString;

// Do enunciado: uma SqlConnection por requisição (o DI a descarta no fim do escopo).
builder.Services.AddScoped(_ => new SqlConnection(connString));

// O Nuxt chama a API pelo navegador na navegação client-side: precisa de CORS.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration["Web:Origin"] ?? "http://localhost:3000")
    .AllowAnyHeader()
    .WithMethods("GET")));

var app = builder.Build();
app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Cenário padrão = o medido no Lab 4. O cold start fica de fora (ele é gravado com Scenario = 'cold-start').
app.MapGet("/api/bench/summary", async (SqlConnection db, string? scenario) =>
    await db.QueryAsync<BenchSummary>("""
        WITH c AS (
            SELECT ModelId, TtftMs, TokensPerSec, CostUsd,
                   PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY TtftMs) OVER (PARTITION BY ModelId) AS P50,
                   PERCENTILE_CONT(0.95) WITHIN GROUP (ORDER BY TtftMs) OVER (PARTITION BY ModelId) AS P95
            FROM dbo.LlmCalls
            WHERE Scenario = @scenario
        )
        SELECT m.Provider, m.ModelName,
               COUNT(*)                     AS Runs,
               CAST(ROUND(AVG(CAST(c.TtftMs AS FLOAT)), 0) AS INT) AS AvgTtftMs, -- AVG de INT trunca
               MAX(c.P50)                   AS P50TtftMs,
               MAX(c.P95)                   AS P95TtftMs,
               ISNULL(AVG(c.TokensPerSec), 0) AS AvgTps,
               ISNULL(AVG(c.CostUsd), 0)      AS AvgCostUsd
        FROM c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
        GROUP BY m.Provider, m.ModelName
        ORDER BY P50TtftMs
        """, new { scenario = scenario ?? "explicacao-curta" }));

app.Run();
