using DocumentIntelligence.Application;
using DocumentIntelligence.Domain;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IDocumentClassifier, RuleBasedDocumentClassifier>();
builder.Services.AddSingleton<IDocumentIntakeService, InMemoryDocumentIntakeService>();
builder.Services.AddOpenApi();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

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

app.Run();

public sealed record ClassifyDocumentRequest(string FileName, string Text);
