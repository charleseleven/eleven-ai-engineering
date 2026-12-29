using Dapper;
using Microsoft.Data.SqlClient;

namespace CostCalculator.Api;

/// <summary>Acesso ao SQL Server. Uma conexão por requisição, descartada pelo DI.</summary>
public sealed class Store(SqlConnection db)
{
    private const string ModelColumns =
        "ModelId, Provider, ModelName, InputPricePer1M, CachedInputPricePer1M, OutputPricePer1M, ContextWindow, IsLocal";
    private const string ScenarioColumns =
        "ScenarioId, Name, RequestsPerMonth, AvgInputTokens, AvgOutputTokens, CachePct";

    public Task<IEnumerable<Model>> ModelsAsync() =>
        db.QueryAsync<Model>($"SELECT {ModelColumns} FROM dbo.ModelCatalog ORDER BY Provider, ModelName");

    public Task<IEnumerable<Scenario>> ScenariosAsync() =>
        db.QueryAsync<Scenario>($"SELECT {ScenarioColumns} FROM dbo.CostScenarios ORDER BY ScenarioId");

    public Task<Scenario?> ScenarioAsync(int id) =>
        db.QuerySingleOrDefaultAsync<Scenario>(
            $"SELECT {ScenarioColumns} FROM dbo.CostScenarios WHERE ScenarioId = @id", new { id });

    /// <returns>null se já existe um modelo com o mesmo provedor e nome.</returns>
    public Task<Model?> AddModelAsync(NewModel m) => InsertAsync<Model>("""
        INSERT dbo.ModelCatalog (Provider, ModelName, InputPricePer1M, CachedInputPricePer1M, OutputPricePer1M, ContextWindow, IsLocal)
        OUTPUT inserted.ModelId, inserted.Provider, inserted.ModelName, inserted.InputPricePer1M,
               inserted.CachedInputPricePer1M, inserted.OutputPricePer1M, inserted.ContextWindow, inserted.IsLocal
        VALUES (@Provider, @ModelName, @InputPricePer1M, @CachedInputPricePer1M, @OutputPricePer1M, @ContextWindow, @IsLocal)
        """, m with { Provider = m.Provider.Trim(), ModelName = m.ModelName.Trim() });

    /// <returns>null se já existe um cenário com o mesmo nome.</returns>
    public Task<Scenario?> AddScenarioAsync(NewScenario s) => InsertAsync<Scenario>("""
        INSERT dbo.CostScenarios (Name, RequestsPerMonth, AvgInputTokens, AvgOutputTokens, CachePct)
        OUTPUT inserted.ScenarioId, inserted.Name, inserted.RequestsPerMonth, inserted.AvgInputTokens,
               inserted.AvgOutputTokens, inserted.CachePct
        VALUES (@Name, @RequestsPerMonth, @AvgInputTokens, @AvgOutputTokens, @CachePct)
        """, s with { Name = s.Name.Trim() });

    /// <summary>Latência por modelo, medida pelo Lab 4. O cold start fica de fora: distorceria a média.</summary>
    public async Task<Dictionary<int, Latency>> LatencyAsync()
    {
        var rows = await db.QueryAsync<(int ModelId, int Runs, int AvgTtft, int P50Ttft, int AvgTotal)>("""
            WITH c AS (
                SELECT ModelId, TtftMs, TotalMs,
                       PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY TtftMs) OVER (PARTITION BY ModelId) AS P50
                FROM dbo.LlmCalls
                WHERE Scenario <> N'cold-start'
            )
            SELECT ModelId, COUNT(*),
                   CAST(ROUND(AVG(CAST(TtftMs AS FLOAT)), 0) AS INT),   -- AVG de INT trunca
                   CAST(ROUND(MAX(P50), 0) AS INT),
                   CAST(ROUND(AVG(CAST(TotalMs AS FLOAT)), 0) AS INT)
            FROM c GROUP BY ModelId
            """);
        return rows.ToDictionary(r => r.ModelId, r => new Latency(r.Runs, r.AvgTtft, r.P50Ttft, r.AvgTotal));
    }

    private async Task<T?> InsertAsync<T>(string sql, object args) where T : class
    {
        try { return await db.QuerySingleAsync<T>(sql, args); }
        // 2627 = violação de UNIQUE. Tratar aqui evita a corrida de um SELECT antes do INSERT.
        catch (SqlException ex) when (ex.Number == 2627) { return null; }
    }
}
