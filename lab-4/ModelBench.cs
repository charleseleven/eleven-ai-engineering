using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.ML.Tokenizers;

/// <param name="TtftMs">Time To First Token: até o primeiro texto VISÍVEL da resposta.</param>
/// <param name="FirstChunkMs">Até o primeiro chunk de qualquer tipo (inclui o raciocínio do gpt-oss).</param>
/// <param name="UsageFromProvider">true = tokens vieram do UsageContent; false = contados pelo tokenizador.</param>
public sealed record BenchResult(
    int TtftMs, int TotalMs, long? InputTokens, long? OutputTokens, double TokensPerSec,
    int FirstChunkMs, long? ReasoningTokens, bool UsageFromProvider, string Text);

public static class ModelBench
{
    // Tokenizador do Lab 2 (o200k_base), usado só quando o provedor não envia UsageContent.
    // É exato para gpt-oss (o200k) e uma aproximação para llama3.2 (tokenizador próprio).
    private static readonly Tokenizer O200k = TiktokenTokenizer.CreateForEncoding("o200k_base");

    public static async Task<BenchResult> RunAsync(IChatClient chat, string prompt,
        ChatOptions? options = null, CancellationToken ct = default)
    {
        options ??= new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 400 };

        var sw = Stopwatch.StartNew();
        long ttft = -1, firstChunk = -1;
        long? inTok = null, outTok = null, reasoningTok = null;
        int chunks = 0;
        var text = new StringBuilder();

        await foreach (var update in chat.GetStreamingResponseAsync(prompt, options, ct))
        {
            if (firstChunk < 0 && update.Contents.Count > 0)
                firstChunk = sw.ElapsedMilliseconds;

            if (ttft < 0 && !string.IsNullOrEmpty(update.Text))
                ttft = sw.ElapsedMilliseconds;

            if (!string.IsNullOrEmpty(update.Text))
            {
                chunks++;
                text.Append(update.Text);
            }

            foreach (var usage in update.Contents.OfType<UsageContent>())
            {
                inTok = usage.Details.InputTokenCount;
                outTok = usage.Details.OutputTokenCount;
                reasoningTok = usage.Details.ReasoningTokenCount;   // gpt-oss: parte do outTok que é "pensamento"
            }
        }
        sw.Stop();

        long total = sw.ElapsedMilliseconds;
        if (ttft < 0) ttft = total;              // resposta vazia: o "primeiro token" nunca chegou
        if (firstChunk < 0) firstChunk = (int)ttft;

        // Nota (1) do enunciado: nem todo provedor manda UsageContent no streaming.
        bool fromProvider = outTok is not null;
        inTok ??= O200k.CountTokens(prompt);
        outTok ??= O200k.CountTokens(text.ToString());

        // Velocidade de GERAÇÃO. O enunciado usa (total - ttft), que está certo para modelos comuns.
        // Em modelos de raciocínio (gpt-oss), OutputTokenCount INCLUI os tokens de raciocínio, gerados
        // ANTES do primeiro texto visível: dividir por (total - ttft) inflaria o tok/s. Por isso a janela
        // começa no primeiro chunk de qualquer tipo. Em modelos comuns, firstChunk == ttft: dá o mesmo resultado.
        double genSeconds = Math.Max(0.001, (total - firstChunk) / 1000.0);
        double tps = (outTok ?? chunks) / genSeconds;   // fallback: chunks ≈ tokens

        return new BenchResult((int)ttft, (int)total, inTok, outTok, tps,
            (int)firstChunk, reasoningTok, fromProvider, text.ToString());
    }
}
