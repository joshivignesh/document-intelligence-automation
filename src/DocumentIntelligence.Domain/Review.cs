namespace DocumentIntelligence.Domain;

public enum ReviewAction
{
    Approve,
    Reject,
    Edit
}

public sealed record AuditEvent(
    Guid Id,
    Guid DocumentId,
    ReviewAction Action,
    string Actor,
    DateTimeOffset OccurredAt,
    string FieldName,
    string? OldValue,
    string? NewValue,
    string Note);
