namespace CostCalculator.Api;

/// <summary>
/// Custo mensal com cache (extensão da seção 7.2):
/// C = N × (t_in·(1−c)·P_in + t_in·c·P_cache + t_out·P_out) / 10⁶
/// </summary>
public static class CostFormula
{
    /// <param name="cachePct">% da entrada atendida por cache (0 a 100).</param>
    /// <param name="cachedPrice1M">null = sem desconto: a parte em cache paga o preço normal de entrada.</param>
    public static decimal Monthly(long requests, int tokensIn, int tokensOut, decimal cachePct,
        decimal inputPrice1M, decimal? cachedPrice1M, decimal outputPrice1M)
    {
        decimal c = cachePct / 100m;
        decimal input = tokensIn * (1 - c) * inputPrice1M + tokensIn * c * (cachedPrice1M ?? inputPrice1M);
        return requests * (input + tokensOut * outputPrice1M) / 1_000_000m;
    }
}
