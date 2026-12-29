-- Lab 4 — Model Bench: schema do enunciado + catálogo de modelos.
-- Idempotente: pode rodar várias vezes.
--   sqlcmd -S .\SQLEXPRESS -E -C -i schema.sql
IF DB_ID('JornadaIA') IS NULL
    CREATE DATABASE JornadaIA;
GO
USE JornadaIA;
GO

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

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LlmCalls_Model_Created')
CREATE INDEX IX_LlmCalls_Model_Created ON dbo.LlmCalls (ModelId, CreatedAt)
  INCLUDE (TtftMs, TokensPerSec, CostUsd);
GO

-- Catálogo. Preços Groq em US$ por 1M tokens (páginas dos modelos em console.groq.com, conferidos em 29/12/2026: confira antes de usar).
-- Modelo local: custo de API zero (o custo real é hardware + energia).
MERGE dbo.ModelCatalog AS t
USING (VALUES
  (N'Ollama', N'llama3.2',            0.0000, 0.0000, 131072, 1),
  (N'Groq',   N'openai/gpt-oss-20b',  0.1700, 0.3600, 131072, 0),
  (N'Groq',   N'openai/gpt-oss-120b', 0.3300, 0.7100, 131072, 0)
) AS s (Provider, ModelName, InP, OutP, Ctx, IsLocal)
ON t.Provider = s.Provider AND t.ModelName = s.ModelName
WHEN MATCHED THEN UPDATE SET InputPricePer1M = s.InP, OutputPricePer1M = s.OutP,
                             ContextWindow = s.Ctx, IsLocal = s.IsLocal
WHEN NOT MATCHED THEN INSERT (Provider, ModelName, InputPricePer1M, OutputPricePer1M, ContextWindow, IsLocal)
                      VALUES (s.Provider, s.ModelName, s.InP, s.OutP, s.Ctx, s.IsLocal);
GO

SELECT * FROM dbo.ModelCatalog;
