using System.ComponentModel.DataAnnotations;

namespace CostCalculator.Api;

// Leitura: a ordem e os tipos batem com o SELECT, porque o Dapper usa o construtor do record.
public sealed record Model(int ModelId, string Provider, string ModelName, decimal InputPricePer1M,
    decimal? CachedInputPricePer1M, decimal OutputPricePer1M, int? ContextWindow, bool IsLocal);

public sealed record Scenario(int ScenarioId, string Name, int RequestsPerMonth,
    int AvgInputTokens, int AvgOutputTokens, decimal CachePct);

// Escrita: validada pelo AddValidation() antes de chegar ao endpoint (400 com o erro de cada campo).
// Preços e % são nullable + [Required]: sem isso, um campo esquecido viraria 0, ou seja, "de graça".
public sealed record NewModel(
    [Required, StringLength(50)] string Provider,
    [Required, StringLength(100)] string ModelName,
    [Required, Price] decimal? InputPricePer1M,
    [Price] decimal? CachedInputPricePer1M,
    [Required, Price] decimal? OutputPricePer1M,
    [Range(1, int.MaxValue)] int? ContextWindow,
    bool IsLocal);

public sealed record NewScenario(
    [Required, StringLength(100)] string Name,
    [Required, Range(1, 1_000_000_000)] int? RequestsPerMonth,
    [Required, Range(0, 10_000_000)] int? AvgInputTokens,
    [Required, Range(0, 10_000_000)] int? AvgOutputTokens,
    [Range(0d, 100d)] decimal CachePct);

public sealed record EstimateRequest([Required, StringLength(200_000)] string Text);

public sealed record EstimateResponse(int Tokens, int Words, int Characters, string Encoding);

/// <param name="AvgTtftMs">Média do tempo até o 1º token, sem cold start.</param>
/// <param name="P50TtftMs">Mediana: a média sobe muito com uma única chamada lenta (Lab 4).</param>
public sealed record Latency(int Runs, int AvgTtftMs, int P50TtftMs, int AvgTotalMs);

/// <param name="FitsContext">false = entrada + saída não cabem na janela. null = janela não cadastrada.</param>
/// <param name="Latency">null = modelo sem medição no Lab 4.</param>
public sealed record ComparisonRow(int ModelId, string Provider, string ModelName, bool IsLocal,
    decimal MonthlyCostUsd, decimal CostPerRequestUsd, bool? FitsContext, Latency? Latency);

public sealed record Comparison(Scenario Scenario, int Volume, decimal CachePct, long RequestsPerMonth,
    IReadOnlyList<ComparisonRow> Rows);

/// <summary>Preço que cabe em DECIMAL(10,4). Mais de 4 casas seria arredondado em silêncio pelo SQL Server.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class PriceAttribute : ValidationAttribute
{
    public PriceAttribute() : base("{0} deve estar entre 0 e 999999,9999, com até 4 casas decimais.") { }

    public override bool IsValid(object? value) =>
        value is null || value is decimal d && d is >= 0 and <= 999_999.9999m && decimal.Round(d, 4) == d;
}
