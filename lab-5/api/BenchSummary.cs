namespace Lab5.Api;

// Os 4 campos do enunciado (ModelName, AvgTtftMs, AvgTps, AvgCostUsd) + Provider, Runs e p50/p95 de TTFT:
// o Lab 4 mostrou que a média do TTFT esconde a cauda (média 917 ms × p50 316 ms no gpt-oss-20b).
// Ordem e tipos batem com as colunas do SELECT: o Dapper materializa o record pelo construtor.
public sealed record BenchSummary(
    string Provider,
    string ModelName,
    int Runs,
    int AvgTtftMs,
    double P50TtftMs,
    double P95TtftMs,
    decimal AvgTps,
    decimal AvgCostUsd);
