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
}
