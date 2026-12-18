using Lab5.Api;

namespace Lab5.Tests;

// Garante que a fórmula de custo (seção 7.2) não regrida. Valores do exemplo com preços fictícios.
public class CostTests
{
    [Theory]
    [InlineData(50_000, 1200, 300, 0.40, 1.60, 48.0)]    // Modelo A
    [InlineData(50_000, 1200, 300, 3.00, 15.00, 405.0)]  // Modelo B
    public void MonthlyCost_matches_formula(int req, int tin, int tout, double pin, double pout, double expected)
        => Assert.Equal((decimal)expected,
            CostCalculator.Monthly(req, tin, tout, (decimal)pin, (decimal)pout), 2);

    [Fact]
    public void Local_model_costs_zero()
        => Assert.Equal(0m, CostCalculator.Monthly(1_000_000, 83, 400, 0m, 0m));

    [Fact]
    public void Output_tokens_are_not_ignored()
        // Armadilha da Parte IV: ignorar a saída subestima o custo. Só saída: 50k × 300 × 1,60 / 1M = 24.
        => Assert.Equal(24m, CostCalculator.Monthly(50_000, 0, 300, 0.40m, 1.60m));

    [Fact]
    public void Lab4_gpt_oss_20b_one_million_calls()
        // Lab 4: ~83 in / ~162 out por chamada a US$ 0,075 / 0,30 → ~US$ 55 por 1M chamadas.
        => Assert.Equal(54.825m, CostCalculator.Monthly(1_000_000, 83, 162, 0.075m, 0.30m));
}
