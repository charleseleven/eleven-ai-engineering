#:property PublishAot=false
// Projeto A: todos os números financeiros do assessment saem daqui. Uso: dotnet run custos.cs
// Mude uma premissa, rode de novo e atualize as tabelas das seções 1 e 5 do documento.
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
Console.OutputEncoding = System.Text.Encoding.UTF8;

// Fórmula da seção 7.2 do módulo: N × (t_in·P_in + t_out·P_out) / 10⁶
static decimal Mensal(int n, int tin, int tout, decimal pin, decimal pout) => n * (tin * pin + tout * pout) / 1_000_000m;
if (Mensal(50_000, 1200, 300, 0.40m, 1.60m) != 48m || Mensal(50_000, 1200, 300, 3m, 15m) != 405m)
    throw new Exception("A fórmula não reproduz o exemplo da seção 7.2");

// ---------- Premissas ----------
const int Tickets = 30_000, TokIn = 1_200, TokOut = 100;   // folga sobre os ~540 a 820 medidos: tickets reais são mais longos
const decimal Cambio = 6.00m;                              // R$/US$, arredondado para cima
const decimal HoraAtendente = 30m, MinTriagem = 1.5m, MinCorrecao = 4m;
const decimal Operacao = 4_000m;                           // R$/mês: evals, monitoramento, infraestrutura
const int Atendentes = 45; const decimal CopilotUsd = 50m; // US$/atendente/mês (fontes de terceiros)
(string Fase, decimal Valor)[] investimento =
    [("POC (120 h)", 120 * 130m), ("Piloto (320 h)", 320 * 130m), ("Escala (120 h)", 120 * 130m), ("Jurídico/DPO", 5_200m)];

Console.WriteLine("== Custo de API por mês ==");
decimal api = 0;
foreach (var (m, pin, pout) in new[] { ("gpt-oss-120b", 0.33m, 0.71m), ("gpt-oss-20b", 0.17m, 0.36m) })
{
    decimal usd = Mensal(Tickets, TokIn, TokOut, pin, pout);
    Console.WriteLine($"{m,-13} US$ {usd,6:F2} = R$ {usd * Cambio,7:F2} | volume 3x: US$ {usd * 3:F2}");
    api = usd * Cambio;                                    // fica o último: 20b, o modelo escolhido
}

decimal total = investimento.Sum(i => i.Valor);
Console.WriteLine("\n== Investimento ==");
foreach (var (f, v) in investimento) Console.WriteLine($"{f,-16} R$ {v,9:N0}");
Console.WriteLine($"{"Total",-16} R$ {total,9:N0}");
Console.WriteLine($"\nTriagem manual hoje: {Tickets * MinTriagem / 60:N0} h/mês = R$ {Tickets * MinTriagem / 60 * HoraAtendente:N0}/mês");

Console.WriteLine("\n== Retorno por cenário ==");
foreach (var (nome, auto, erro) in new[] { ("Pessimista", 0.50m, 0.12m), ("Base", 0.70m, 0.08m), ("Otimista", 0.85m, 0.05m) })
{
    decimal horas = Tickets * auto * MinTriagem / 60, retrabalho = Tickets * auto * erro * MinCorrecao / 60;
    decimal bruto = (horas - retrabalho) * HoraAtendente, liquido = bruto - Operacao - api;
    Console.WriteLine($"{nome,-10} auto {auto:P0} erro {erro:P0} | {horas:N0} h - {retrabalho:N0} h = {horas - retrabalho:N0} h | " +
        $"bruto R$ {bruto:N0} | líquido R$ {liquido:N0}/mês | payback {total / liquido:F1} meses | 24 meses: R$ {liquido * 24 - total:N0}");
}
decimal porPonto = Tickets * (MinTriagem - 0.08m * MinCorrecao) / 60 * HoraAtendente;
Console.WriteLine($"\nAutomação mínima para pagar a operação (erro de 8%): {(Operacao + api) / porPonto:P0}");
Console.WriteLine($"Comprar (Copilot): US$ {Atendentes * CopilotUsd:N0} = R$ {Atendentes * CopilotUsd * Cambio:N0}/mês");
