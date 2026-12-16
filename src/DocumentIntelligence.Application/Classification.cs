using DocumentIntelligence.Domain;

namespace DocumentIntelligence.Application;

public sealed record ClassificationResult(
    DocumentType Type,
    decimal Confidence,
    DocumentStatus Status,
    string Reason);

public interface IDocumentClassifier
{
    ClassificationResult Classify(string fileName, string text);
}

public sealed class RuleBasedDocumentClassifier : IDocumentClassifier
{
    public ClassificationResult Classify(string fileName, string text)
    {
        var input = $"{fileName} {text}".ToLowerInvariant();

        if (input.Contains("invoice") || input.Contains("amount due"))
            return new(DocumentType.Invoice, 0.93m, DocumentStatus.Classified, "Invoice terms were found.");

        if (input.Contains("purchase order") || input.Contains("po number"))
            return new(DocumentType.PurchaseOrder, 0.90m, DocumentStatus.Classified, "Purchase-order terms were found.");

        if (input.Contains("passport") || input.Contains("identity card"))
            return new(DocumentType.IdentityDocument, 0.88m, DocumentStatus.Classified, "Identity-document terms were found.");

        return new(DocumentType.Unknown, 0.35m, DocumentStatus.NeedsReview, "No reliable document type was detected.");
    }
}
