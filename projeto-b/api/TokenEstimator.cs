using Microsoft.ML.Tokenizers;

namespace CostCalculator.Api;

/// <summary>
/// RF04: conta tokens com o o200k_base, o tokenizador do Lab 2. É o vocabulário do gpt-oss e do gpt-4o;
/// para modelos com outro tokenizador (llama, por exemplo), o resultado é uma aproximação.
/// </summary>
public sealed class TokenEstimator
{
    public const string EncodingName = "o200k_base";
    private readonly Tokenizer _tokenizer = TiktokenTokenizer.CreateForEncoding(EncodingName);

    public EstimateResponse Estimate(string text) => new(
        _tokenizer.CountTokens(text),
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length,
        text.Length, EncodingName);
}
