# Lab 3 — Temperature Playground

A mesma pergunta, 5 vezes, com temperaturas diferentes, contando quantos **nomes distintos** o modelo sugere.
Depois, o mesmo experimento com `TopP = 0.5`. Por fim, o mesmo código rodando em outro provedor, trocando só
a criação do `IChatClient`.

## Como rodar

```bash
ollama pull llama3.2      # ~2 GB, roda em CPU
cd lab-3
dotnet run                # Ollama local (llama3.2)
dotnet run -- groq        # Groq (openai/gpt-oss-20b); requer GROQ_API_KEY
```

Pacotes: `Microsoft.Extensions.AI`, `OllamaSharp`, `Microsoft.Extensions.AI.OpenAI`.

## Enunciado

```csharp
IChatClient chat = new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2");

string pergunta = "Sugira um nome para uma startup brasileira de IA para contabilidade. Responda só o nome.";

foreach (float temp in new[] { 0f, 0.7f, 1.3f })
{
    Console.WriteLine($"\n=== Temperatura {temp} ===");
    for (int i = 0; i < 5; i++)
    {
        var resp = await chat.GetResponseAsync(pergunta,
            new ChatOptions { Temperature = temp, MaxOutputTokens = 20 });
        Console.WriteLine($"  {resp.Text.Trim()}");
    }
}
```

> **Antes de rodar, preveja:** quantos nomes distintos aparecem com T = 0? E com T = 1,3? Depois compare com o
> resultado. Repita com `TopP = 0.5f`.
>
> Para usar um modelo pago com o mesmo código, troque apenas a criação do cliente
> (pacote `Microsoft.Extensions.AI.OpenAI`). Esse é o valor da abstração `IChatClient`.

Solução em [Program.cs](Program.cs).

## Hipótese (pela teoria, antes de olhar o resultado)

| Configuração | Esperado | Por quê |
|---|---|---|
| T = 0 | **1** nome, repetido 5× | Decodificação gulosa: sempre o token mais provável |
| T = 0,7 | 3–4 | Distribuição suavizada, mas o topo ainda domina |
| T = 1,3 | **5** (todos diferentes) | Distribuição achatada: tokens raros ganham chance |
| + TopP = 0,5 | menos que sem TopP | Corta a cauda: só sorteia entre os tokens que somam 50% da probabilidade |

## Resultado — Ollama `llama3.2` (local)

Contagem de "distintos" ignora caixa, aspas, `*` e pontuação final (`"Contabili."` = `contabili`).

| Configuração | Distintos (de 5) | Nomes |
|---|---:|---|
| T = 0 | **1** | Contabili (×5) |
| T = 0,7 | 4 | "Contabilia"; Contabili (×2); Contablix; "ContaCognita" |
| T = 1,3 | **5** | Contabilda; Tecnocompt; Numérica; Smart Contabilidade; Contabeat |
| T = 0, TopP = 0,5 | **1** | Contabili (×5) |
| T = 0,7, TopP = 0,5 | 4 | Contabix; "ContaGen" (×2); Contabili; "Conta Inteligente" |
| T = 1,3, TopP = 0,5 | 5 | "ContaBotic"; Numérica; Contabili; Contabilia.ai; "ContaMente" |

Em outra execução, com o mesmo código, o resultado foi: T=0,7 → **5**, T=1,3 → **5**, T=0,7+TopP → **3** (Contabili ×3),
T=1,3+TopP → **4**. Com 5 amostras a contagem oscila de uma execução para outra, mas a tendência se repete.

## Resultado — Groq `openai/gpt-oss-20b` (mesmo código, outro provedor)

| Configuração | Distintos (de 5) | Nomes |
|---|---:|---|
| T = 0 | **1** | ContabilAI (×5) |
| T = 0,7 | 5 | ContabInteligente; ContaInteligente.ai; ContiGênio AI; ContabilAI; ContabilIA Brasil |
| T = 1,3 | **5** | ContaMindIA; ContabilAI ãção; ContaAI 360; ContaIA®; ContiAIVa |
| T = 0, TopP = 0,5 | **1** | ContabilAI (×5) |
| T = 0,7, TopP = 0,5 | 3 | ContAIbilidade; ContabilIA (×3); ContabilAI |
| T = 1,3, TopP = 0,5 | 5 | ContaMente AI; ContAIBalanço; ContábilIA®; ContaInteligente AI; ContabIA |

## Comparação com a hipótese

1. **T = 0 → 1 nome nos dois modelos, como previsto.** O resultado é determinístico na prática: `Contabili` ×5
   no llama3.2 e `ContabilAI` ×5 no gpt-oss. Cada modelo tem a sua resposta "mais provável".
2. **T = 1,3 → 5 nomes distintos, como previsto**, e com qualidade pior. Aparecem nomes estranhos ou quebrados
   (`Tecnocompt`, `Aplicologia Contabil.`, `ContabilAI ãção`, `ContaIA®`). Temperatura alta troca precisão
   por diversidade.
3. **T = 0,7 deu mais diversidade do que eu esperava (4–5).** Para uma tarefa criativa e curta como um nome,
   muitas continuações têm probabilidade parecida, então até uma temperatura moderada já varia bastante.
4. **TopP = 0,5 reduz a diversidade em T = 0,7** (3 em vez de 5 no Groq, e 3 numa das execuções do Ollama), porque
   as respostas voltam a se concentrar no favorito (`ContabilIA ×3`, `Contabili ×3`). **Em T = 1,3 o efeito é
   pequeno** (4–5), mas os nomes ficam mais "comportados": somem os quebrados como `ãção`. O TopP corta a cauda
   esquisita que a temperatura alta tinha liberado.
5. **Em T = 0 o TopP não muda nada**: com decodificação gulosa só existe um candidato.

**Regra prática:** `T = 0` (ou baixo) para extração, classificação, JSON e RAG, onde se quer reprodutibilidade.
`T ≈ 0,7` para texto criativo. Para ter variedade sem lixo, combine temperatura alta com `TopP` < 1. Ajuste um
dos dois de cada vez para saber qual efeito veio de qual parâmetro.

## Troca de provedor: o valor do `IChatClient`

Só a criação do cliente muda. O experimento inteiro (`Rodar`, `ChatOptions`, contagem) só conhece a abstração:

```csharp
IChatClient chat = provedor switch
{
    "ollama" => new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2"),
    "groq"   => new OpenAIClient(new ApiKeyCredential(groqKey),
                    new OpenAIClientOptions { Endpoint = new Uri("https://api.groq.com/openai/v1") })
                .GetChatClient("openai/gpt-oss-20b")
                .AsIChatClient(),
};
```

O Groq expõe um endpoint compatível com OpenAI, então o mesmo `Microsoft.Extensions.AI.OpenAI` do enunciado
serve. Para a OpenAI de verdade, basta tirar o `Endpoint` e trocar o modelo e a chave.

### Pegadinha encontrada: modelos de raciocínio e `MaxOutputTokens`

A abstração troca o provedor, mas **não esconde as diferenças de comportamento dos modelos**:

- O `gpt-oss` é um **modelo de raciocínio**: ele gera tokens de "pensamento" antes da resposta, e esses tokens
  contam no `MaxOutputTokens`. Com os 20 tokens do enunciado, **a resposta sai vazia**.
- Mesmo com 512 tokens, na primeira execução **4 das 30 respostas vieram vazias**: o raciocínio gastou todo o limite.
  O contador original ainda contava a string vazia como um "nome distinto". Corrigi para contar vazias à parte.
- A solução foi pedir **esforço de raciocínio baixo**, uma opção que só existe nesse provedor, passada pela
  porta de escape da abstração (`RawRepresentationFactory`), sem vazar para o resto do código:

```csharp
RawRepresentationFactory = _ => new OpenAI.Chat.ChatCompletionOptions
{
    ReasoningEffortLevel = OpenAI.Chat.ChatReasoningEffortLevel.Low   // API experimental (OPENAI001)
};
```

Lição: o `IChatClient` reduz o lock-in **de código**, mas trocar de modelo ainda exige rodar de novo os testes e evals,
porque limites de tokens, formato de saída e custo mudam de um modelo para outro.
