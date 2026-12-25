using System.Text.Json.Serialization;
using DocumentIntelligence.Application;
using DocumentIntelligence.Domain;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IDocumentClassifier, RuleBasedDocumentClassifier>();
builder.Services.AddSingleton<IDocumentIntakeService, InMemoryDocumentIntakeService>();
builder.Services.AddSingleton<IInvoiceFieldExtractor, RuleBasedInvoiceFieldExtractor>();
builder.Services.AddSingleton<IInvoiceValidator, RequiredFieldValidator>();
builder.Services.AddSingleton<IReviewService, InMemoryReviewService>();
builder.Services.AddHttpClient("model-service");
builder.Services.AddSingleton<IModelAnalysisClient>(services =>
{
    var options = new ModelServiceOptions
    {
        BaseUrl = new Uri(builder.Configuration["ModelService:BaseUrl"] ?? "http://127.0.0.1:8000")
    };
    var http = services.GetRequiredService<IHttpClientFactory>().CreateClient("model-service");
    var primary = new PythonModelAnalysisClient(http, options);
    return new FallbackModelAnalysisClient(primary, new LocalRuleModelAnalysisClient());
});
builder.Services.AddOpenApi();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/documents/model-analysis", async (
    ModelAnalysisRequest request,
    IModelAnalysisClient client) =>
    Results.Ok(await client.AnalyzeAsync(request.Text)));

app.MapPost("/documents/classify", (ClassifyDocumentRequest request, IDocumentClassifier classifier) =>
{
    if (string.IsNullOrWhiteSpace(request.FileName) || string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest(new { error = "fileName and text are required" });

    var result = classifier.Classify(request.FileName, request.Text);
    return Results.Ok(result);
});

app.MapPost("/documents/intake", (DocumentIntakeRequest request, IDocumentIntakeService intake) =>
{
    try
    {
        return Results.Ok(intake.Intake(request));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/documents/extract-fields", (
    ExtractFieldsRequest request,
    IInvoiceFieldExtractor extractor,
    IInvoiceValidator validator) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest(new { error = "text is required" });

    var fields = extractor.Extract(request.Text);
    var validation = validator.Validate(fields);
    return Results.Ok(new { fields, validation });
});

app.MapGet("/documents/review-queue", (IReviewService review) =>
    Results.Ok(review.Queue().Select(document => new
    {
        document.Id,
        document.FileName,
        Status = document.Status.ToString(),
        document.Fields
    })));

app.MapPost("/documents/review-queue", (EnqueueReviewRequest request, IReviewService review) =>
{
    try
    {
        var document = review.Enqueue(request.FileName, request.ContentType);
        return Results.Ok(new { document.Id, Status = document.Status.ToString() });
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/documents/{id:guid}/review", (Guid id, ReviewActionRequest request, IReviewService review) =>
{
    try
    {
        var result = review.Decide(new ReviewDecisionRequest(
            id, request.Action, request.Actor, request.FieldName, request.NewValue, request.Note));
        return Results.Ok(new
        {
            result.DocumentId,
            Status = result.Status.ToString(),
            result.Fields,
            result.Events
        });
    }
    catch (KeyNotFoundException exception)
    {
        return Results.NotFound(new { error = exception.Message });
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.Run();

public sealed record ClassifyDocumentRequest(string FileName, string Text);

public sealed record ExtractFieldsRequest(string Text);

public sealed record EnqueueReviewRequest(string FileName, string ContentType);

public sealed record ReviewActionRequest(
    ReviewAction Action,
    string Actor,
    string? FieldName = null,
    string? NewValue = null,
    string? Note = null);
