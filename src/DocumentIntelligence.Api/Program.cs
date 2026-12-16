using DocumentIntelligence.Application;
using DocumentIntelligence.Domain;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IDocumentClassifier, RuleBasedDocumentClassifier>();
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

app.Run();

public sealed record ClassifyDocumentRequest(string FileName, string Text);
