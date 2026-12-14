using System.Text.Json;
using TripPlannerV1.Services;
using Xunit;

namespace TripPlannerV1.Tests;

public sealed class TripPlanEditorTests
{
    [Fact]
    public void Apply_ReplaceClearsOldTimingLocationAndCost()
    {
        var result = TripPlanEditor.Apply(Draft(), "replace", 0, 0, "Visit a garden.");

        Assert.True(result.Success);
        var activity = result.Draft!.Days![0].Activities[0];
        Assert.Equal("Visit a garden.", activity.Description);
        Assert.Null(activity.Location);
        Assert.Null(activity.StartTime);
        Assert.Null(activity.DurationMinutes);
        Assert.Null(activity.TravelTimeMinutes);
        Assert.Null(activity.EstimatedCost);
    }

    [Fact]
    public void Apply_MoveUpChangesOrderAndKeepsActivityDetails()
    {
        var result = TripPlanEditor.Apply(Draft(), "move-up", 0, 1);

        Assert.True(result.Success);
        var activities = result.Draft!.Days![0].Activities;
        Assert.Equal("Second activity.", activities[0].Description);
        Assert.Equal(20m, activities[0].EstimatedCost);
        Assert.Equal("First activity.", activities[1].Description);
    }

    [Fact]
    public void Apply_RemoveRecalculatesActivityCostFromRemainingItems()
    {
        var result = TripPlanEditor.Apply(Draft(), "remove", 0, 0);

        Assert.True(result.Success);
        var parsed = new TripPlanParser().Parse(
            JsonSerializer.Serialize(result.Draft),
            expectedDays: 1,
            budget: 50m,
            currency: "USD",
            trustedFacts: Array.Empty<TravelFact>());

        Assert.True(parsed.Success);
        Assert.Equal(20m, parsed.Plan!.Costs.Activities);
        Assert.Equal(66m, parsed.Plan.Costs.Total);
    }

    [Fact]
    public void Apply_CannotRemoveTheOnlyActivityInADay()
    {
        var draft = Draft() with
        {
            Days = new List<TripPlanDay>
            {
                new()
                {
                    DayNumber = 1,
                    Theme = "City center",
                    Activities = new List<TripPlanActivity>
                    {
                        new() { Description = "Only activity.", EstimatedCost = 10m },
                    },
                },
            },
        };

        var result = TripPlanEditor.Apply(draft, "remove", 0, 0);

        Assert.False(result.Success);
        Assert.Contains("last activity", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    private static TripPlanDraft Draft() => new()
    {
        SchemaVersion = 2,
        Summary = "An editable trip plan.",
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
                        Description = "First activity.",
                        Location = "Museum",
                        StartTime = "09:00",
                        DurationMinutes = 90,
                        TravelTimeMinutes = 10,
                        EstimatedCost = 10m,
                    },
                    new()
                    {
                        Description = "Second activity.",
                        Location = "Park",
                        StartTime = "12:00",
                        DurationMinutes = 60,
                        TravelTimeMinutes = 20,
                        EstimatedCost = 20m,
                    },
                },
            },
        },
        Costs = new TripPlanCostEstimate
        {
            Flights = 10m,
            Accommodation = 10m,
            Food = 10m,
            LocalTransport = 10m,
        },
        Assumptions = new List<string>(),
        SourceReferences = new List<string>(),
    };
}
