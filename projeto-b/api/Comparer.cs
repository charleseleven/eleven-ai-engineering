namespace CostCalculator.Api;

public static class Comparer
{
    /// <summary>RF03 + RF05: custo do cenário em cada modelo, do mais barato ao mais caro, com a latência medida.</summary>
    /// <param name="volume">Simulação de crescimento: multiplica as requisições do mês.</param>
    /// <param name="cachePct">Modo "e se": troca o % de cache do cenário. null = usa o do cenário.</param>
    public static Comparison Compare(Scenario s, IEnumerable<Model> models,
        IReadOnlyDictionary<int, Latency> latency, int volume = 1, decimal? cachePct = null)
    {
        decimal cache = cachePct ?? s.CachePct;
        long requests = (long)s.RequestsPerMonth * volume;

        decimal Cost(Model m, long n) => CostFormula.Monthly(n, s.AvgInputTokens, s.AvgOutputTokens, cache,
            m.InputPricePer1M, m.CachedInputPricePer1M, m.OutputPricePer1M);

        var rows = models
            .Select(m => new ComparisonRow(m.ModelId, m.Provider, m.ModelName, m.IsLocal,
                Cost(m, requests), Cost(m, 1),
                m.ContextWindow is int window ? (long)s.AvgInputTokens + s.AvgOutputTokens <= window : null,
                latency.GetValueOrDefault(m.ModelId)))
            .OrderBy(r => r.MonthlyCostUsd).ThenBy(r => r.Provider).ThenBy(r => r.ModelName)
            .ToList();

        return new Comparison(s, volume, cache, requests, rows);
    }
}
