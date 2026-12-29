# Eleven AI Engineering

Laboratórios da **Pós-graduação em Engenharia de IA (Coders University)**: um lab por módulo,
em **.NET 10 / C#**, com **SQL Server 2025** (tipo `VECTOR`) e modelos locais via **Ollama**.

## Stack

| Função | Tecnologia |
|---|---|
| Linguagem | C# / .NET 10 |
| Abstração de IA | `Microsoft.Extensions.AI` |
| Embeddings | Ollama + `bge-m3` (1024 dim, multilíngue) via `OllamaSharp` |
| Chat | Groq (`openai/gpt-oss-120b`, `gpt-oss-20b`) e Ollama (`llama3.2`) |
| Banco vetorial | SQL Server 2025 (`VECTOR`, `VECTOR_DISTANCE`) |
| Matemática vetorial | `System.Numerics.Tensors` (`TensorPrimitives`) |
| Acesso a dados | `Dapper` + `Microsoft.Data.SqlClient` |
| Front-end | Nuxt 4 + Tailwind CSS v4 (`vue-echarts` para gráficos) |
| CI | Azure Pipelines ([azure-pipelines.yml](azure-pipelines.yml)) |

## Módulos da pós

| # | Módulo |
|---|---|
| 01 | Fundamentos de IA moderna |
| 02 | Prompt engineering |
| 03 | Sistemas de IA do zero |
| 04 | Engenharia de software com IA |
| 05 | Machine learning do zero |
| 06 | Agentes e multiagentes |
| 07 | Product engineering |
| 08 | Automação e workflows |
| 09 | Sistemas RAG |
| 10 | DevOps, operação e evals |
| 11 | Governança e riscos |
| 12 | Capstone |

## Labs

| Lab | Tema | Pasta |
|---|---|---|
| 0 | Ambiente: Groq (chat), Ollama `bge-m3` (embeddings) e SQL Server 2025 | [lab-0](lab-0/jornada-engenharia-ia/) |
| 1 | Similaridade de cosseno: C# × SQL Server e embeddings reais em português | [lab-1](lab-1/) |
| 2 | Token Lab: custo em tokens PT × EN (o200k_base) em conversa, jurídico, código, JSON e emojis | [lab-2](lab-2/) |
| 3 | Temperature Playground: Temperature × TopP no llama3.2 (Ollama) e gpt-oss (Groq) com o mesmo `IChatClient` | [lab-3](lab-3/) |
| 4 | Model Bench: TTFT (p50/p95), tokens/s e custo de llama3.2 local × gpt-oss 20B/120B (Groq), gravados no SQL Server | [lab-4](lab-4/) |
| 5 | Painel Nuxt + Tailwind do Model Bench (API mínima .NET, gráfico de TTFT p50/p95) e CI no Azure Pipelines | [lab-5](lab-5/) |

## Projetos

| Projeto | Tema | Pasta |
|---|---|---|
| M01-A | AI Capability Assessment: recomendação de adoção de IA para uma empresa fictícia, com medição de triagem, modelo financeiro e ADR | [projeto-a](projeto-a/) |
| M01-B | LLM Cost Calculator: custo mensal por caso de uso em cada modelo, com cache, latência medida no Lab 4 e exportação em CSV (.NET + Nuxt) | [projeto-b](projeto-b/) |

## Pré-requisitos

```bash
dotnet --version        # .NET 10+
ollama pull bge-m3      # Ollama em http://localhost:11434
```
