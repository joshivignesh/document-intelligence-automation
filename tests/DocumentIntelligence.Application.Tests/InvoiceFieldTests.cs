using DocumentIntelligence.Application;
using DocumentIntelligence.Domain;

namespace DocumentIntelligence.Application.Tests;

public sealed class InvoiceFieldTests
{
    private const string CompleteInvoice =
        """
        Invoice number: INV-2026-0042
        Supplier: Northwind Trading BV
        Invoice Date: 2026-12-19
        Total amount: EUR 1250.00
        """;

    private readonly IInvoiceFieldExtractor _extractor = new RuleBasedInvoiceFieldExtractor();
    private readonly IInvoiceValidator _validator = new RequiredFieldValidator();

    [Fact]
    public void ExtractorReadsRequiredInvoiceFields()
    {
        var fields = _extractor.Extract(CompleteInvoice);

        Assert.Equal(4, fields.Count);
        Assert.Contains(fields, field => field.Name == InvoiceFields.InvoiceNumber && field.Value == "INV-2026-0042");
        Assert.Contains(fields, field => field.Name == InvoiceFields.Supplier && field.Value == "Northwind Trading BV");
        Assert.Contains(fields, field => field.Name == InvoiceFields.InvoiceDate && field.Value == "2026-12-19");
        Assert.Contains(fields, field => field.Name == InvoiceFields.TotalAmount && field.Value == "1250.00");
    }

    [Fact]
    public void ExtractorReturnsNoFieldsForBlankText()
    {
        Assert.Empty(_extractor.Extract("   "));
    }

    [Fact]
    public void ExtractorAssignsConfidencePerField()
    {
        var fields = _extractor.Extract(CompleteInvoice);

        Assert.All(fields, field => Assert.InRange(field.Confidence, 0m, 1m));
        Assert.Equal(0.95m, fields.Single(field => field.Name == InvoiceFields.InvoiceNumber).Confidence);
        Assert.Equal(0.92m, fields.Single(field => field.Name == InvoiceFields.TotalAmount).Confidence);
    }

    [Fact]
    public void CompleteInvoicePassesValidation()
    {
        var fields = _extractor.Extract(CompleteInvoice);

        var result = _validator.Validate(fields);

        Assert.True(result.IsValid);
        Assert.Empty(result.MissingFields);
        Assert.Empty(result.LowConfidenceFields);
    }

    [Fact]
    public void ValidatorReportsMissingRequiredFields()
    {
        var fields = _extractor.Extract("Invoice number: INV-100\nSupplier: Acme BV\n");

        var result = _validator.Validate(fields);

        Assert.False(result.IsValid);
        Assert.Contains(InvoiceFields.InvoiceDate, result.MissingFields);
        Assert.Contains(InvoiceFields.TotalAmount, result.MissingFields);
    }

    [Fact]
    public void ValidatorFlagsLowConfidenceFields()
    {
        var fields = new[]
        {
            new ExtractedFieldValue(InvoiceFields.InvoiceNumber, "INV-1", 0.55m),
            new ExtractedFieldValue(InvoiceFields.Supplier, "Acme", 0.95m),
            new ExtractedFieldValue(InvoiceFields.InvoiceDate, "2026-01-01", 0.95m),
            new ExtractedFieldValue(InvoiceFields.TotalAmount, "10.00", 0.95m)
        };

        var result = _validator.Validate(fields);

        Assert.False(result.IsValid);
        Assert.Empty(result.MissingFields);
        var issue = Assert.Single(result.LowConfidenceFields);
        Assert.Equal(InvoiceFields.InvoiceNumber, issue.Field);
    }
}
