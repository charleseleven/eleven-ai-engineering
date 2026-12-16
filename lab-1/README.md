# Lab 1 — Similaridade de cosseno

| Parte | Pasta | O que faz |
|---|---|---|
| 1 | `./` (`Program.cs`, `lab1.sql`) | Cosseno manual × `TensorPrimitives` × `VECTOR_DISTANCE` no SQL Server 2025 com vetores de brinquedo |
| 2 | `./Parte2.Embeddings` | Embeddings reais em português com `bge-m3` (Ollama) + `Microsoft.Extensions.AI` |

## Como rodar a Parte 2

```bash
ollama pull bge-m3          # Ollama em http://localhost:11434
cd Parte2.Embeddings
dotnet run
```

## Parte 2 — Enunciado

Gerar embeddings reais em português com `bge-m3` e comparar a primeira frase (a consulta) com as demais:

```csharp
IEmbeddingGenerator<string, Embedding<float>> gen =
    new OllamaApiClient(new Uri("http://localhost:11434"), "bge-m3");

string[] frases =
[
    "Como faço para trocar a senha da minha conta?",
    "Esqueci minha senha e não consigo entrar",
    "Qual o prazo de entrega para o Nordeste?",
    "Receita de bolo de cenoura"
];

var embeddings = await gen.GenerateAsync(frases);
var consulta = embeddings[0].Vector.Span;

for (int i = 1; i < frases.Length; i++)
{
    float sim = TensorPrimitives.CosineSimilarity(consulta, embeddings[i].Vector.Span);
    Console.WriteLine($"{sim:F3}  (dist {1 - sim:F3})  {frases[i]}");
}
```

> **Tarefa:** ordene os resultados por similaridade decrescente e depois, de propósito, por distância
> decrescente. Registre no README o que acontece: este é o bug que você agora sabe evitar.

Solução completa em [Parte2.Embeddings/Program.cs](Parte2.Embeddings/Program.cs).

## Parte 2 — Resultado (bge-m3, 1024 dimensões)

Consulta: **"Como faço para trocar a senha da minha conta?"**

### Ordenado por similaridade decrescente (correto)

| sim | dist | frase |
|---|---|---|
| 0,772 | 0,228 | Esqueci minha senha e não consigo entrar |
| 0,426 | 0,574 | Qual o prazo de entrega para o Nordeste? |
| 0,349 | 0,651 | Receita de bolo de cenoura |

Faz sentido: a frase sobre senha fica em 1º, a de entrega no meio e a receita em último.

### Ordenado por distância decrescente (bug proposital)

| sim | dist | frase |
|---|---|---|
| 0,349 | 0,651 | **Receita de bolo de cenoura** |
| 0,426 | 0,574 | Qual o prazo de entrega para o Nordeste? |
| 0,772 | 0,228 | Esqueci minha senha e não consigo entrar |

**A lista sai exatamente invertida.** O documento **menos** relevante (bolo de cenoura) vira o "top-1",
e a resposta certa (senha) cai para o último lugar.

## O bug que agora sei evitar

Similaridade e distância andam em **sentidos opostos**:

- **similaridade** (`CosineSimilarity`): maior = mais parecido → ordenar **DESC**
- **distância** (`1 - sim`, `VECTOR_DISTANCE`): menor = mais parecido → ordenar **ASC**

`ORDER BY distancia DESC` (ou `OrderByDescending(r => r.Dist)`) não dá erro de compilação nem exceção.
O código roda, devolve resultados "plausíveis" e só se percebe o problema olhando o conteúdo. Num RAG
com `Take(k)`/`TOP k`, isso manda para o LLM os **k piores** trechos, e o modelo responde mal ou alucina,
sem nenhum sinal óbvio de falha.

**Regra prática:** antes de ordenar, confirme o que a função devolve.

```csharp
resultados.OrderByDescending(r => r.Sim);   // similaridade → DESC
resultados.OrderBy(r => r.Dist);            // distância    → ASC
```

```sql
SELECT TOP (3) ... ORDER BY VECTOR_DISTANCE('cosine', @q, embedding) ASC;  -- SQL Server devolve DISTÂNCIA
```

Teste de sanidade: o top-1 tem de ser algo obviamente relacionado à consulta. Se for "bolo de cenoura",
a ordenação está invertida.
