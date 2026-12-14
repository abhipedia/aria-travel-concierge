using System.Text.Json;
using System.Globalization;

namespace TripPlannerV1.Services;

public interface ITripPlanParser
{
    TripPlanParseResult Parse(
        string content,
        int expectedDays,
        decimal budget,
        string currency,
        IReadOnlyList<TravelFact> trustedFacts);
}

public sealed class TripPlanParser : ITripPlanParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public TripPlanParseResult Parse(
        string content,
        int expectedDays,
        decimal budget,
        string currency,
        IReadOnlyList<TravelFact> trustedFacts)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return TripPlanParseResult.Fail("The AI provider returned an empty plan.");
        }

        TripPlanDraft? draft;
        try
        {
            draft = JsonSerializer.Deserialize<TripPlanDraft>(StripJsonFence(content), JsonOptions);
        }
        catch (JsonException)
        {
            return TripPlanParseResult.Fail("The AI response was not valid structured plan data. Please try again.");
        }

        if (draft is null || draft.SchemaVersion != 2)
        {
            return TripPlanParseResult.Fail("The AI response used an unsupported plan format. Please try again.");
        }

        if (string.IsNullOrWhiteSpace(draft.Summary) || draft.Summary.Length > 1_000)
        {
            return TripPlanParseResult.Fail("The AI response did not include a valid trip summary. Please try again.");
        }

        var days = draft.Days;
        if (expectedDays is < 1 or > 180 || days is null || days.Count != expectedDays)
        {
            return TripPlanParseResult.Fail("The AI response did not include the requested number of complete days. Try a shorter trip.");
        }

        for (var index = 0; index < days.Count; index++)
        {
            var day = days[index];
            if (day is null ||
                day.DayNumber != index + 1 ||
                string.IsNullOrWhiteSpace(day.Theme) ||
                day.Theme.Length > 160 ||
                day.Activities is null ||
                day.Activities.Count is < 1 or > 3 ||
                day.Activities.Any(activity =>
                    activity is null ||
                    string.IsNullOrWhiteSpace(activity.Description) ||
                    activity.Description.Length > 300 ||
                    activity.Location?.Length > 120 ||
                    (activity.StartTime is not null &&
                     !TimeOnly.TryParseExact(
                         activity.StartTime,
                         "HH:mm",
                         CultureInfo.InvariantCulture,
                         DateTimeStyles.None,
                         out _)) ||
                    activity.DurationMinutes is < 1 or > 720 ||
                    activity.TravelTimeMinutes is < 0 or > 720 ||
                    activity.EstimatedCost < 0))
            {
                return TripPlanParseResult.Fail("The AI response included an incomplete or invalid itinerary day. Please try again.");
            }
        }

        var assumptions = draft.Assumptions;
        if (assumptions is null ||
            assumptions.Count > 20 ||
            assumptions.Any(item => string.IsNullOrWhiteSpace(item) || item.Length > 500))
        {
            return TripPlanParseResult.Fail("The AI response included invalid cost or travel assumptions. Please try again.");
        }

        if (draft.Costs is null)
        {
            return TripPlanParseResult.Fail("The AI response did not include a cost estimate. Please try again.");
        }

        var localTips = new List<TripPlanLocalTip>();
        if (draft.LocalTips is not null)
        {
            if (draft.LocalTips.Count > 12 ||
                draft.LocalTips.Any(tip =>
                    tip is null ||
                    string.IsNullOrWhiteSpace(tip.Category) ||
                    tip.Category.Length > 40 ||
                    string.IsNullOrWhiteSpace(tip.Suggestion) ||
                    tip.Suggestion.Length > 500 ||
                    tip.Location?.Length > 120))
            {
                return TripPlanParseResult.Fail("The AI response included invalid local-guide tips.");
            }

            localTips.AddRange(draft.LocalTips.Select(tip => tip with
            {
                Category = tip.Category.Trim(),
                Suggestion = tip.Suggestion.Trim(),
                Location = string.IsNullOrWhiteSpace(tip.Location) ? null : tip.Location.Trim(),
            }));
        }

        var sourceReferences = draft.SourceReferences;
        if (sourceReferences is null)
        {
            return TripPlanParseResult.Fail("The AI response included invalid source references. Please try again.");
        }

        var knownFacts = new Dictionary<string, TravelFact>(StringComparer.Ordinal);
        foreach (var fact in trustedFacts)
        {
            if (fact is null ||
                string.IsNullOrWhiteSpace(fact.Id) ||
                !knownFacts.TryAdd(fact.Id, fact))
            {
                return TripPlanParseResult.Fail("The configured travel-data source returned invalid fact identifiers.");
            }
        }

        if (sourceReferences.Any(id => string.IsNullOrWhiteSpace(id) || !knownFacts.ContainsKey(id)) ||
            sourceReferences.Distinct(StringComparer.Ordinal).Count() != sourceReferences.Count)
        {
            return TripPlanParseResult.Fail("The AI response cited information that could not be verified. Please try again.");
        }
        if (sourceReferences.Any(id =>
        {
            var fact = knownFacts[id];
            return string.IsNullOrWhiteSpace(fact.Category) ||
                   string.IsNullOrWhiteSpace(fact.Content) ||
                   string.IsNullOrWhiteSpace(fact.SourceName) ||
                   fact.LastCheckedUtc == default ||
                   !Uri.TryCreate(fact.Url, UriKind.Absolute, out var uri) ||
                   fact.Url.Length > 2_048 ||
                   (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp);
        }))
        {
            return TripPlanParseResult.Fail("The AI response included an invalid source link. Please try again.");
        }

        var activityEstimates = days
            .SelectMany(day => day.Activities)
            .Select(activity => activity.EstimatedCost)
            .ToArray();
        decimal? activityTotal = null;
        decimal? subtotal = null;
        decimal? buffer = null;
        decimal? total = null;

        var estimates = new[]
        {
            draft.Costs.Flights,
            draft.Costs.Accommodation,
            draft.Costs.Food,
            draft.Costs.LocalTransport,
        };
        if (estimates.Any(amount => amount < 0))
        {
            return TripPlanParseResult.Fail("The AI response included an invalid negative cost. Please try again.");
        }

        try
        {
            if (activityEstimates.All(amount => amount.HasValue))
            {
                activityTotal = activityEstimates.Sum(amount =>
                    decimal.Round(amount.GetValueOrDefault(), 2, MidpointRounding.AwayFromZero));
            }

            var allEstimates = estimates.Append(activityTotal).ToArray();
            if (allEstimates.All(amount => amount.HasValue))
            {
                subtotal = allEstimates.Sum(amount =>
                    decimal.Round(amount.GetValueOrDefault(), 2, MidpointRounding.AwayFromZero));
                if (subtotal == 0m)
                {
                    return TripPlanParseResult.Fail("The AI response did not provide a usable cost estimate. Please try again.");
                }

                buffer = decimal.Round(subtotal.Value * 0.10m, 2, MidpointRounding.AwayFromZero);
                total = subtotal.Value + buffer.Value;
            }
        }
        catch (OverflowException)
        {
            return TripPlanParseResult.Fail("The AI response included costs outside the supported numeric range. Please try again.");
        }

        var costs = new TripPlanCostBreakdown(
            Round(draft.Costs.Flights),
            Round(draft.Costs.Accommodation),
            Round(draft.Costs.Food),
            Round(draft.Costs.LocalTransport),
            Round(activityTotal),
            subtotal,
            buffer,
            total,
            total.HasValue ? total.Value <= budget : null);

        var sources = sourceReferences
            .Select(id => knownFacts[id])
            .ToList();

        return TripPlanParseResult.Ok(new ValidatedTripPlan(
            draft.Summary.Trim(),
            days,
            localTips,
            assumptions,
            sources,
            currency,
            costs), draft);
    }

    private static decimal? Round(decimal? amount) =>
        amount.HasValue
            ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero)
            : null;

    private static string StripJsonFence(string content)
    {
        var trimmed = content.Trim();
        if (trimmed.StartsWith("```json", StringComparison.OrdinalIgnoreCase) &&
            trimmed.EndsWith("```", StringComparison.Ordinal))
        {
            return trimmed[7..^3].Trim();
        }

        return trimmed;
    }
}
