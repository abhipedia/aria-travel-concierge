using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TripPlannerV1.Services;
using Xunit;

namespace TripPlannerV1.Tests;

public sealed class AiClientTests
{
    [Fact]
    public async Task CompleteAsync_RejectsTruncatedOpenAiOutputAndReturnsUsage()
    {
        using var client = CreateClient(
            "OpenAI",
            "sk-" + new string('a', 30),
            """{"choices":[{"finish_reason":"length","message":{"content":"partial"}}],"usage":{"prompt_tokens":12,"completion_tokens":4096}}""");

        var result = await client.CompleteAsync("plan");

        Assert.False(result.Success);
        Assert.Contains("response limit", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(12, result.InputTokens);
        Assert.Equal(4096, result.OutputTokens);
    }

    [Fact]
    public async Task CompleteAsync_RejectsTruncatedAnthropicOutputAndReturnsUsage()
    {
        using var client = CreateClient(
            "Anthropic",
            "sk-ant-" + new string('a', 30),
            """{"content":[{"type":"text","text":"partial"}],"stop_reason":"max_tokens","usage":{"input_tokens":15,"output_tokens":4096}}""");

        var result = await client.CompleteAsync("plan");

        Assert.False(result.Success);
        Assert.Contains("response limit", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(15, result.InputTokens);
        Assert.Equal(4096, result.OutputTokens);
    }

    [Fact]
    public async Task CompleteAsync_RejectsOversizedPromptBeforeCallingProvider()
    {
        var handler = new StubHandler("{}");
        using var client = CreateClient("OpenAI", "sk-" + new string('a', 30), handler);

        var result = await client.CompleteAsync(new string('x', 30_001));

        Assert.False(result.Success);
        Assert.Contains("too long", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, handler.RequestCount);
    }

    private static TestClient CreateClient(string provider, string apiKey, string response) =>
        CreateClient(provider, apiKey, new StubHandler(response));

    private static TestClient CreateClient(string provider, string apiKey, StubHandler handler)
    {
        var http = new HttpClient(handler);
        var options = Options.Create(new AiOptions
        {
            Provider = provider,
            ApiKey = apiKey,
            Model = "test-model",
            MaxTokens = 4096,
            MaxPromptCharacters = 30000,
        });

        return new TestClient(new AiClient(http, options, NullLogger<AiClient>.Instance), http);
    }

    private sealed class TestClient(AiClient client, HttpClient http) : IDisposable
    {
        public Task<AiCompletionResult> CompleteAsync(string prompt) => client.CompleteAsync(prompt);

        public void Dispose() => http.Dispose();
    }

    private sealed class StubHandler(string responseBody) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody),
            });
        }
    }
}
