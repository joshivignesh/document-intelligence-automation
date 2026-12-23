using DocumentIntelligence.Domain;

namespace DocumentIntelligence.Application;

public sealed record ReviewDecisionRequest(
    Guid DocumentId,
    ReviewAction Action,
    string Actor,
    string? FieldName = null,
    string? NewValue = null,
    string? Note = null);

public sealed record ReviewDecisionResponse(
    Guid DocumentId,
    DocumentStatus Status,
    IReadOnlyList<ExtractedField> Fields,
    IReadOnlyList<AuditEvent> Events);

public interface IReviewService
{
    Document Enqueue(string fileName, string contentType);
    IReadOnlyList<Document> Queue();
    IReadOnlyList<AuditEvent> Events(Guid documentId);
    ReviewDecisionResponse Decide(ReviewDecisionRequest request);
}

public sealed class InMemoryReviewService : IReviewService
{
    public const decimal HumanFieldConfidence = 1.00m;

    private readonly Dictionary<Guid, Document> _documents = new();
    private readonly List<AuditEvent> _events = [];
    private readonly object _gate = new();

    public Document Enqueue(string fileName, string contentType)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required.", nameof(fileName));
        if (string.IsNullOrWhiteSpace(contentType))
            throw new ArgumentException("Content type is required.", nameof(contentType));

        lock (_gate)
        {
            var document = new Document(Guid.NewGuid(), fileName, contentType);
            document.MarkForReview();
            _documents[document.Id] = document;
            return document;
        }
    }

    public IReadOnlyList<Document> Queue()
    {
        lock (_gate)
        {
            return _documents.Values
                .Where(document => document.Status == DocumentStatus.NeedsReview)
                .OrderBy(document => document.Id)
                .ToList();
        }
    }

    public IReadOnlyList<AuditEvent> Events(Guid documentId)
    {
        lock (_gate)
        {
            return _events
                .Where(audit => audit.DocumentId == documentId)
                .OrderBy(audit => audit.OccurredAt)
                .ToList();
        }
    }

    public ReviewDecisionResponse Decide(ReviewDecisionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Actor))
            throw new ArgumentException("A reviewer actor is required.", nameof(request));

        lock (_gate)
        {
            if (!_documents.TryGetValue(request.DocumentId, out var document))
                throw new KeyNotFoundException("The document is not in the review queue.");
            if (document.Status != DocumentStatus.NeedsReview)
                throw new InvalidOperationException("Only documents awaiting review can be decided.");

            string? oldValue = null;
            switch (request.Action)
            {
                case ReviewAction.Approve:
                    document.Approve();
                    break;

                case ReviewAction.Reject:
                    if (string.IsNullOrWhiteSpace(request.Note))
                        throw new ArgumentException("A rejection note is required.", nameof(request));
                    document.Reject();
                    break;

                case ReviewAction.Edit:
                    if (string.IsNullOrWhiteSpace(request.FieldName) || request.NewValue is null)
                        throw new ArgumentException("A field name and new value are required for an edit.", nameof(request));
                    oldValue = document.UpsertField(
                        request.FieldName, request.NewValue, HumanFieldConfidence);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(request), "Unsupported review action.");
            }

            var audit = new AuditEvent(
                Guid.NewGuid(),
                document.Id,
                request.Action,
                request.Actor,
                DateTimeOffset.UtcNow,
                request.FieldName ?? string.Empty,
                oldValue,
                request.NewValue,
                request.Note ?? string.Empty);
            _events.Add(audit);

            return new ReviewDecisionResponse(
                document.Id,
                document.Status,
                document.Fields,
                Events(document.Id));
        }
    }
}
