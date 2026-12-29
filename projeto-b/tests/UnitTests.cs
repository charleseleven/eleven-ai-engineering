using System.Text;
using CostCalculator.Api;

namespace CostCalculator.Tests;

public class CostFormulaTests
{
    [Theory] // Critério de aceite: valores da seção 7.2 com os preços fictícios.
    [InlineData(0.40, 1.60, 48)]
    [InlineData(3.00, 15.00, 405)]
    public void Section_7_2_example(double pin, double pout, double expected) =>
        Assert.Equal((decimal)expected, CostFormula.Monthly(50_000, 1200, 300, 0, (decimal)pin, null, (decimal)pout));

    [Fact] // Conferido à mão: 50k × (1200×0,6×0,40 + 1200×0,4×0,10 + 300×1,60) / 10⁶ = 50k × 816 / 10⁶
    public void Cached_share_uses_cached_price() =>
        Assert.Equal(40.8m, CostFormula.Monthly(50_000, 1200, 300, 40, 0.40m, 0.10m, 1.60m));

    [Fact]
    public void Full_cache_charges_only_cached_input_and_output() =>
        Assert.Equal(30m, CostFormula.Monthly(50_000, 1200, 300, 100, 0.40m, 0.10m, 1.60m));

    [Fact]
    public void Without_cached_price_cache_gives_no_discount() =>
        Assert.Equal(48m, CostFormula.Monthly(50_000, 1200, 300, 40, 0.40m, null, 1.60m));

    [Fact] // Zero é preço válido (cache grátis), diferente de "não informado".
    public void Zero_cached_price_is_free_not_missing() =>
        Assert.Equal(38.4m, CostFormula.Monthly(50_000, 1200, 300, 40, 0.40m, 0m, 1.60m));

    [Fact] // Projeto A: triagem com gpt-oss-20b, US$ 7,20/mês.
    public void Matches_project_a() =>
        Assert.Equal(7.20m, CostFormula.Monthly(30_000, 1200, 100, 0, 0.17m, 0.09m, 0.36m));

    [Fact]
    public void Largest_allowed_input_does_not_overflow() =>
        Assert.True(CostFormula.Monthly(1_000_000_000L * 100, 10_000_000, 10_000_000, 50, 999_999.9999m, 999_999.9999m, 999_999.9999m) > 0);
}

public class ComparerTests
{
    internal static readonly Scenario Sample = new(1, "Atendimento", 50_000, 1200, 300, 0);
    internal static readonly Model[] Models =
    [
        new(1, "X", "caro", 3m, null, 15m, 1_000, false),
        new(2, "X", "barato", 0.40m, 0.10m, 1.60m, 128_000, false),
        new(3, "Local", "gratis", 0m, null, 0m, null, true),
    ];
    internal static readonly Dictionary<int, Latency> Measured = new() { [2] = new(10, 917, 316, 1_100) };

    [Fact]
    public void Sorts_from_cheapest_to_most_expensive() =>
        Assert.Equal(["gratis", "barato", "caro"], Comparer.Compare(Sample, Models, Measured).Rows.Select(r => r.ModelName));

    [Fact]
    public void Shows_latency_only_when_measured()
    {
        var rows = Comparer.Compare(Sample, Models, Measured).Rows.ToDictionary(r => r.ModelName);
        Assert.Equal(917, rows["barato"].Latency!.AvgTtftMs);
        Assert.Null(rows["caro"].Latency);
    }

    [Fact]
    public void Flags_scenario_that_does_not_fit_the_context_window()
    {
        var rows = Comparer.Compare(Sample, Models, Measured).Rows.ToDictionary(r => r.ModelName);
        Assert.False(rows["caro"].FitsContext);      // 1.500 tokens em janela de 1.000
        Assert.True(rows["barato"].FitsContext);
        Assert.Null(rows["gratis"].FitsContext);     // janela não cadastrada
    }

    [Fact]
    public void Volume_and_cache_override_the_scenario()
    {
        var c = Comparer.Compare(Sample, Models, Measured, volume: 5, cachePct: 40);
        Assert.Equal(250_000, c.RequestsPerMonth);
        Assert.Equal(204m, c.Rows.Single(r => r.ModelName == "barato").MonthlyCostUsd);   // 40,80 × 5
    }
}

public class CsvExportTests
{
    private static string[] Lines(Comparison c) =>
        Encoding.UTF8.GetString(CsvExport.ToBytes(c)).TrimStart('\uFEFF').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void Uses_excel_pt_br_format()
    {
        var c = Comparer.Compare(ComparerTests.Sample, ComparerTests.Models, ComparerTests.Measured, cachePct: 40);
        Assert.Equal(Encoding.UTF8.GetPreamble(), CsvExport.ToBytes(c)[..3]);
        var lines = Lines(c);
        Assert.Equal(4, lines.Length);
        Assert.Equal("Atendimento;50000;1200;300;40;X;barato;nao;40,80;0,000816;sim;917;316;1100;10", lines[2]);
        Assert.All(lines, l => Assert.Equal(15, l.Split(';').Length));
    }

    [Fact]
    public void Escapes_separators_and_neutralizes_formulas()
    {
        var c = Comparer.Compare(ComparerTests.Sample with { Name = "a;\"b\"" },
            [ComparerTests.Models[0] with { ModelName = "=HYPERLINK(1)" }], ComparerTests.Measured);
        var line = Lines(c)[1];
        Assert.StartsWith("\"a;\"\"b\"\"\";", line);
        Assert.Contains(";'=HYPERLINK(1);", line);
    }
}

public class TokenEstimatorTests
{
    // Contagem de referência: os pedaços que o tiktoken (biblioteca da OpenAI, independente da nossa) produz com o
    // o200k_base, listados um a um para poderem ser contados à mão.
    public static TheoryData<string, string[]> Texts => new()
    {
        { "Olá, meu pedido chegou com defeito e preciso trocar o produto. Podem me ajudar?",
          ["Olá", ",", " meu", " pedido", " chegou", " com", " defe", "ito", " e", " preciso", " trocar", " o", " produto", ".", " Pod", "em", " me", " ajudar", "?"] },
        { "A inteligência artificial não substitui o atendimento humano: ela prioriza os chamados mais urgentes.",
          ["A", " inteligência", " artificial", " não", " substit", "ui", " o", " atendimento", " humano", ":", " ela", " prior", "iza", " os", " chamados", " mais", " urg", "entes", "."] },
    };

    [Theory, MemberData(nameof(Texts))] // Critério de aceite: diferença menor que 1 token por palavra, em média.
    public void Portuguese_estimate_matches_manual_count(string text, string[] pieces)
    {
        Assert.Equal(text, string.Concat(pieces));   // a contagem manual cobre o texto inteiro
        var e = new TokenEstimator().Estimate(text);
        Assert.Equal(14, e.Words);
        Assert.True(Math.Abs(e.Tokens - pieces.Length) / (double)e.Words < 1);
        Assert.Equal(pieces.Length, e.Tokens);       // na prática, a contagem é idêntica
    }
}
