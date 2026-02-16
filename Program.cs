using System.Text;
using KeywordsExtractor.Models;
using KeywordsExtractor.Services;

// Load .env file if it exists (local development)
var envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envPath))
{
    foreach (var line in File.ReadAllLines(envPath))
    {
        var trimmed = line.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#')) continue;
        var idx = trimmed.IndexOf('=');
        if (idx <= 0) continue;
        Environment.SetEnvironmentVariable(trimmed[..idx], trimmed[(idx + 1)..]);
    }
}

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddHttpClient<ISerpApiService, SerpApiService>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["SerpApi:BaseUrl"] ?? "https://serpapi.com/search");
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

// POST /api/v1/keywords/extract
app.MapPost("/api/v1/keywords/extract", async (
    KeywordExtractionRequest request,
    ISerpApiService serpApi,
    CancellationToken ct) =>
{
    var results = new List<KeywordResult>();

    foreach (var keyword in request.Keywords)
    {
        var secondaries = await serpApi.GetSecondaryKeywordsAsync(
            keyword, request.Country, request.Language, ct);

        results.Add(new KeywordResult
        {
            KeywordFoco = keyword,
            KeywordsSecundarias = secondaries
        });
    }

    return Results.Ok(new KeywordExtractionResponse { Results = results });
});

// POST /api/v1/keywords/export/csv
app.MapPost("/api/v1/keywords/export/csv", async (
    KeywordExtractionRequest request,
    ISerpApiService serpApi,
    CancellationToken ct) =>
{
    var sb = new StringBuilder();
    sb.AppendLine("Keyword Foco,Keyword Secundaria");

    foreach (var keyword in request.Keywords)
    {
        var secondaries = await serpApi.GetSecondaryKeywordsAsync(
            keyword, request.Country, request.Language, ct);

        foreach (var sec in secondaries)
        {
            var escapedFoco = EscapeCsvField(keyword);
            var escapedSec = EscapeCsvField(sec);
            sb.AppendLine($"{escapedFoco},{escapedSec}");
        }
    }

    return Results.File(
        Encoding.UTF8.GetBytes(sb.ToString()),
        "text/csv",
        "keywords.csv");
});

// GET /api/health
app.MapGet("/api/health", () => Results.Ok(new { status = "healthy" }));

app.Run();

static string EscapeCsvField(string field)
{
    if (field.Contains(',') || field.Contains('"') || field.Contains('\n'))
        return $"\"{field.Replace("\"", "\"\"")}\"";
    return field;
}
