-- Projeto B: LLM Cost Calculator. Idempotente: pode rodar várias vezes e nunca sobrescreve dados existentes.
--   sqlcmd -S .\SQLEXPRESS -E -C -b -d JornadaIA -i schema.sql
-- Não tem USE: roda no banco da conexão (os testes criam um banco temporário).
-- ModelCatalog e LlmCalls são as tabelas do Lab 4; só são criadas aqui se o Lab 4 ainda não rodou.

IF OBJECT_ID('dbo.ModelCatalog') IS NULL
CREATE TABLE dbo.ModelCatalog (
  ModelId            INT IDENTITY PRIMARY KEY,
  Provider           NVARCHAR(50)  NOT NULL,
  ModelName          NVARCHAR(100) NOT NULL,
  InputPricePer1M    DECIMAL(10,4) NOT NULL,   -- US$
  OutputPricePer1M   DECIMAL(10,4) NOT NULL,   -- US$
  ContextWindow      INT           NULL,
  IsLocal            BIT           NOT NULL DEFAULT 0,
  CONSTRAINT UQ_Model UNIQUE (Provider, ModelName)
);
GO

IF OBJECT_ID('dbo.LlmCalls') IS NULL
CREATE TABLE dbo.LlmCalls (
  CallId        BIGINT IDENTITY PRIMARY KEY,
  ModelId       INT NOT NULL REFERENCES dbo.ModelCatalog(ModelId),
  Scenario      NVARCHAR(100) NOT NULL,
  InputTokens   INT NULL,
  OutputTokens  INT NULL,
  TtftMs        INT NOT NULL,
  TotalMs       INT NOT NULL,
  TokensPerSec  DECIMAL(10,2) NULL,
  CostUsd       DECIMAL(12,8) NULL,
  CreatedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

-- RF01: preço da entrada em cache. NULL = o provedor não dá desconto (cobra o preço normal de entrada).
IF COL_LENGTH('dbo.ModelCatalog', 'CachedInputPricePer1M') IS NULL
ALTER TABLE dbo.ModelCatalog ADD CachedInputPricePer1M DECIMAL(10,4) NULL;
GO

-- RF02
IF OBJECT_ID('dbo.CostScenarios') IS NULL
CREATE TABLE dbo.CostScenarios (
  ScenarioId        INT IDENTITY PRIMARY KEY,
  Name              NVARCHAR(100) NOT NULL CONSTRAINT UQ_CostScenarios_Name UNIQUE,
  RequestsPerMonth  INT           NOT NULL CHECK (RequestsPerMonth > 0),
  AvgInputTokens    INT           NOT NULL CHECK (AvgInputTokens >= 0),
  AvgOutputTokens   INT           NOT NULL CHECK (AvgOutputTokens >= 0),
  CachePct          DECIMAL(5,2)  NOT NULL DEFAULT 0 CHECK (CachePct BETWEEN 0 AND 100)
);
GO

-- Modelos dos labs, só se faltarem. Preços do Groq em US$ por 1M tokens, conferidos em 29/12/2026.
INSERT dbo.ModelCatalog (Provider, ModelName, InputPricePer1M, CachedInputPricePer1M, OutputPricePer1M, ContextWindow, IsLocal)
SELECT s.Provider, s.ModelName, s.InP, s.CacheP, s.OutP, 131072, s.IsLocal
FROM (VALUES
  (N'Ollama', N'llama3.2',            0.0000, NULL,   0.0000, 1),
  (N'Groq',   N'openai/gpt-oss-20b',  0.1700, 0.0900, 0.3600, 0),
  (N'Groq',   N'openai/gpt-oss-120b', 0.3300, 0.1700, 0.7100, 0)
) AS s (Provider, ModelName, InP, CacheP, OutP, IsLocal)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ModelCatalog t WHERE t.Provider = s.Provider AND t.ModelName = s.ModelName);

-- Linhas que o Lab 4 criou sem preço de cache.
UPDATE t SET CachedInputPricePer1M = s.CacheP
FROM dbo.ModelCatalog t
JOIN (VALUES (N'openai/gpt-oss-20b', 0.0900), (N'openai/gpt-oss-120b', 0.1700)) AS s (ModelName, CacheP)
  ON t.Provider = N'Groq' AND t.ModelName = s.ModelName
WHERE t.CachedInputPricePer1M IS NULL;

IF NOT EXISTS (SELECT 1 FROM dbo.CostScenarios)
INSERT dbo.CostScenarios (Name, RequestsPerMonth, AvgInputTokens, AvgOutputTokens, CachePct) VALUES
  (N'Atendimento ao cliente (m01, 7.2)', 50000, 1200, 300, 0),
  (N'Triagem de tickets (Projeto A)',    30000, 1200, 100, 0);
GO
