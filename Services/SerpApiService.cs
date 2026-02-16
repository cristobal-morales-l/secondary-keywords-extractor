using System.Text.Json;
using System.Web;

namespace KeywordsExtractor.Services;

public class SerpApiService : ISerpApiService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public SerpApiService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _apiKey = config["SerpApi:ApiKey"]
            ?? throw new InvalidOperationException("SerpApi:ApiKey not configured");
    }

    public async Task<List<string>> GetSecondaryKeywordsAsync(string keyword, string country, string language, CancellationToken ct = default)
    {
        var url = $"?q={Uri.EscapeDataString(keyword)}&gl={Uri.EscapeDataString(country)}&hl={Uri.EscapeDataString(language)}&api_key={_apiKey}&engine=google";

        var response = await _httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var results = new List<string>();

        if (doc.RootElement.TryGetProperty("refine_this_search", out var refineArray))
        {
            foreach (var item in refineArray.EnumerateArray())
            {
                if (item.TryGetProperty("link", out var linkElement))
                {
                    var secondary = ExtractKeywordFromLink(linkElement.GetString());
                    if (!string.IsNullOrWhiteSpace(secondary))
                        results.Add(secondary);
                }
            }
        }

        return results;
    }

    private static string? ExtractKeywordFromLink(string? link)
    {
        if (string.IsNullOrEmpty(link)) return null;

        try
        {
            var uri = new Uri(link);
            var queryParams = HttpUtility.ParseQueryString(uri.Query);
            return queryParams["q"];
        }
        catch
        {
            return null;
        }
    }
}
