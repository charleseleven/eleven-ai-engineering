# Lab 2 — Token Lab

Quanto custa, em tokens, o mesmo conteúdo em **português × inglês**? Usa o tokenizer do `gpt-4o`
(vocabulário **o200k_base**) via `Microsoft.ML.Tokenizers`.

## Como rodar

```bash
cd lab-2
dotnet run
```

Pacotes: `Microsoft.ML.Tokenizers` e `Microsoft.ML.Tokenizers.Data.O200kBase` (3.0.0). Não precisa de rede nem de API key:
a contagem é local.

## Enunciado

```csharp
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o"); // vocabulário o200k

foreach (var (label, text) in new[] { ("PT", pt), ("EN", en) })
{
    var tokens = tokenizer.EncodeToTokens(text, out _);
    Console.WriteLine($"{label}: {tokens.Count} tokens | {text.Split(' ').Length} palavras");
    Console.WriteLine("    " + string.Join(" | ", tokens.Select(t => $"[{t.Value}]")));
}

// Estimativa de custo (preços fictícios: carregue os reais do SQL Server no projeto)
decimal precoEntradaPorMilhao = 0.40m;
int n = tokenizer.CountTokens(pt);
Console.WriteLine($"Custo de 1 milhão de mensagens como essa: US$ {n * precoEntradaPorMilhao:F2}");
```

> **Tarefas:** (1) compare PT × EN com 5 textos diferentes (conversa, jurídico, código C#, JSON, texto com emojis);
> (2) calcule a razão tokens/palavra de cada; (3) registre numa tabela no README.

Solução em [Program.cs](Program.cs).

## Exemplo do enunciado

| | Tokens | Palavras | Tokenização |
|---|---:|---:|---|
| PT | 16 | 13 | `A` `·implementação` `·da` `·solução` `·de` `·atendimento` **`·automat` `izado`** **`·redu` `ziu`** `·significativamente` `·o` `·tempo` `·de` `·resposta` `.` |
| EN | 12 | 11 | `The` `·implementation` `·of` `·the` `·automated` `·support` `·solution` `·significantly` `·reduced` `·response` `·time` `.` |

Custo de 1 milhão de mensagens (PT): 16 × US$ 0,40 = **US$ 6,40**. Em EN seriam **US$ 4,80**: 33% a mais só pelo idioma.

## Resultado das tarefas (o200k_base)

| Tipo | Tokens PT | Palavras PT | **Tokens/palavra PT** | Tokens EN | Palavras EN | **Tokens/palavra EN** | PT/EN (tokens) |
|---|---:|---:|---:|---:|---:|---:|---:|
| Conversa | 21 | 17 | **1,24** | 19 | 14 | **1,36** | 1,11x |
| Jurídico | 37 | 29 | **1,28** | 28 | 25 | **1,12** | 1,32x |
| Código C# | 71 | 36 | **1,97** | 60 | 33 | **1,82** | 1,18x |
| JSON | 57 | 16 | **3,56** | 53 | 16 | **3,31** | 1,08x |
| Emojis | 32 | 17 | **1,88** | 29 | 18 | **1,61** | 1,10x |
| **Total** | **218** | | | **189** | | | **1,15x** |

Custo de 1 milhão de mensagens (preço fictício de US$ 0,40 por 1M tokens de entrada):

| Tipo | PT (US$) | EN (US$) |
|---|---:|---:|
| Conversa | 8,40 | 7,60 |
| Jurídico | 14,80 | 11,20 |
| Código C# | 28,40 | 24,00 |
| JSON | 22,80 | 21,20 |
| Emojis | 12,80 | 11,60 |

> "Palavras" = trechos separados por espaço em branco (`Split` com `RemoveEmptyEntries`). O `Split(' ')` do
> enunciado conta errado em código, porque a indentação gera dezenas de "palavras" vazias.

## Conclusões

1. **Português custa mais tokens que inglês para dizer a mesma coisa: 15% no total, 32% no texto jurídico.**
   O vocabulário BPE foi treinado com predominância de inglês. Palavras comuns em PT viram um token só
   (`·atendimento`, `·significativamente`), mas termos menos frequentes ou conjugados são quebrados
   (`·automat|izado`, `·redu|ziu`, `Ad|orei`, `·Che|g|ou`). O jurídico é o pior caso: vocabulário formal e raro
   (`obriga-se`, `moratória`).
2. **Tokens/palavra não é constante.** Vai de ~1,1–1,4 em prosa a **~3,5 em JSON**: aspas, chaves, dois-pontos
   e números viram tokens próprios. Estimar custo por "número de palavras" erra feio em dados estruturados.
3. **Em código e JSON a diferença PT × EN é menor (8–18%)**, porque a sintaxe (`{`, `"`, `=>`, `decimal`) pesa
   igual nos dois idiomas. Só os identificadores e comentários mudam: `CalcularDesconto` × `CalculateDiscount`.
   Usar chaves JSON em inglês economiza pouco, mas economiza.
4. **Emojis são caros e irregulares.** Pelos IDs dos tokens: `😍`, `🚀`, `📦` e `🙌` custam **2 tokens cada**
   (bytes UTF-8 de 4 bytes quebrados pelo BPE), `✅` custa 1, e `⭐⭐⭐⭐⭐` vira 3 tokens (`·⭐` + `⭐⭐` + `⭐⭐`).
   O `Value` de um pedaço de emoji mostra o caractere inteiro, por isso o programa imprime `[texto#id]`.
5. **Na prática:** para estimar custo de um sistema em português, meça com o tokenizer do modelo real em
   amostras do seu domínio. Não use a regra de bolso "1 token ≈ 0,75 palavra", que vem do inglês. E lembre que
   cada modelo tem seu tokenizer: o200k (gpt-4o) ≠ cl100k (gpt-4) ≠ o do Llama ou do Claude.

## Próximo passo sugerido

Trocar o `precoEntradaPorMilhao` fixo pelos preços reais vindos de uma tabela no SQL Server 2025 do lab-0
(como sugere o comentário do enunciado).
