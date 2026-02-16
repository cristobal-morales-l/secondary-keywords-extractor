namespace KeywordsExtractor.Services;

public interface ISerpApiService
{
    Task<List<string>> GetSecondaryKeywordsAsync(string keyword, string country, string language, CancellationToken ct = default);
}
