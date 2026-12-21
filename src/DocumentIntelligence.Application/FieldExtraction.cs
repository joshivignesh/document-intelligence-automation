namespace DocumentIntelligence.Application;

using System.Text.RegularExpressions;
using DocumentIntelligence.Domain;

public static class InvoiceFields
{
    public const string InvoiceNumber = "invoiceNumber";
    public const string Supplier = "supplier";
    public const string InvoiceDate = "invoiceDate";
    public const string TotalAmount = "totalAmount";

    public static readonly IReadOnlyList<string> Required =
        [InvoiceNumber, Supplier, InvoiceDate, TotalAmount];
}

public sealed record ExtractedFieldValue(string Name, string Value, decimal Confidence);

public interface IInvoiceFieldExtractor
{
    IReadOnlyList<ExtractedFieldValue> Extract(string text);
}

public sealed class RuleBasedInvoiceFieldExtractor : IInvoiceFieldExtractor
{
    private const decimal InvoiceNumberConfidence = 0.95m;
    private const decimal SupplierConfidence = 0.90m;
    private const decimal InvoiceDateConfidence = 0.90m;
    private const decimal TotalAmountConfidence = 0.92m;

    private static readonly Regex InvoiceNumberPattern = new(
        @"invoice\s*(?:number|no\.?|#)\s*[:#-]?\s*(?<value>[A-Za-z0-9][A-Za-z0-9\-/]{2,})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SupplierPattern = new(
        @"(?:supplier|vendor|from)\s*[:]\s*(?<value>[^\r\n]{2,80})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex InvoiceDatePattern = new(
        @"(?:invoice\s*date|date)\s*[:]?\s*(?<value>\d{4}-\d{2}-\d{2}|\d{2}/\d{2}/\d{4})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TotalAmountPattern = new(
        @"(?:total(?:\s+amount)?|amount\s+due)\s*[:]?\s*(?:EUR|€|\$|USD)?\s*(?<value>\d[\d.,]*)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public IReadOnlyList<ExtractedFieldValue> Extract(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        var values = new List<ExtractedFieldValue>(4);
        AddMatch(values, InvoiceNumberPattern, InvoiceFields.InvoiceNumber, InvoiceNumberConfidence, text);
        AddMatch(values, SupplierPattern, InvoiceFields.Supplier, SupplierConfidence, text);
        AddMatch(values, InvoiceDatePattern, InvoiceFields.InvoiceDate, InvoiceDateConfidence, text);
        AddMatch(values, TotalAmountPattern, InvoiceFields.TotalAmount, TotalAmountConfidence, text);
        return values;
    }

    private static void AddMatch(
        List<ExtractedFieldValue> values,
        Regex pattern,
        string name,
        decimal confidence,
        string text)
    {
        var match = pattern.Match(text);
        if (match.Success)
            values.Add(new ExtractedFieldValue(name, match.Groups["value"].Value.Trim(), confidence));
    }
}

public interface IInvoiceValidator
{
    ValidationResult Validate(IReadOnlyList<ExtractedFieldValue> fields);
}

public sealed class RequiredFieldValidator : IInvoiceValidator
{
    public const decimal MinimumFieldConfidence = 0.85m;

    private readonly IReadOnlyList<string> _requiredFields;

    public RequiredFieldValidator(IReadOnlyList<string>? requiredFields = null)
    {
        _requiredFields = requiredFields ?? InvoiceFields.Required;
    }

    public ValidationResult Validate(IReadOnlyList<ExtractedFieldValue> fields)
    {
        var found = new HashSet<string>(fields.Select(field => field.Name), StringComparer.OrdinalIgnoreCase);
        var missing = _requiredFields.Where(name => !found.Contains(name)).ToList();
        var lowConfidence = fields
            .Where(field => field.Confidence < MinimumFieldConfidence)
            .Select(field => new FieldIssue(
                field.Name,
                $"Field confidence {field.Confidence:F2} is below the {MinimumFieldConfidence:F2} threshold."))
            .ToList();

        return new ValidationResult(missing.Count == 0 && lowConfidence.Count == 0, missing, lowConfidence);
    }
}
