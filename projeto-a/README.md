# Project A: AI Capability Assessment

An executive assessment that recommends whether, where and how a company should adopt AI.
The company, **Casa Veredas** (a Brazilian online furniture retailer), is **fictional**. Model prices, latency and token counts are real, collected in December 2026.

**Recommendation:** start with automatic support-ticket triage, using a single small open-weights model with human fallback.

| Deliverable | File |
|---|---|
| Assessment (Portuguese) | [ai-capability-assessment.md](ai-capability-assessment.md) · [PDF](ai-capability-assessment.pdf) |
| Decision record | [ADR 0001](docs/adr/0001-modelo-para-triagem-de-tickets.md) |
| Financial model | [custos.cs](evidencias/custos.cs) |
| Triage benchmark | [triagem.cs](evidencias/triagem.cs) · [v2 results](evidencias/medicao-triagem-v2.md) · [v1 results](evidencias/medicao-triagem-v1.md) |

## Key findings

- **Model cost is not the deciding factor.** At 30,000 tickets/month the API costs about US$ 7. The automation rate drives the return, and the break-even is 23%.
- **Self-reported confidence did not flag the error.** The only misclassification came with confidence 95, so routing is gated by measured precision per category.
- **Output format matters.** With a decimal confidence field, `gpt-oss-20b` failed schema validation in 9 of 20 calls. With an integer field, it failed in none.

## How to run

```powershell
cd evidencias
dotnet run custos.cs      # every financial figure in the document
dotnet run triagem.cs     # needs GROQ_API_KEY; 40 calls, about 2 minutes
cd ..
./gerar-pdf.ps1           # Markdown + ADR to PDF (Node and Microsoft Edge)
```

## Limitations

- The benchmark has 20 clear, synthetic tickets per model. It checks feasibility and format, not production accuracy.
- Company volumes, wages and effort are assumptions. Change them in `custos.cs`.
- The Zendesk price comes from a third-party source.
