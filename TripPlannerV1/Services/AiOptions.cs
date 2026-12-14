using System.ComponentModel.DataAnnotations;

namespace TripPlannerV1.Services;

/// <summary>
/// Configuration for the LLM provider. Bind from the "Ai" config section.
/// Example (appsettings.json / user secrets):
///   "Ai": {
///     "Provider": "OpenAI",      // or "Anthropic"
///     "ApiKey":   "sk-...",
///     "Model":    "gpt-4o-mini"  // or e.g. "claude-3-5-sonnet-latest"
///   }
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public string Provider { get; set; } = "OpenAI";
    public string? ApiKey { get; set; }
    public string? Model { get; set; }

    /// <summary>Maximum tokens for the model response. Anthropic requires this; OpenAI caps optional.</summary>
    [Range(256, 4096)]
    public int MaxTokens { get; set; } = 4096;

    [Range(1024, 30000)]
    public int MaxPromptCharacters { get; set; } = 30000;

    /// <summary>Sampling temperature (0.0 - 2.0). Lower = more deterministic.</summary>
    [Range(0, 2)]
    public double Temperature { get; set; } = 0.7;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(Provider);
}
