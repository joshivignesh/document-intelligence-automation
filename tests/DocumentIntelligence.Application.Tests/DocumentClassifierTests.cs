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
}
