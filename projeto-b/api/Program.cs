// Projeto B: LLM Cost Calculator (API).
//   dotnet run --project api     → http://localhost:5090
// Conexão: SQL_CONNECTION (se existir) ou ConnectionStrings:Jornada do appsettings.json.

using System.ComponentModel.DataAnnotations;
using CostCalculator.Api;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(new TokenEstimator());   // carrega o vocabulário na subida, não na 1ª requisição
builder.Services.AddScoped<Store>();
builder.Services.AddScoped(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var csb = new SqlConnectionStringBuilder(config["SQL_CONNECTION"] ?? config.GetConnectionString("Jornada")
        ?? throw new InvalidOperationException("Defina ConnectionStrings:Jornada ou SQL_CONNECTION."));
    if (string.IsNullOrEmpty(csb.InitialCatalog)) csb.InitialCatalog = "JornadaIA";
    return new SqlConnection(csb.ConnectionString);
});
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration["Web:Origin"] ?? "http://localhost:3010")
    .AllowAnyHeader()
    .WithMethods("GET", "POST")));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/models", (Store store) => store.ModelsAsync());

app.MapPost("/api/models", async (NewModel body, Store store) =>
    await store.AddModelAsync(body) is { } created
        ? Results.Created($"/api/models/{created.ModelId}", created)
        : Results.Problem("Já existe um modelo com esse provedor e nome.", statusCode: 409));

app.MapGet("/api/scenarios", (Store store) => store.ScenariosAsync());

app.MapPost("/api/scenarios", async (NewScenario body, Store store) =>
    await store.AddScenarioAsync(body) is { } created
        ? Results.Created($"/api/scenarios/{created.ScenarioId}", created)
        : Results.Problem("Já existe um cenário com esse nome.", statusCode: 409));

// ?volume=2 e ?cache=40 simulam crescimento e cache sem alterar o cenário. ?format=csv exporta a mesma comparação.
app.MapGet("/api/scenarios/{id:int}/compare", async (int id, Store store,
    [Range(1, 100)] int volume = 1, [Range(0d, 100d)] decimal? cache = null, string? format = null) =>
{
    if (await store.ScenarioAsync(id) is not { } scenario)
        return Results.Problem("Cenário não encontrado.", statusCode: 404);

    var comparison = Comparer.Compare(scenario, await store.ModelsAsync(), await store.LatencyAsync(), volume, cache);
    return string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase)
        ? Results.File(CsvExport.ToBytes(comparison), "text/csv; charset=utf-8", $"comparacao-cenario-{id}.csv")
        : Results.Ok(comparison);
});

app.MapPost("/api/tokens/estimate", (EstimateRequest body, TokenEstimator tokens) => tokens.Estimate(body.Text));

await WarmUpAsync(app);
app.Run();

// A 1ª consulta paga a abertura da conexão e o JIT do SqlClient e do Dapper (mais de 1 s). Fazê-la antes de aceitar
// tráfego mantém a 1ª requisição rápida. Se o banco estiver fora, a API sobe assim mesmo.
static async Task WarmUpAsync(WebApplication app)
{
    try
    {
        await using var scope = app.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<Store>();
        await store.ScenarioAsync(0);
        await store.ModelsAsync();
        await store.LatencyAsync();
    }
    catch (SqlException ex)
    {
        app.Logger.LogWarning(ex, "Aquecimento falhou: banco indisponível ou schema.sql ainda não aplicado.");
    }
}
