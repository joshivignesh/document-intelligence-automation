namespace DocumentIntelligence.Application;

public sealed record DocumentTextExtractionRequest(
    Guid DocumentId,
    string FileName,
    string ContentType,
    ReadOnlyMemory<byte> Content);

public sealed record TextExtractionResult(
    Guid DocumentId,
    string Text,
    int PageCount,
    string Extractor);

public interface IDocumentTextExtractor
{
    Task<TextExtractionResult> ExtractAsync(
        DocumentTextExtractionRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class LocalTextExtractor : IDocumentTextExtractor
{
    public Task<TextExtractionResult> ExtractAsync(
        DocumentTextExtractionRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(request.ContentType, "text/plain", StringComparison.OrdinalIgnoreCase))
            throw new NotSupportedException("The local extractor accepts text/plain only.");

        var text = System.Text.Encoding.UTF8.GetString(request.Content.Span);
        return Task.FromResult(new TextExtractionResult(request.DocumentId, text, 1, "local-text"));
    }
}

public sealed record AzureAnalysisResult(string Text, int PageCount);

public interface IAzureDocumentIntelligenceClient
{
    Task<AzureAnalysisResult> AnalyzeAsync(
        DocumentTextExtractionRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class AzureDocumentTextExtractor : IDocumentTextExtractor
{
    private readonly IAzureDocumentIntelligenceClient _client;

    public AzureDocumentTextExtractor(IAzureDocumentIntelligenceClient client)
    {
        _client = client;
    }

    public async Task<TextExtractionResult> ExtractAsync(
        DocumentTextExtractionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _client.AnalyzeAsync(request, cancellationToken);
        return new TextExtractionResult(request.DocumentId, result.Text, result.PageCount, "azure-document-intelligence");
    }
}
