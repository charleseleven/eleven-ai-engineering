namespace Lab5.Api;

/// <summary>Fórmula de custo da seção 7.2: N × (t_in·P_in + t_out·P_out) / 10⁶.</summary>
public static class CostCalculator
{
    public static decimal Monthly(int requests, int tokensIn, int tokensOut, decimal priceIn1M, decimal priceOut1M)
        => requests * (tokensIn * priceIn1M + tokensOut * priceOut1M) / 1_000_000m;
}
