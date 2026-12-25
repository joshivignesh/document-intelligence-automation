using System.Net;
using System.Text;
using DocumentIntelligence.Application;
using Xunit;

namespace DocumentIntelligence.Application.Tests;

public class ModelServiceTests
{
    [Fact]
    public async Task Returns_result_on_first_success()
    {
        var handler = new StubHandler((_, _) => Json(
            "{\"label\":\"invoice\",\"confidence\":0.91,\"flags\":[\"paid\"]}"));

        var result = await Client(handler).AnalyzeAsync("Invoice total due 1200 EUR");

        Assert.Equal("invoice", result.Label);
        Assert.Equal(0.91, result.Confidence);
        Assert.Equal(["paid"], result.Flags);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Retries_transient_server_error()
    {
        var handler = new StubHandler((_, call) => call == 1
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : Json("{\"label\":\"invoice\",\"confidence\":0.8,\"flags\":[]}"));

        var result = await Client(handler).AnalyzeAsync("Invoice 1200 EUR");

        Assert.Equal("invoice", result.Label);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task Stops_after_configured_attempts()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        await Assert.ThrowsAsync<ModelServiceException>(
            () => Client(handler, attempts: 2).AnalyzeAsync("Invoice 1200 EUR"));

        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task Does_not_retry_client_error()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.BadRequest));

        await Assert.ThrowsAsync<ModelServiceException>(
            () => Client(handler).AnalyzeAsync("Invoice 1200 EUR"));

        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Fallback_uses_local_rule_after_repeated_failure()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var fallback = new FallbackModelAnalysisClient(
            Client(handler, attempts: 2),
            new LocalRuleModelAnalysisClient());

        var result = await fallback.AnalyzeAsync("Invoice 1200 EUR");

        Assert.Equal("invoice", result.Label);
        Assert.Equal(0.60, result.Confidence);
        Assert.Contains("local-rule-fallback", result.Flags);
    }

    [Fact]
    public async Task Fallback_uses_local_rule_after_timeout()
    {
        var handler = new StubHandler((_, _) => throw new TaskCanceledException());
        var fallback = new FallbackModelAnalysisClient(
            Client(handler, attempts: 2),
            new LocalRuleModelAnalysisClient());

        var result = await fallback.AnalyzeAsync("Invoice 1200 EUR");

        Assert.Equal("invoice", result.Label);
        Assert.Equal(2, handler.Calls);
    }

    private static PythonModelAnalysisClient Client(StubHandler handler, int attempts = 3) =>
        new(new HttpClient(handler), new ModelServiceOptions
        {
            MaxAttempts = attempts,
            RetryDelayMilliseconds = 1,
            TimeoutSeconds = 1
        });

    private static HttpResponseMessage Json(
        string body,
        HttpStatusCode status = HttpStatusCode.OK) =>
        new(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

    private sealed class StubHandler(Func<HttpRequestMessage, int, HttpResponseMessage> respond)
        : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(respond(request, Calls));
        }
    }
}
