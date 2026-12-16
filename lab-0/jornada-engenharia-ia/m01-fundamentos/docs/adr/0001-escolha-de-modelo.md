# ADR 0001 — Escolha de modelo e provedor

- **Status:** Aceito
- **Data:** 2026-12-14

## Contexto

O material do curso sugere Ollama local com `llama3.2` (~3B) para chat e `bge-m3` para embeddings.
Modelos pequenos em CPU são lentos e de qualidade limitada; queremos um modelo maior sem custo.

A intenção inicial era usar `llama-3.3-70b-versatile` no Groq, mas o modelo não está mais disponível
na conta (`404 model_not_found`), assim como `meta-llama/llama-4-scout-17b-16e-instruct`.

## Decisão

- **Chat:** `openai/gpt-oss-120b` no **Groq** (free tier), consumido via `IChatClient`
  (Microsoft.Extensions.AI + `Microsoft.Extensions.AI.OpenAI`, apontando para o endpoint
  compatível com OpenAI `https://api.groq.com/openai/v1`). Modelo configurável pela variável
  `GROQ_CHAT_MODEL`.
- **Embeddings:** `bge-m3` no **Ollama** local, via `IEmbeddingGenerator` (OllamaSharp).
  O Groq não oferece API de embeddings.

## Consequências

- (+) Modelo aberto de 120B (MoE), contexto de 131k e alta vazão (~80 tokens/s medidos com rede).
- (+) O código depende só das abstrações `IChatClient`/`IEmbeddingGenerator`: trocar para Ollama,
  OpenAI ou Azure é mudar uma linha de construção.
- (−) É um modelo de raciocínio: os tokens de saída incluem o raciocínio interno, o que aumenta
  o consumo e a latência em relação a um modelo sem raciocínio.
- (−) O catálogo do Groq muda (modelos são descontinuados): consultar
  `GET /openai/v1/models` antes de fixar um modelo.
- (−) Dependência de rede e de limites de taxa (rate limits) do free tier.
- (−) Dados do prompt saem da máquina: não enviar dados sensíveis.

## Alternativas consideradas

- `qwen/qwen3.8-27b` e `openai/gpt-oss-20b` (Groq): menores e mais rápidos, qualidade inferior.
- Ollama `llama3.2` local para tudo (sugestão do curso): offline e privado, porém lento em CPU.
  Continua válido como fallback trocando a construção do `IChatClient` por `new OllamaApiClient(url, "llama3.2")`.
