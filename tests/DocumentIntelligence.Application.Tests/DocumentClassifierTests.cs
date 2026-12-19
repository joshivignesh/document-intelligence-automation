using DocumentIntelligence.Application;
using DocumentIntelligence.Domain;

namespace DocumentIntelligence.Application.Tests;

public sealed class DocumentClassifierTests
{
    private readonly IDocumentClassifier _classifier = new RuleBasedDocumentClassifier();

    [Fact]
    public void InvoiceTermsProduceAClassifiedInvoice()
    {
        var result = _classifier.Classify("upload-001.pdf", "Invoice amount due 1200 EUR");

        Assert.Equal(DocumentType.Invoice, result.Type);
        Assert.Equal(DocumentStatus.Classified, result.Status);
        Assert.True(result.Confidence >= 0.85m);
    }

    [Fact]
    public void UnknownTextIsSentToReview()
    {
        var result = _classifier.Classify("notes.txt", "A general note with no document markers");

        Assert.Equal(DocumentType.Unknown, result.Type);
        Assert.Equal(DocumentStatus.NeedsReview, result.Status);
    }

    [Fact]
    public void DocumentRejectsInvalidConfidence()
    {
        var document = new Document(Guid.NewGuid(), "invoice.pdf", "application/pdf");

        Assert.Throws<ArgumentOutOfRangeException>(() => document.Classify(DocumentType.Invoice, 1.1m));
    }

    [Fact]
    public void IntakeAcceptsSupportedPdf()
    {
        var service = new InMemoryDocumentIntakeService();

        var result = service.Intake(new("invoice.pdf", "application/pdf", 1024, "request-1"));

        Assert.False(result.Duplicate);
        Assert.Equal(DocumentStatus.Received, result.Status);
    }

    [Fact]
    public void IntakeRejectsUnsupportedContentType()
    {
        var service = new InMemoryDocumentIntakeService();

        Assert.Throws<ArgumentException>(() => service.Intake(new("notes.txt", "text/plain", 100, "request-2")));
    }

    [Fact]
    public void IntakeReturnsSameDocumentForDuplicateIdempotencyKey()
    {
        var service = new InMemoryDocumentIntakeService();
        var request = new DocumentIntakeRequest("invoice.pdf", "application/pdf", 1024, "request-3");

        var first = service.Intake(request);
        var second = service.Intake(request);

        Assert.Equal(first.DocumentId, second.DocumentId);
        Assert.True(second.Duplicate);
    }

    [Fact]
    public async Task LocalExtractorReadsPlainText()
    {
        var extractor = new LocalTextExtractor();
        var request = new DocumentTextExtractionRequest(
            Guid.NewGuid(), "notes.txt", "text/plain", "Invoice number 42"u8.ToArray());

        var result = await extractor.ExtractAsync(request);

        Assert.Equal("Invoice number 42", result.Text);
        Assert.Equal(1, result.PageCount);
        Assert.Equal("local-text", result.Extractor);
    }

    [Fact]
    public async Task LocalExtractorRejectsUnsupportedContentType()
    {
        var extractor = new LocalTextExtractor();
        var request = new DocumentTextExtractionRequest(
            Guid.NewGuid(), "invoice.pdf", "application/pdf", "not a pdf parser"u8.ToArray());

        await Assert.ThrowsAsync<NotSupportedException>(() => extractor.ExtractAsync(request));
    }

    [Fact]
    public async Task AzureAdapterMapsClientResultToCommonContract()
    {
        var client = new FakeAzureClient(new AzureAnalysisResult("Extracted invoice text", 2));
        var extractor = new AzureDocumentTextExtractor(client);
        var request = new DocumentTextExtractionRequest(
            Guid.NewGuid(), "invoice.pdf", "application/pdf", new byte[] { 1, 2, 3 });

        var result = await extractor.ExtractAsync(request);

        Assert.Equal("Extracted invoice text", result.Text);
        Assert.Equal(2, result.PageCount);
        Assert.Equal("azure-document-intelligence", result.Extractor);
    }

    private sealed class FakeAzureClient(AzureAnalysisResult result) : IAzureDocumentIntelligenceClient
    {
        public Task<AzureAnalysisResult> AnalyzeAsync(
            DocumentTextExtractionRequest request,
            CancellationToken cancellationToken = default) => Task.FromResult(result);
    }
}
