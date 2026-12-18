using DocumentIntelligence.Domain;

namespace DocumentIntelligence.Application;

public sealed record DocumentIntakeRequest(
    string FileName,
    string ContentType,
    long SizeBytes,
    string IdempotencyKey);

public sealed record DocumentIntakeResponse(
    Guid DocumentId,
    DocumentStatus Status,
    bool Duplicate,
    string Message);

public interface IDocumentIntakeService
{
    DocumentIntakeResponse Intake(DocumentIntakeRequest request);
}

public sealed class InMemoryDocumentIntakeService : IDocumentIntakeService
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes =
    ["application/pdf", "image/png", "image/jpeg"];

    private readonly Dictionary<string, DocumentIntakeResponse> _requests = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public DocumentIntakeResponse Intake(DocumentIntakeRequest request)
    {
        Validate(request);

        lock (_gate)
        {
            if (_requests.TryGetValue(request.IdempotencyKey, out var existing))
                return existing with { Duplicate = true, Message = "The idempotency key was already accepted." };

            var response = new DocumentIntakeResponse(
                Guid.NewGuid(),
                DocumentStatus.Received,
                Duplicate: false,
                Message: "Document accepted for processing.");

            _requests[request.IdempotencyKey] = response;
            return response;
        }
    }

    private static void Validate(DocumentIntakeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FileName))
            throw new ArgumentException("File name is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            throw new ArgumentException("Idempotency key is required.", nameof(request));
        if (request.SizeBytes <= 0 || request.SizeBytes > MaxSizeBytes)
            throw new ArgumentOutOfRangeException(nameof(request), "Document size must be between 1 byte and 10 MB.");
        if (!AllowedContentTypes.Contains(request.ContentType))
            throw new ArgumentException("Content type is not supported.", nameof(request));
    }
}
