-- Lab 4 — Relatórios do Model Bench
--   sqlcmd -S .\SQLEXPRESS -E -C -i relatorio.sql
USE JornadaIA;
GO

-- 1) Relatório do enunciado (médias). Exclui o cold start.
SELECT m.Provider, m.ModelName,
       COUNT(*)                         AS Runs,
       AVG(CAST(c.TtftMs AS FLOAT))     AS AvgTtftMs,   -- CAST: AVG de INT trunca
       AVG(c.TokensPerSec)              AS AvgTps,
       SUM(c.CostUsd)                   AS TotalCostUsd
FROM dbo.LlmCalls c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
WHERE c.Scenario = N'explicacao-curta'
GROUP BY m.Provider, m.ModelName
ORDER BY AvgTtftMs;

-- 2) p50 e p95 de TTFT com PERCENTILE_CONT.
-- PERCENTILE_CONT é função de janela (OVER), não agregada: por isso o DISTINCT.
SELECT DISTINCT m.Provider, m.ModelName,
       COUNT(*) OVER (PARTITION BY c.ModelId) AS Runs,
       PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY c.TtftMs)  OVER (PARTITION BY c.ModelId) AS P50TtftMs,
       PERCENTILE_CONT(0.95) WITHIN GROUP (ORDER BY c.TtftMs)  OVER (PARTITION BY c.ModelId) AS P95TtftMs,
       PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY c.TotalMs) OVER (PARTITION BY c.ModelId) AS P50TotalMs,
       PERCENTILE_CONT(0.50) WITHIN GROUP (ORDER BY c.TokensPerSec) OVER (PARTITION BY c.ModelId) AS P50Tps
FROM dbo.LlmCalls c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
WHERE c.Scenario = N'explicacao-curta'
ORDER BY P50TtftMs;

-- 3) Cold start: 1ª chamada de cada modelo, gravada com Scenario = 'cold-start' (compare com o p50 acima).
SELECT m.Provider, m.ModelName,
       MAX(CASE WHEN c.Scenario = N'cold-start' THEN c.TtftMs END) AS ColdStartTtftMs,
       MAX(CASE WHEN c.Scenario = N'cold-start' THEN c.TotalMs END) AS ColdStartTotalMs
FROM dbo.LlmCalls c JOIN dbo.ModelCatalog m ON m.ModelId = c.ModelId
GROUP BY m.Provider, m.ModelName;
