namespace TripPlannerV1.Services;

public sealed record TripPlanDraft
{
    public int SchemaVersion { get; init; }
    public string Summary { get; init; } = string.Empty;
    public List<TripPlanDay>? Days { get; init; }
    public TripPlanCostEstimate? Costs { get; init; }
    public List<string>? Assumptions { get; init; }
    public List<string>? SourceReferences { get; init; }
}

public sealed class TripPlanDay
{
    public int DayNumber { get; init; }
    public string Theme { get; init; } = string.Empty;
    public List<string> Activities { get; init; } = new();
}

public sealed class TripPlanCostEstimate
{
    public decimal? Flights { get; init; }
    public decimal? Accommodation { get; init; }
    public decimal? Food { get; init; }
    public decimal? LocalTransport { get; init; }
    public decimal? Activities { get; init; }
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
    IReadOnlyList<string> Assumptions,
    IReadOnlyList<TravelFact> Sources,
    string Currency,
    TripPlanCostBreakdown Costs);

public sealed record TripPlanParseResult(ValidatedTripPlan? Plan, string? Error)
{
    public bool Success => Plan is not null;

    public static TripPlanParseResult Ok(ValidatedTripPlan plan) => new(plan, null);
    public static TripPlanParseResult Fail(string error) => new(null, error);
}
