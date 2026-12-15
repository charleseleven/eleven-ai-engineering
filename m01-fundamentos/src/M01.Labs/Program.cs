// Lab 0 — Smoke test do ambiente
// Chat:       Groq (openai/gpt-oss-120b) via endpoint compatível com OpenAI
// Embeddings: Ollama local (bge-m3) — o Groq não oferece API de embeddings
// Banco:      SQL Server 2025 em Docker
using System.ClientModel;
using System.Diagnostics;
using System.Numerics.Tensors;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.AI;
using Microsoft.ML.Tokenizers;
using OllamaSharp;
using OpenAI;

const string GroqEndpoint = "https://api.groq.com/openai/v1";
const string EmbeddingModel = "bge-m3";
// Modelos disponíveis na conta: GET https://api.groq.com/openai/v1/models
var chatModel = Environment.GetEnvironmentVariable("GROQ_CHAT_MODEL") ?? "openai/gpt-oss-120b";

var groqKey = Environment.GetEnvironmentVariable("GROQ_API_KEY")
    ?? throw new InvalidOperationException("Defina a variável de ambiente GROQ_API_KEY.");
var ollamaUrl = Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434";
var sqlConn = Environment.GetEnvironmentVariable("SQL_CONNECTION")
    ?? "Server=localhost,1433;User Id=sa;Password=SuaSenhaForte!2026;TrustServerCertificate=True;Encrypt=True";

// 1) Chat via Groq ---------------------------------------------------------
Console.WriteLine($"== 1. Chat (Groq: {chatModel}) ==");
IChatClient chat = new OpenAIClient(
        new ApiKeyCredential(groqKey),
        new OpenAIClientOptions { Endpoint = new Uri(GroqEndpoint) })
    .GetChatClient(chatModel)
    .AsIChatClient();

var prompt = "Em uma frase, o que é um embedding?";
var sw = Stopwatch.StartNew();
var response = await chat.GetResponseAsync(prompt);
sw.Stop();

Console.WriteLine(response.Text);
var outTokens = response.Usage?.OutputTokenCount ?? 0;
Console.WriteLine($"tokens in/out: {response.Usage?.InputTokenCount}/{outTokens} | " +
                  $"latência: {sw.ElapsedMilliseconds} ms | ~{outTokens / sw.Elapsed.TotalSeconds:F1} tokens/s (inclui rede)");

// 2) Tokenização local ------------------------------------------------------
Console.WriteLine("\n== 2. Tokenizer (o200k_base) ==");
var tokenizer = TiktokenTokenizer.CreateForEncoding("o200k_base");
Console.WriteLine($"'{prompt}' => {tokenizer.CountTokens(prompt)} tokens (o200k). " +
                  "Compare com o InputTokenCount acima: o gpt-oss usa o200k_harmony + tokens do template de chat.");

// 3) Embeddings via Ollama --------------------------------------------------
Console.WriteLine("\n== 3. Embeddings (Ollama bge-m3) ==");
try
{
    IEmbeddingGenerator<string, Embedding<float>> embedder = new OllamaApiClient(new Uri(ollamaUrl), EmbeddingModel);
    var vecs = await embedder.GenerateAsync(["gato", "felino", "planilha financeira"]);
    var a = vecs[0].Vector.Span;
    var b = vecs[1].Vector.Span;
    var c = vecs[2].Vector.Span;
    Console.WriteLine($"dimensões: {vecs[0].Vector.Length}");
    Console.WriteLine($"cos(gato, felino)             = {TensorPrimitives.CosineSimilarity(a, b):F3}");
    Console.WriteLine($"cos(gato, planilha financeira) = {TensorPrimitives.CosineSimilarity(a, c):F3}");
}
catch (Exception ex)
{
    Console.WriteLine($"[falhou] Ollama em {ollamaUrl}: {ex.Message}");
}

// 4) SQL Server -------------------------------------------------------------
Console.WriteLine("\n== 4. SQL Server ==");
try
{
    await using var conn = new SqlConnection(sqlConn);
    var version = await conn.QuerySingleAsync<string>("SELECT @@VERSION");
    Console.WriteLine(version.Split('\n')[0]);
}
catch (Exception ex)
{
    Console.WriteLine($"[falhou] SQL Server: {ex.Message}");
}
