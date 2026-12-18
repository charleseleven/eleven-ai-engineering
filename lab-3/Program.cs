// Lab 3 — Temperature Playground
// Mesma pergunta, 5 vezes, com temperaturas diferentes (e depois com TopP = 0.5),
// contando quantos nomes DISTINTOS o modelo sugere.
//
// Uso:
//   dotnet run              → Ollama local (llama3.2)
//   dotnet run -- groq      → Groq (endpoint compatível com OpenAI), mesmo código de experimento

using System.ClientModel;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;

Console.OutputEncoding = System.Text.Encoding.UTF8;

string provedor = args.FirstOrDefault()?.ToLowerInvariant() ?? "ollama";

// A ÚNICA parte que muda entre provedores é a criação do IChatClient.
// Todo o resto do programa só conhece a abstração (mitigação de lock-in).
(IChatClient chat, string modelo) = provedor switch
{
    "ollama" => ((IChatClient)new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2"), "llama3.2"),

    "groq" => (new OpenAIClient(
                    new ApiKeyCredential(Environment.GetEnvironmentVariable("GROQ_API_KEY")
                        ?? throw new InvalidOperationException("Defina GROQ_API_KEY.")),
                    new OpenAIClientOptions { Endpoint = new Uri("https://api.groq.com/openai/v1") })
                .GetChatClient(Environment.GetEnvironmentVariable("GROQ_CHAT_MODEL") ?? "openai/gpt-oss-20b")
                .AsIChatClient(),
               Environment.GetEnvironmentVariable("GROQ_CHAT_MODEL") ?? "openai/gpt-oss-20b"),

    _ => throw new ArgumentException($"Provedor desconhecido: {provedor}. Use 'ollama' ou 'groq'.")
};

// Modelos de raciocínio (gpt-oss) gastam tokens "pensando" antes de responder:
// com 20 tokens de saída a resposta sai vazia. Por isso o limite é maior no Groq
// e pedimos esforço de raciocínio baixo (opção específica do provedor, via RawRepresentationFactory).
int maxTokens = provedor == "groq" ? 512 : 20;
#pragma warning disable OPENAI001 // ReasoningEffortLevel ainda é API experimental no SDK da OpenAI
Func<IChatClient, object?>? opcoesDoProvedor = provedor == "groq"
    ? _ => new OpenAI.Chat.ChatCompletionOptions { ReasoningEffortLevel = OpenAI.Chat.ChatReasoningEffortLevel.Low }
    : null;
#pragma warning restore OPENAI001

string pergunta = "Sugira um nome para uma startup brasileira de IA para contabilidade. Responda só o nome.";
float[] temperaturas = [0f, 0.7f, 1.3f];
const int Repeticoes = 5;

Console.WriteLine($"Provedor: {provedor} | Modelo: {modelo} | MaxOutputTokens: {maxTokens}");
Console.WriteLine($"Pergunta: {pergunta}");

var resumo = new List<(string Config, int Distintos, string Nomes)>();

// --- Experimento 1: só Temperature (como no enunciado) ---
foreach (float temp in temperaturas)
    resumo.Add(await Rodar($"T = {temp}", new ChatOptions { Temperature = temp, MaxOutputTokens = maxTokens, RawRepresentationFactory = opcoesDoProvedor }));

// --- Experimento 2: Temperature + TopP = 0.5 ---
foreach (float temp in temperaturas)
    resumo.Add(await Rodar($"T = {temp}, TopP = 0.5",
        new ChatOptions { Temperature = temp, TopP = 0.5f, MaxOutputTokens = maxTokens, RawRepresentationFactory = opcoesDoProvedor }));

Console.WriteLine("\n=== Resumo (markdown) ===\n");
Console.WriteLine("| Configuração | Nomes distintos (de 5) | Nomes |");
Console.WriteLine("|---|---:|---|");
foreach (var (config, distintos, nomes) in resumo)
    Console.WriteLine($"| {config} | {distintos} | {nomes} |");

async Task<(string, int, string)> Rodar(string titulo, ChatOptions opcoes)
{
    Console.WriteLine($"\n=== {titulo} ===");
    var respostas = new List<string>();
    for (int i = 0; i < Repeticoes; i++)
    {
        var resp = await chat.GetResponseAsync(pergunta, opcoes);
        string texto = resp.Text.Trim();
        respostas.Add(texto);
        Console.WriteLine($"  {(texto.Length > 0 ? texto : "(vazia)")}");
    }

    // "Mesmo nome" ignora caixa, aspas, asterisco e pontuação final: "**Contábil.IA**." == "contábil.ia".
    // Resposta vazia NÃO é um nome: fica fora da contagem de distintos e é reportada à parte.
    var validas = respostas.Where(r => Normalizar(r).Length > 0).ToList();
    int vazias = respostas.Count - validas.Count;
    int distintos = validas.Select(Normalizar).Distinct().Count();
    var exibidos = validas
        .GroupBy(Normalizar)
        .Select(g => g.Count() > 1 ? $"{g.First()} (×{g.Count()})" : g.First())
        .ToList();
    if (vazias > 0) exibidos.Add($"*(vazia ×{vazias})*");

    Console.WriteLine($"  → {distintos} distinto(s){(vazias > 0 ? $", {vazias} vazia(s)" : "")}");
    return (titulo, distintos, string.Join("; ", exibidos).Replace("|", "/"));
}

static string Normalizar(string s) =>
    Regex.Replace(s.Trim().Trim('"', '\'', '*', '.', '!', ' ', '“', '”'), @"\s+", " ").ToLowerInvariant();
