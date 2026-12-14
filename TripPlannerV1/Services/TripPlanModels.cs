namespace TripPlannerV1.Services;

public sealed record TripPlanDraft
{
    public int SchemaVersion { get; init; }
    public string Summary { get; init; } = string.Empty;
    public List<TripPlanDay>? Days { get; init; }
    public List<TripPlanLocalTip>? LocalTips { get; init; }
    public TripPlanCostEstimate? Costs { get; init; }
    public List<string>? Assumptions { get; init; }
    public List<string>? SourceReferences { get; init; }
}

public sealed record TripPlanLocalTip
{
    public string Category { get; init; } = string.Empty;
    public string Suggestion { get; init; } = string.Empty;
    public string? Location { get; init; }
}

public sealed record TripPlanDay
{
    public int DayNumber { get; init; }
    public string Theme { get; init; } = string.Empty;
    public List<TripPlanActivity> Activities { get; init; } = new();
}

public sealed record TripPlanActivity
{
    public string Description { get; init; } = string.Empty;
    public string? Location { get; init; }
    public string? StartTime { get; init; }
    public int? DurationMinutes { get; init; }
    public int? TravelTimeMinutes { get; init; }
    public decimal? EstimatedCost { get; init; }
}

public sealed record TripPlanCostEstimate
{
    public decimal? Flights { get; init; }
    public decimal? Accommodation { get; init; }
    public decimal? Food { get; init; }
    public decimal? LocalTransport { get; init; }
}

public sealed record TripPlanCostBreakdown(
    decimal? Flights,
    decimal? Accommodation,
    decimal? Food,
    decimal? LocalTransport,
    decimal? Activities,
    decimal? Subtotal,
    decimal? Buffer,
    decimal? Total,
    bool? WithinBudget);

public sealed record ValidatedTripPlan(
    string Summary,
    IReadOnlyList<TripPlanDay> Days,
    IReadOnlyList<TripPlanLocalTip> LocalTips,
    IReadOnlyList<string> Assumptions,
    IReadOnlyList<TravelFact> Sources,
    string Currency,
    TripPlanCostBreakdown Costs);

public sealed record TripPlanParseResult(ValidatedTripPlan? Plan, string? Error, TripPlanDraft? Draft = null)
{
    public bool Success => Plan is not null;

    public static TripPlanParseResult Ok(ValidatedTripPlan plan, TripPlanDraft draft) => new(plan, null, draft);
    public static TripPlanParseResult Fail(string error) => new(null, error);
}
