// Lab 1 — Similaridade de cosseno: C# × SQL Server
// Objetivo: fechar a lacuna do diagnóstico provando, com código,
// a diferença entre similaridade e distância.

using System.Numerics.Tensors;

float[] a = [1, 2, 3];
float[] b = [2, 4, 6];
float[] c = [3, -1, 0];

static float CosineManual(ReadOnlySpan<float> x, ReadOnlySpan<float> y)
{
    float dot = 0, nx = 0, ny = 0;
    for (int i = 0; i < x.Length; i++)
    {
        dot += x[i] * y[i];
        nx  += x[i] * x[i];
        ny  += y[i] * y[i];
    }
    return dot / (MathF.Sqrt(nx) * MathF.Sqrt(ny));
}

Console.WriteLine($"sim(A,B) manual = {CosineManual(a, b):F4}");
Console.WriteLine($"sim(A,B) Tensor = {TensorPrimitives.CosineSimilarity(a, b):F4}");
Console.WriteLine($"sim(A,C) = {TensorPrimitives.CosineSimilarity(a, c):F4}"); 
Console.WriteLine($"dist(A,C) = {1 - TensorPrimitives.CosineSimilarity(a, c):F4}");
