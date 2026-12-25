using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace DocumentIntelligence.Application;

public sealed record ModelServiceOptions
{
    public Uri BaseUrl { get; init; } = new("http://127.0.0.1:8000");
    public int TimeoutSeconds { get; init; } = 5;
    public int MaxAttempts { get; init; } = 3;
    public int RetryDelayMilliseconds { get; init; } = 200;
}

public sealed record ModelAnalysisRequest(string Text);

public sealed record ModelAnalysisResult(
    string Label,
    double Confidence,
    IReadOnlyList<string> Flags);

public sealed class ModelServiceException(string message, Exception? inner = null)
    : Exception(message, inner);

public interface IModelAnalysisClient
{
    Task<ModelAnalysisResult> AnalyzeAsync(string text, CancellationToken cancellationToken = default);
}

internal sealed record PythonAnalysisPayload(
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("confidence")] double Confidence,
    [property: JsonPropertyName("flags")] string[]? Flags);

/// <summary>
/// HTTP client for the Python model-service contract. Retries only transient
/// failures (429, 5xx, timeouts, connection errors); never calls a paid model.
/// </summary>
public sealed class PythonModelAnalysisClient(HttpClient http, ModelServiceOptions options)
    : IModelAnalysisClient
{
    public async Task<ModelAnalysisResult> AnalyzeAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Text is required.", nameof(text));

        var uri = new Uri(options.BaseUrl, "analyze");
        var attempts = Math.Max(1, options.MaxAttempts);
        ModelServiceException? lastFailure = null;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds)));

            try
            {
                using var response = await http.PostAsJsonAsync(uri, new { text }, timeout.Token);

                if (IsTransient(response.StatusCode))
                {
                    lastFailure = new ModelServiceException(
                        $"Model service returned HTTP {(int)response.StatusCode}.");
                    if (attempt < attempts)
                    {
                        await Task.Delay(Delay(attempt), cancellationToken);
                        continue;
                    }

                    break;
                }

                if (!response.IsSuccessStatusCode)
                    throw new ModelServiceException(
                        $"Model service returned HTTP {(int)response.StatusCode}.");

                var payload = await response.Content.ReadFromJsonAsync<PythonAnalysisPayload>(
                    cancellationToken: timeout.Token);
                if (payload is null || string.IsNullOrWhiteSpace(payload.Label))
                    throw new ModelServiceException("Model service returned an empty label.");

                return new ModelAnalysisResult(payload.Label, payload.Confidence, payload.Flags ?? []);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastFailure = new ModelServiceException("Model service request timed out.");
            }
            catch (HttpRequestException exception)
            {
                lastFailure = new ModelServiceException("Model service connection failed.", exception);
            }

            if (attempt < attempts)
                await Task.Delay(Delay(attempt), cancellationToken);
        }

        throw lastFailure ?? new ModelServiceException("Model service request failed.");
    }

    private static bool IsTransient(HttpStatusCode status) =>
        status == HttpStatusCode.TooManyRequests || (int)status >= 500;

    private TimeSpan Delay(int attempt) =>
        TimeSpan.FromMilliseconds(options.RetryDelayMilliseconds * attempt);
}

/// <summary>
/// Deterministic fallback so the rest of the pipeline runs without a Python service.
/// </summary>
public sealed class LocalRuleModelAnalysisClient : IModelAnalysisClient
{
    public Task<ModelAnalysisResult> AnalyzeAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var label = text.Contains("invoice", StringComparison.OrdinalIgnoreCase)
            ? "invoice"
            : "unknown";
        return Task.FromResult(new ModelAnalysisResult(label, 0.60, ["local-rule-fallback"]));
    }
}

public sealed class FallbackModelAnalysisClient(
    IModelAnalysisClient primary,
    IModelAnalysisClient fallback) : IModelAnalysisClient
{
    public async Task<ModelAnalysisResult> AnalyzeAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await primary.AnalyzeAsync(text, cancellationToken);
        }
        catch (ModelServiceException)
        {
            return await fallback.AnalyzeAsync(text, cancellationToken);
        }
    }
}
