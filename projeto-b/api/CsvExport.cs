using System.Globalization;
using System.Text;

namespace CostCalculator.Api;

/// <summary>RF06. Formato do Excel em pt-BR: separador ";", vírgula decimal e BOM para os acentos.</summary>
public static class CsvExport
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static byte[] ToBytes(Comparison c)
    {
        var sb = new StringBuilder();
        Line(sb, "cenario", "requisicoes_mes", "tokens_entrada", "tokens_saida", "cache_pct", "provedor", "modelo", "local",
            "custo_mensal_usd", "custo_por_requisicao_usd", "cabe_no_contexto", "ttft_medio_ms", "ttft_p50_ms", "total_medio_ms", "medicoes");

        foreach (var r in c.Rows)
            Line(sb, c.Scenario.Name, c.RequestsPerMonth, c.Scenario.AvgInputTokens, c.Scenario.AvgOutputTokens, c.CachePct,
                r.Provider, r.ModelName, SimNao(r.IsLocal),
                r.MonthlyCostUsd.ToString("0.00####", PtBr), r.CostPerRequestUsd.ToString("0.00########", PtBr),
                SimNao(r.FitsContext), r.Latency?.AvgTtftMs, r.Latency?.P50TtftMs, r.Latency?.AvgTotalMs, r.Latency?.Runs);

        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    private static string? SimNao(bool? v) => v switch { true => "sim", false => "nao", null => null };

    private static void Line(StringBuilder sb, params object?[] fields) =>
        sb.AppendJoin(';', fields.Select(Field)).Append("\r\n");

    private static string Field(object? value)
    {
        string text = Convert.ToString(value, PtBr) ?? "";
        // Nomes vêm do usuário: uma célula que começa com estes caracteres seria executada como fórmula pelo Excel.
        if (value is string && text.Length > 0 && "=+-@\t\r".Contains(text[0])) text = "'" + text;
        return text.AsSpan().IndexOfAny(";\"\r\n") >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }
}
