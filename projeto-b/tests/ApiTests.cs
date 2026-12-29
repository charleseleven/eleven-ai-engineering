using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CostCalculator.Api;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace CostCalculator.Tests;

/// <summary>
/// Sobe a API de verdade contra um banco temporário, criado com o schema.sql e apagado no fim.
/// Servidor: TEST_SQL_CONNECTION ou o SQL Express local. O banco JornadaIA nunca é usado.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _db = $"CostCalculatorTests_{Guid.NewGuid():N}";
    private readonly SqlConnectionStringBuilder _server = new(
        Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION")
        ?? @"Server=.\SQLEXPRESS;Integrated Security=True;TrustServerCertificate=True");

    private string Connection(string db) => new SqlConnectionStringBuilder(_server.ConnectionString) { InitialCatalog = db }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseSetting("SQL_CONNECTION", Connection(_db));

    public async Task InitializeAsync()
    {
        await using (var master = new SqlConnection(Connection("master")))
            await master.ExecuteAsync($"CREATE DATABASE [{_db}]");

        await using (var db = new SqlConnection(Connection(_db)))
        {
            // Duas vezes: comprova que o script é idempotente.
            for (int i = 0; i < 2; i++)
                foreach (var batch in File.ReadAllText("schema.sql").ReplaceLineEndings("\n").Split("\nGO\n"))
                    if (!string.IsNullOrWhiteSpace(batch)) await db.ExecuteAsync(batch);

            await db.ExecuteAsync("""
                INSERT dbo.LlmCalls (ModelId, Scenario, TtftMs, TotalMs)
                SELECT ModelId, v.Scenario, v.Ttft, v.Total FROM dbo.ModelCatalog
                CROSS JOIN (VALUES (N'cold-start', 9000, 9900), (N'explicacao-curta', 100, 400),
                                   (N'explicacao-curta', 200, 500), (N'explicacao-curta', 901, 1201)) v (Scenario, Ttft, Total)
                WHERE ModelName = N'openai/gpt-oss-20b'
                """);
        }

        // Trava de segurança: se a configuração falhar, os testes param antes de escrever em outro banco.
        using var scope = Services.CreateScope();
        Assert.Equal(_db, scope.ServiceProvider.GetRequiredService<SqlConnection>().Database);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        SqlConnection.ClearAllPools();
        await using var master = new SqlConnection(Connection("master"));
        await master.ExecuteAsync($"ALTER DATABASE [{_db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_db}]");
    }
}

[Trait("Category", "Integration")]
public class ApiTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _http = fixture.CreateClient();
    private static string Unique(string s) => $"{s} {Guid.NewGuid():N}";

    private async Task<Scenario> CreateScenarioAsync(decimal cache = 0)
    {
        var res = await _http.PostAsJsonAsync("/api/scenarios", new NewScenario(Unique("cenário"), 50_000, 1200, 300, cache));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<Scenario>())!;
    }

    [Fact]
    public async Task Registers_and_lists_models()
    {
        var body = new NewModel("Teste", Unique("modelo"), 0.075m, null, 0.30m, 128_000, false);
        var res = await _http.PostAsJsonAsync("/api/models", body);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await res.Content.ReadFromJsonAsync<Model>();

        var saved = Assert.Single((await _http.GetFromJsonAsync<Model[]>("/api/models"))!, m => m.ModelId == created!.ModelId);
        Assert.Equal(created, saved);
        Assert.Equal(0.075m, saved.InputPricePer1M);
        Assert.Null(saved.CachedInputPricePer1M);

        Assert.Equal(HttpStatusCode.Conflict, (await _http.PostAsJsonAsync("/api/models", body)).StatusCode);
    }

    [Theory]
    [InlineData("""{"provider":"P","modelName":"sem preco"}""", "InputPricePer1M")]
    [InlineData("""{"provider":"P","modelName":"m","inputPricePer1M":-1,"outputPricePer1M":1}""", "InputPricePer1M")]
    [InlineData("""{"provider":"P","modelName":"m","inputPricePer1M":0.12345,"outputPricePer1M":1}""", "InputPricePer1M")]
    [InlineData("""{"provider":"  ","modelName":"m","inputPricePer1M":1,"outputPricePer1M":1}""", "Provider")]
    public async Task Rejects_invalid_models(string json, string field)
    {
        var res = await _http.PostAsync("/api/models", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var errors = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), e => e.Name.Equals(field, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Rejects_invalid_and_duplicate_scenarios()
    {
        var ok = new NewScenario(Unique("c"), 1, 1, 1, 0);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsJsonAsync("/api/scenarios", ok with { RequestsPerMonth = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsJsonAsync("/api/scenarios", ok with { CachePct = 101 })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await _http.PostAsJsonAsync("/api/scenarios", ok)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _http.PostAsJsonAsync("/api/scenarios", ok)).StatusCode);
    }

    [Fact]
    public async Task Compare_reproduces_section_7_2_sorted_with_latency()
    {
        string a = Unique("A"), b = Unique("B");
        await _http.PostAsJsonAsync("/api/models", new NewModel("Ficticio", b, 3m, null, 15m, null, false));
        await _http.PostAsJsonAsync("/api/models", new NewModel("Ficticio", a, 0.40m, 0.10m, 1.60m, null, false));
        var s = await CreateScenarioAsync();

        var c = (await _http.GetFromJsonAsync<Comparison>($"/api/scenarios/{s.ScenarioId}/compare"))!;
        Assert.Equal(48m, c.Rows.Single(r => r.ModelName == a).MonthlyCostUsd);
        Assert.Equal(405m, c.Rows.Single(r => r.ModelName == b).MonthlyCostUsd);
        Assert.Equal(c.Rows.OrderBy(r => r.MonthlyCostUsd).Select(r => r.MonthlyCostUsd), c.Rows.Select(r => r.MonthlyCostUsd));

        // Cold start (9.000 ms) fora: média de 100, 200 e 901 = 400,33; mediana 200.
        Assert.Equal(new Latency(3, 400, 200, 700), c.Rows.Single(r => r.ModelName == "openai/gpt-oss-20b").Latency);
        Assert.Null(c.Rows.Single(r => r.ModelName == a).Latency);

        var whatIf = (await _http.GetFromJsonAsync<Comparison>($"/api/scenarios/{s.ScenarioId}/compare?volume=2&cache=40"))!;
        Assert.Equal(81.6m, whatIf.Rows.Single(r => r.ModelName == a).MonthlyCostUsd);
    }

    [Fact]
    public async Task Compare_handles_bad_requests()
    {
        var s = await CreateScenarioAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/scenarios/999999/compare")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/scenarios/{s.ScenarioId}/compare?volume=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/scenarios/{s.ScenarioId}/compare?cache=101")).StatusCode);
    }

    [Fact]
    public async Task Exports_csv()
    {
        var s = await CreateScenarioAsync();
        var res = await _http.GetAsync($"/api/scenarios/{s.ScenarioId}/compare?format=csv");
        Assert.Equal("text/csv", res.Content.Headers.ContentType!.MediaType);
        Assert.Equal($"comparacao-cenario-{s.ScenarioId}.csv", res.Content.Headers.ContentDisposition!.FileName);
        Assert.Contains("openai/gpt-oss-20b", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Estimates_tokens()
    {
        var res = await _http.PostAsJsonAsync("/api/tokens/estimate", new EstimateRequest("Olá, meu pedido chegou com defeito"));
        Assert.Equal(new EstimateResponse(8, 6, 34, "o200k_base"), await res.Content.ReadFromJsonAsync<EstimateResponse>());
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.PostAsJsonAsync("/api/tokens/estimate", new { })).StatusCode);
    }

    [Fact] // Requisito não funcional: < 300 ms. Mede a mediana já aquecida, para não ser um teste intermitente.
    public async Task Compare_answers_under_300_ms()
    {
        var s = await CreateScenarioAsync();
        var ms = new List<double>();
        for (int i = 0; i < 21; i++)
        {
            var sw = Stopwatch.StartNew();
            (await _http.GetAsync($"/api/scenarios/{s.ScenarioId}/compare")).EnsureSuccessStatusCode();
            ms.Add(sw.Elapsed.TotalMilliseconds);
        }
        Assert.InRange(ms.Order().ElementAt(10), 0, 300);
    }
}
