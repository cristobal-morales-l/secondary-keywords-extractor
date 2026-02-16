namespace KeywordsExtractor.Models;

public class KeywordExtractionRequest
{
    public required List<string> Keywords { get; set; }
    public required string Country { get; set; }
    public string Language { get; set; } = "es";
}

public class KeywordExtractionResponse
{
    public required List<KeywordResult> Results { get; set; }
}

public class KeywordResult
{
    public required string KeywordFoco { get; set; }
    public required List<string> KeywordsSecundarias { get; set; }
}
