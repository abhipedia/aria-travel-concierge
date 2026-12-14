namespace TripPlannerV1.Services;

public sealed record TripPlanEditResult(TripPlanDraft? Draft, string? Error)
{
    public bool Success => Draft is not null;

    public static TripPlanEditResult Ok(TripPlanDraft draft) => new(draft, null);
    public static TripPlanEditResult Fail(string error) => new(null, error);
}

public static class TripPlanEditor
{
    public static TripPlanEditResult Apply(
        TripPlanDraft draft,
        string action,
        int dayIndex,
        int activityIndex,
        string? replacementDescription = null)
    {
        ArgumentNullException.ThrowIfNull(draft);

        if (draft.Days is null ||
            dayIndex < 0 ||
            dayIndex >= draft.Days.Count ||
            draft.Days[dayIndex].Activities is null ||
            activityIndex < 0 ||
            activityIndex >= draft.Days[dayIndex].Activities.Count)
        {
            return TripPlanEditResult.Fail("That itinerary activity is no longer available. Reload the plan and try again.");
        }

        var days = draft.Days.ToList();
        var day = days[dayIndex];
        var activities = day.Activities.ToList();

        switch (action)
        {
            case "replace":
                var description = replacementDescription?.Trim();
                if (string.IsNullOrWhiteSpace(description) || description.Length > 300)
                {
                    return TripPlanEditResult.Fail("Enter a replacement activity of 1 to 300 characters.");
                }
                if (string.Equals(description, activities[activityIndex].Description, StringComparison.Ordinal))
                {
                    return TripPlanEditResult.Fail("Change the activity description to replace it.");
                }

                activities[activityIndex] = new TripPlanActivity { Description = description };
                break;

            case "remove":
                if (activities.Count == 1)
                {
                    return TripPlanEditResult.Fail("Replace the day's last activity instead of removing it.");
                }

                activities.RemoveAt(activityIndex);
                break;

            case "move-up" when activityIndex > 0:
                (activities[activityIndex - 1], activities[activityIndex]) =
                    (activities[activityIndex], activities[activityIndex - 1]);
                break;

            case "move-down" when activityIndex < activities.Count - 1:
                (activities[activityIndex + 1], activities[activityIndex]) =
                    (activities[activityIndex], activities[activityIndex + 1]);
                break;

            case "move-up":
            case "move-down":
                return TripPlanEditResult.Fail("That activity cannot be moved in that direction.");

            default:
                return TripPlanEditResult.Fail("That itinerary edit is not supported.");
        }

        days[dayIndex] = day with { Activities = activities };
        return TripPlanEditResult.Ok(draft with { Days = days });
    }
}
