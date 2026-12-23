using DocumentIntelligence.Application;
using DocumentIntelligence.Domain;

namespace DocumentIntelligence.Application.Tests;

public class ReviewServiceTests
{
    [Fact]
    public void Enqueue_adds_document_to_review_queue()
    {
        var service = new InMemoryReviewService();

        var document = service.Enqueue("invoice.pdf", "application/pdf");

        Assert.Equal(DocumentStatus.NeedsReview, document.Status);
        var queued = Assert.Single(service.Queue());
        Assert.Equal(document.Id, queued.Id);
    }

    [Fact]
    public void Approve_records_audit_event_and_removes_document_from_queue()
    {
        var service = new InMemoryReviewService();
        var document = service.Enqueue("invoice.pdf", "application/pdf");

        var result = service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Approve, "reviewer@example.com", Note: "All fields verified."));

        Assert.Equal(DocumentStatus.Approved, result.Status);
        Assert.Empty(service.Queue());
        var audit = Assert.Single(result.Events);
        Assert.Equal(ReviewAction.Approve, audit.Action);
        Assert.Equal("reviewer@example.com", audit.Actor);
        Assert.Equal("All fields verified.", audit.Note);
    }

    [Fact]
    public void Reject_requires_a_note_and_records_the_reason()
    {
        var service = new InMemoryReviewService();
        var document = service.Enqueue("invoice.pdf", "application/pdf");

        Assert.Throws<ArgumentException>(() => service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Reject, "reviewer@example.com")));

        var result = service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Reject, "reviewer@example.com", Note: "Supplier field is unreadable."));

        Assert.Equal(DocumentStatus.Rejected, result.Status);
        Assert.Equal(ReviewAction.Reject, Assert.Single(result.Events).Action);
        Assert.Equal("Supplier field is unreadable.", result.Events[0].Note);
    }

    [Fact]
    public void Edit_upserts_field_with_human_confidence_and_records_old_value()
    {
        var service = new InMemoryReviewService();
        var document = service.Enqueue("invoice.pdf", "application/pdf");
        document.AddField("supplier", "Old Supplier", 0.80m);

        var result = service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Edit, "reviewer@example.com",
            FieldName: "supplier", NewValue: "Correct Supplier"));

        Assert.Equal(DocumentStatus.NeedsReview, result.Status);
        var field = Assert.Single(result.Fields);
        Assert.Equal("Correct Supplier", field.Value);
        Assert.Equal(InMemoryReviewService.HumanFieldConfidence, field.Confidence);
        var audit = Assert.Single(result.Events);
        Assert.Equal("Old Supplier", audit.OldValue);
        Assert.Equal("Correct Supplier", audit.NewValue);
    }

    [Fact]
    public void Edit_adds_a_missing_field_without_discarding_existing_fields()
    {
        var service = new InMemoryReviewService();
        var document = service.Enqueue("invoice.pdf", "application/pdf");
        document.AddField("invoiceNumber", "INV-100", 0.95m);

        var result = service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Edit, "reviewer@example.com",
            FieldName: "supplier", NewValue: "New Supplier"));

        Assert.Equal(2, result.Fields.Count);
        Assert.Null(result.Events[0].OldValue);
        Assert.Equal("New Supplier", result.Events[0].NewValue);
    }

    [Fact]
    public void Decide_rejects_unknown_documents_and_invalid_reviewers()
    {
        var service = new InMemoryReviewService();
        var document = service.Enqueue("invoice.pdf", "application/pdf");

        Assert.Throws<KeyNotFoundException>(() => service.Decide(new ReviewDecisionRequest(
            Guid.NewGuid(), ReviewAction.Approve, "reviewer@example.com")));
        Assert.Throws<ArgumentException>(() => service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Approve, " ")));
    }

    [Fact]
    public void Decide_rejects_second_decision_and_keeps_append_only_audit_trail()
    {
        var service = new InMemoryReviewService();
        var document = service.Enqueue("invoice.pdf", "application/pdf");

        service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Edit, "reviewer@example.com",
            FieldName: "supplier", NewValue: "New Supplier"));
        service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Approve, "lead@example.com"));

        Assert.Throws<InvalidOperationException>(() => service.Decide(new ReviewDecisionRequest(
            document.Id, ReviewAction.Reject, "reviewer@example.com", Note: "Too late.")));

        var events = service.Events(document.Id);
        Assert.Equal(2, events.Count);
        Assert.Equal(ReviewAction.Edit, events[0].Action);
        Assert.Equal(ReviewAction.Approve, events[1].Action);
        Assert.Empty(service.Queue());
    }
}
