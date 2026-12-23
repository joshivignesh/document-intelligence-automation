namespace DocumentIntelligence.Domain;

public enum DocumentType
{
    Unknown,
    Invoice,
    PurchaseOrder,
    IdentityDocument
}

public enum DocumentStatus
{
    Received,
    Classified,
    NeedsReview,
    Approved,
    Rejected
}

public sealed record ExtractedField(string Name, string Value, decimal Confidence);

public sealed class Document
{
    public Document(Guid id, string fileName, string contentType)
    {
        if (id == Guid.Empty) throw new ArgumentException("Document id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name is required.", nameof(fileName));
        if (string.IsNullOrWhiteSpace(contentType)) throw new ArgumentException("Content type is required.", nameof(contentType));

        Id = id;
        FileName = fileName;
        ContentType = contentType;
        Type = DocumentType.Unknown;
        Status = DocumentStatus.Received;
    }

    public Guid Id { get; }
    public string FileName { get; }
    public string ContentType { get; }
    public DocumentType Type { get; private set; }
    public DocumentStatus Status { get; private set; }
    public decimal Confidence { get; private set; }
    public IReadOnlyList<ExtractedField> Fields => _fields;

    private readonly List<ExtractedField> _fields = [];

    public void Classify(DocumentType type, decimal confidence)
    {
        if (confidence is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(confidence));
        Type = type;
        Confidence = confidence;
        Status = confidence >= 0.85m ? DocumentStatus.Classified : DocumentStatus.NeedsReview;
    }

    public void AddField(string name, string value, decimal confidence)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Field name is required.", nameof(name));
        if (confidence is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(confidence));
        _fields.Add(new ExtractedField(name, value, confidence));
    }

    public void MarkForReview() => Status = DocumentStatus.NeedsReview;

    public void Approve() => Status = DocumentStatus.Approved;

    public void Reject() => Status = DocumentStatus.Rejected;

    public string? UpsertField(string name, string value, decimal confidence)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Field name is required.", nameof(name));
        if (value is null) throw new ArgumentException("Field value is required.", nameof(value));
        if (confidence is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(confidence));

        var index = _fields.FindIndex(field =>
            string.Equals(field.Name, name, StringComparison.OrdinalIgnoreCase));
        string? previousValue = index >= 0 ? _fields[index].Value : null;

        if (index >= 0)
            _fields[index] = new ExtractedField(_fields[index].Name, value, confidence);
        else
            _fields.Add(new ExtractedField(name, value, confidence));

        return previousValue;
    }
}
