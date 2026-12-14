using System.Text.Json;
using TripPlannerV1.Services;
using Xunit;

namespace TripPlannerV1.Tests;

public sealed class TripPlanParserTests
{
    private readonly TripPlanParser _parser = new();

    [Fact]
    public void Parse_CalculatesGroupTotalAndTenPercentBuffer()
    {
        var result = _parser.Parse(
            Serialize(Draft()),
            expectedDays: 1,
            budget: 110m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.True(result.Success);
        Assert.Equal(100m, result.Plan!.Costs.Subtotal);
        Assert.Equal(10m, result.Plan.Costs.Buffer);
        Assert.Equal(110m, result.Plan.Costs.Total);
        Assert.True(result.Plan.Costs.WithinBudget);
    }

    [Fact]
    public void Parse_MarksOverBudgetPlanInfeasible()
    {
        var result = _parser.Parse(
            Serialize(Draft()),
            expectedDays: 1,
            budget: 109m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.True(result.Success);
        Assert.False(result.Plan!.Costs.WithinBudget);
    }

    [Fact]
    public void Parse_ReturnsDestinationSpecificLocalGuideTips()
    {
        var draft = Draft() with
        {
            LocalTips = new List<TripPlanLocalTip>
            {
                new()
                {
                    Category = "Eat",
                    Suggestion = "Try the small neighborhood lunch counter and order the daily special.",
                    Location = "Old market district",
                },
                new()
                {
                    Category = "Shop",
                    Suggestion = "Browse the morning market before the tour buses arrive.",
                    Location = "Central Market",
                },
            },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.True(result.Success);
        Assert.Equal(2, result.Plan!.LocalTips.Count);
        Assert.Contains(result.Plan.LocalTips, tip => tip.Category == "Eat");
        Assert.Contains(result.Plan.LocalTips, tip => tip.Category == "Shop");
    }

    [Fact]
    public void Parse_RejectsIncompleteDayCount()
    {
        var result = _parser.Parse(
            Serialize(Draft()),
            expectedDays: 2,
            budget: 200m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.False(result.Success);
        Assert.Contains("requested number", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_RejectsUnresolvedSourceReferences()
    {
        var draft = Draft() with
        {
            SourceReferences = new List<string> { "made-up-source" },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.False(result.Success);
        Assert.Contains("could not be verified", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_ResolvesAndReturnsTrustedSourceFacts()
    {
        var fact = new TravelFact(
            "opening-hours-1",
            "Opening hours",
            "The public garden opens at 9am.",
            "Official site",
            "https://example.test/garden",
            DateTimeOffset.UtcNow);
        var draft = Draft() with
        {
            SourceReferences = new List<string> { fact.Id },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: new[] { fact });

        Assert.True(result.Success);
        Assert.Equal(fact, Assert.Single(result.Plan!.Sources));
    }

    [Fact]
    public void Parse_RejectsNonHttpTrustedSourceUrls()
    {
        var fact = new TravelFact(
            "unsafe-link",
            "Opening hours",
            "The public garden opens at 9am.",
            "Untrusted",
            "javascript:alert(1)",
            DateTimeOffset.UtcNow);
        var draft = Draft() with
        {
            SourceReferences = new List<string> { fact.Id },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: new[] { fact });

        Assert.False(result.Success);
        Assert.Contains("source link", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_DoesNotClaimBudgetFitWhenACategoryIsUnknown()
    {
        var draft = Draft() with
        {
            Costs = new TripPlanCostEstimate
            {
                Flights = null,
                Accommodation = 20m,
                Food = 20m,
                LocalTransport = 10m,
            },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.True(result.Success);
        Assert.Null(result.Plan!.Costs.Total);
        Assert.Null(result.Plan.Costs.WithinBudget);
    }

    [Fact]
    public void Parse_RejectsZeroTotalEstimate()
    {
        var draft = Draft() with
        {
            Costs = new TripPlanCostEstimate
            {
                Flights = 0m,
                Accommodation = 0m,
                Food = 0m,
                LocalTransport = 0m,
            },
            Days = new List<TripPlanDay>
            {
                Draft().Days![0] with
                {
                    Activities = new List<TripPlanActivity>
                    {
                        new() { Description = "Visit a public museum.", EstimatedCost = 0m },
                    },
                },
            },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.False(result.Success);
        Assert.Contains("usable cost estimate", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_RejectsInvalidActivityTime()
    {
        var draft = Draft() with
        {
            Days = new List<TripPlanDay>
            {
                Draft().Days![0] with
                {
                    Activities = new List<TripPlanActivity>
                    {
                        new()
                        {
                            Description = "Visit a public museum.",
                            StartTime = "25:90",
                            EstimatedCost = 20m,
                        },
                    },
                },
            },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.False(result.Success);
        Assert.Contains("invalid itinerary day", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_LeavesActivityTotalUnknownWhenAnActivityCostIsUnknown()
    {
        var draft = Draft() with
        {
            Days = new List<TripPlanDay>
            {
                Draft().Days![0] with
                {
                    Activities = new List<TripPlanActivity>
                    {
                        new() { Description = "Visit a public museum.", EstimatedCost = null },
                    },
                },
            },
        };

        var result = _parser.Parse(
            Serialize(draft),
            expectedDays: 1,
            budget: 200m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.True(result.Success);
        Assert.Null(result.Plan!.Costs.Activities);
        Assert.Null(result.Plan.Costs.Total);
        Assert.Null(result.Plan.Costs.WithinBudget);
    }

    private static TripPlanDraft Draft() => new()
    {
        SchemaVersion = 2,
        Summary = "A short, estimated trip plan.",
        Days = new List<TripPlanDay>
        {
            new()
            {
                DayNumber = 1,
                Theme = "City center",
                Activities = new List<TripPlanActivity>
                {
                    new()
                    {
                        Description = "Visit a public museum.",
                        Location = "City center",
                        StartTime = "09:00",
                        DurationMinutes = 90,
                        TravelTimeMinutes = 15,
                        EstimatedCost = 20m,
                    },
                },
            },
        },
        Costs = new TripPlanCostEstimate
        {
            Flights = 20m,
            Accommodation = 30m,
            Food = 20m,
            LocalTransport = 10m,
        },
        Assumptions = new List<string> { "All costs cover the full party." },
        SourceReferences = new List<string>(),
    };

    private static string Serialize(TripPlanDraft draft) => JsonSerializer.Serialize(draft);
}
