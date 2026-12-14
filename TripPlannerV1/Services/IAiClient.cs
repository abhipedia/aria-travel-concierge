namespace TripPlannerV1.Services;

public interface IAiClient
{
    /// <summary>
    /// Sends the prompt to the configured LLM and returns generated content and usage metadata.
    /// Provider errors are returned as user-safe failures; caller cancellation is propagated.
    /// </summary>
    Task<AiCompletionResult> CompleteAsync(string prompt, CancellationToken cancellationToken = default);
}

public sealed record AiCompletionResult(
    bool Success,
    string? Content,
    string? Error,
    string? Provider,
    string? Model,
    int? InputTokens,
    int? OutputTokens)
{
    public static AiCompletionResult NotConfigured() =>
        new(false, null, "AI planning is temporarily unavailable because no provider is configured.", null, null, null, null);

    public static AiCompletionResult Ok(string content, string provider, string model, int? inputTokens, int? outputTokens) =>
        new(true, content, null, provider, model, inputTokens, outputTokens);

    public static AiCompletionResult Fail(
        string error,
        string provider,
        string? model,
        int? inputTokens = null,
        int? outputTokens = null) =>
        new(false, null, error, provider, model, inputTokens, outputTokens);
}
