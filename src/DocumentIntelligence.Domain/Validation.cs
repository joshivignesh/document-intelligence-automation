namespace DocumentIntelligence.Domain;

public sealed record FieldIssue(string Field, string Reason);

public sealed record ValidationResult(
    bool IsValid,
    IReadOnlyList<string> MissingFields,
    IReadOnlyList<FieldIssue> LowConfidenceFields);
