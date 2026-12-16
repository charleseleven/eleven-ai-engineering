// Lab 1 — Parte 2: embeddings reais em português (bge-m3 via Ollama)
// Pré-requisito: Ollama rodando em localhost:11434 com `ollama pull bge-m3`.

using Microsoft.Extensions.AI;
using OllamaSharp;
using System.Numerics.Tensors;

Console.OutputEncoding = System.Text.Encoding.UTF8;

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

// --- Código original do lab: ordem de inserção ---
Console.WriteLine($"Consulta: \"{frases[0]}\"\n");
Console.WriteLine("== Ordem original ==");
for (int i = 1; i < frases.Length; i++)
{
    float sim = TensorPrimitives.CosineSimilarity(consulta, embeddings[i].Vector.Span);
    Console.WriteLine($"{sim:F3}  (dist {1 - sim:F3})  {frases[i]}");
}

// Calcula uma vez e guarda (sim, dist, frase) para ordenar de dois jeitos.
var resultados = Enumerable.Range(1, frases.Length - 1)
    .Select(i =>
    {
        float sim = TensorPrimitives.CosineSimilarity(
            embeddings[0].Vector.Span, embeddings[i].Vector.Span);
        return (Sim: sim, Dist: 1 - sim, Frase: frases[i]);
    })
    .ToList();

// --- Tarefa 1: CORRETO — similaridade decrescente (mais parecido primeiro) ---
Console.WriteLine("\n== Ordenado por SIMILARIDADE decrescente (correto) ==");
foreach (var r in resultados.OrderByDescending(r => r.Sim))
    Console.WriteLine($"{r.Sim:F3}  (dist {r.Dist:F3})  {r.Frase}");

// --- Tarefa 2: BUG PROPOSITAL — distância decrescente (menos parecido primeiro) ---
Console.WriteLine("\n== Ordenado por DISTÂNCIA decrescente (BUG proposital) ==");
foreach (var r in resultados.OrderByDescending(r => r.Dist))
    Console.WriteLine($"{r.Sim:F3}  (dist {r.Dist:F3})  {r.Frase}");

// --- Forma certa ao trabalhar com distância: crescente ---
Console.WriteLine("\n== Ordenado por DISTÂNCIA crescente (equivalente ao correto) ==");
foreach (var r in resultados.OrderBy(r => r.Dist))
    Console.WriteLine($"{r.Sim:F3}  (dist {r.Dist:F3})  {r.Frase}");
