// Lab 4 — Model Bench (TTFT, tokens/s, custo) com SQL Server
//
// Para cada modelo: 1 chamada "cold-start" + N chamadas medidas (padrão 10), gravadas em dbo.LlmCalls.
// No fim, imprime o relatório (médias + p50/p95 de TTFT com PERCENTILE_CONT).
//
// Uso:
//   sqlcmd -S .\SQLEXPRESS -E -C -i schema.sql     (uma vez)
//   dotnet run                 → 10 runs por modelo
//   dotnet run -- 20           → 20 runs por modelo
//   dotnet run -- report       → só o relatório
//
// Conexão: SQL_CONNECTION (se existir) ou SQL Express local com autenticação do Windows.

using System.ClientModel;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;

Console.OutputEncoding = System.Text.Encoding.UTF8;

const string Prompt = "Explique em 5 frases o que é um embedding.";
const string Scenario = "explicacao-curta";
const string ColdStart = "cold-start";

var csb = new SqlConnectionStringBuilder(
    Environment.GetEnvironmentVariable("SQL_CONNECTION")
    ?? @"Server=.\SQLEXPRESS;Integrated Security=True;TrustServerCertificate=True");
if (string.IsNullOrEmpty(csb.InitialCatalog)) csb.InitialCatalog = "JornadaIA";
string connString = csb.ConnectionString;

bool soRelatorio = args.Contains("report");
int runs = args.Select(a => int.TryParse(a, out var n) ? n : 0).FirstOrDefault(n => n > 0, 10);

if (!soRelatorio)
{
    var ollamaUrl = new Uri(Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434");
    string? groqKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");

    // Opções iguais para todos (enunciado): Temperature 0.2, 400 tokens de saída.
    var padrao = new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 400 };

    // gpt-oss é modelo de raciocínio: pedimos esforço baixo (opção do provedor, igual ao Lab 3),
    // senão o raciocínio consome boa parte dos 400 tokens.
#pragma warning disable OPENAI001
    var groqOpcoes = padrao.Clone();
    groqOpcoes.RawRepresentationFactory = _ => new OpenAI.Chat.ChatCompletionOptions
    { ReasoningEffortLevel = OpenAI.Chat.ChatReasoningEffortLevel.Low };
#pragma warning restore OPENAI001

    var alvos = new List<(string Provider, string Model, Func<IChatClient> Criar, ChatOptions Opcoes)>
    {
        // Timeout de 10 min: em CPU, carregar o modelo (cold start) + 400 tokens passa dos 100 s padrão do HttpClient.
        ("Ollama", "llama3.2", () => new OllamaApiClient(
            new HttpClient { BaseAddress = ollamaUrl, Timeout = TimeSpan.FromMinutes(10) }, "llama3.2"), padrao),
    };
    if (groqKey is null)
        Console.WriteLine("GROQ_API_KEY não definida: rodando só o modelo local.");
    else
        foreach (var m in new[] { "openai/gpt-oss-20b", "openai/gpt-oss-120b" })
            alvos.Add(("Groq", m, () => new OpenAIClient(new ApiKeyCredential(groqKey),
                    new OpenAIClientOptions { Endpoint = new Uri("https://api.groq.com/openai/v1") })
                .GetChatClient(m).AsIChatClient(), groqOpcoes));

    await using var db = new SqlConnection(connString);

    foreach (var (provider, modelName, criar, opcoes) in alvos)
    {
        var model = await db.QuerySingleAsync<(int ModelId, decimal InP, decimal OutP)>(
            "SELECT ModelId, InputPricePer1M, OutputPricePer1M FROM dbo.ModelCatalog WHERE Provider = @provider AND ModelName = @modelName",
            new { provider, modelName });

        Console.WriteLine($"\n=== {provider} / {modelName} ===");
        using var chat = criar();

        // Nota (2): a 1ª chamada local carrega o modelo na memória. Descarregamos antes
        // (keep_alive = 0) para medir o cold start de verdade, e gravamos à parte.
        if (provider == "Ollama") await DescarregarOllama(ollamaUrl, modelName);

        for (int i = 0; i <= runs; i++)
        {
            string cenario = i == 0 ? ColdStart : Scenario;
            var r = await ModelBench.RunAsync(chat, Prompt, opcoes);
            decimal cost = ((r.InputTokens ?? 0) * model.InP + (r.OutputTokens ?? 0) * model.OutP) / 1_000_000m;

            await db.ExecuteAsync("""
                INSERT dbo.LlmCalls (ModelId, Scenario, InputTokens, OutputTokens, TtftMs, TotalMs, TokensPerSec, CostUsd)
                VALUES (@ModelId, @Scenario, @In, @Out, @Ttft, @Total, @Tps, @Cost)
                """,
                new { model.ModelId, Scenario = cenario, In = r.InputTokens, Out = r.OutputTokens,
                      Ttft = r.TtftMs, Total = r.TotalMs, Tps = Math.Round(r.TokensPerSec, 2), Cost = cost });

            Console.WriteLine(
                $"  {(i == 0 ? "cold" : $"#{i,2}"),4}  TTFT {r.TtftMs,6} ms  1º chunk {r.FirstChunkMs,6} ms  total {r.TotalMs,6} ms  " +
                $"in {r.InputTokens,4} out {r.OutputTokens,4}{(r.UsageFromProvider ? "" : "*")} (rac. {r.ReasoningTokens?.ToString() ?? "-",3})  {r.TokensPerSec,7:F1} tok/s  " +
                $"US$ {cost:F8}  chars {r.Text.Length}");

            // Groq free tier: ~30 req/min. Uma pausa curta evita 429 sem afetar a medição.
            if (provider == "Groq") await Task.Delay(2_100);
        }
    }
    Console.WriteLine("\n(* = tokens contados com o tokenizador o200k_base: o provedor não enviou UsageContent)");
}

await ImprimirRelatorio(connString);

static async Task DescarregarOllama(Uri url, string model)
{
    using var http = new HttpClient { BaseAddress = url };
    await http.PostAsync("/api/generate",
        new StringContent($$"""{"model":"{{model}}","keep_alive":0}""", System.Text.Encoding.UTF8, "application/json"));
    await Task.Delay(1_000);
}

static async Task ImprimirRelatorio(string connString)
{
    await using var db = new SqlConnection(connString);

    // Relatório do enunciado (médias), sem o cold start.
    var medias = await db.QueryAsync("""
        SELECT m.Provider, m.ModelName,
               COUNT(*) AS Runs,
               AVG(CAST(c.TtftMs AS FLOAT)) AS AvgTtftMs,
               AVG(c.TokensPerSec) AS AvgTps,
               SUM(c.CostUsd) AS TotalCostUsd
        FROM dbo.LlmCalls c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
        WHERE c.Scenario = @Scenario
        GROUP BY m.Provider, m.ModelName
        ORDER BY AvgTtftMs
        """, new { Scenario });

    Console.WriteLine("\n=== Relatório (médias, sem cold start) ===\n");
    Console.WriteLine("| Provider | Modelo | Runs | TTFT médio (ms) | tok/s médio | Custo total (US$) |");
    Console.WriteLine("|---|---|---:|---:|---:|---:|");
    foreach (var l in medias)
        Console.WriteLine($"| {l.Provider} | {l.ModelName} | {l.Runs} | {l.AvgTtftMs:F0} | {l.AvgTps:F1} | {l.TotalCostUsd:F6} |");

    // p50 / p95 com PERCENTILE_CONT (função de janela → DISTINCT).
    var pct = await db.QueryAsync("""
        SELECT DISTINCT m.Provider, m.ModelName,
               PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY c.TtftMs)  OVER (PARTITION BY c.ModelId) AS P50Ttft,
               PERCENTILE_CONT(0.95) WITHIN GROUP (ORDER BY c.TtftMs)  OVER (PARTITION BY c.ModelId) AS P95Ttft,
               PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY c.TotalMs) OVER (PARTITION BY c.ModelId) AS P50Total,
               PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY c.TokensPerSec) OVER (PARTITION BY c.ModelId) AS P50Tps
        FROM dbo.LlmCalls c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
        WHERE c.Scenario = @Scenario
        ORDER BY P50Ttft
        """, new { Scenario });

    Console.WriteLine("\n=== Percentis (PERCENTILE_CONT) ===\n");
    Console.WriteLine("| Provider | Modelo | TTFT p50 (ms) | TTFT p95 (ms) | Total p50 (ms) | tok/s p50 |");
    Console.WriteLine("|---|---|---:|---:|---:|---:|");
    foreach (var l in pct)
        Console.WriteLine($"| {l.Provider} | {l.ModelName} | {l.P50Ttft:F0} | {l.P95Ttft:F0} | {l.P50Total:F0} | {l.P50Tps:F1} |");

    // Cold start × p50 aquecido.
    var cold = await db.QueryAsync("""
        SELECT m.Provider, m.ModelName,
               AVG(CASE WHEN c.Scenario = @ColdStart THEN CAST(c.TtftMs AS FLOAT) END) AS ColdTtft,
               AVG(CASE WHEN c.Scenario = @ColdStart THEN CAST(c.TotalMs AS FLOAT) END) AS ColdTotal
        FROM dbo.LlmCalls c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
        GROUP BY m.Provider, m.ModelName
        """, new { ColdStart });

    Console.WriteLine("\n=== Cold start (1ª chamada, média entre execuções) ===\n");
    Console.WriteLine("| Provider | Modelo | TTFT cold (ms) | Total cold (ms) |");
    Console.WriteLine("|---|---|---:|---:|");
    foreach (var l in cold)
        Console.WriteLine($"| {l.Provider} | {l.ModelName} | {l.ColdTtft:F0} | {l.ColdTotal:F0} |");
}
