using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TripPlannerV1.Services;

namespace TripPlannerV1.Pages;

public class PlanTripModel : PageModel
{
    private readonly ITripPromptBuilder _promptBuilder;
    private readonly IAiClient _aiClient;
    private readonly ICountryCurrencyService _countries;
    private readonly IDestinationPlacesService _places;
    private readonly ITravelFactProvider _travelFacts;
    private readonly ITripPlanParser _planParser;
    private readonly ILogger<PlanTripModel> _logger;

    public PlanTripModel(
        ITripPromptBuilder promptBuilder,
        IAiClient aiClient,
        ICountryCurrencyService countries,
        IDestinationPlacesService places,
        ITravelFactProvider travelFacts,
        ITripPlanParser planParser,
        ILogger<PlanTripModel> logger)
    {
        _promptBuilder = promptBuilder;
        _aiClient = aiClient;
        _countries = countries;
        _places = places;
        _travelFacts = travelFacts;
        _planParser = planParser;
        _logger = logger;
    }

    [BindProperty]
    public TripInput Input { get; set; } = new();

    public string? ResultMessage { get; set; }
    public string? AiError { get; set; }
    public string? AiProvider { get; set; }
    public string? AiModel { get; set; }
    public string? GeneratedPrompt { get; set; }
    public ValidatedTripPlan? Plan { get; set; }
    public bool HasIndependentSources { get; set; }
    [BindProperty]
    public bool IsSamplePreview { get; set; }
    public IReadOnlyList<string> RouteStops { get; set; } = Array.Empty<string>();

    [BindProperty]
    public string? EditablePlanJson { get; set; }

    [BindProperty]
    public TripPlanEditContext? EditContext { get; set; }

    [BindProperty]
    public string? EditAction { get; set; }

    [BindProperty]
    public List<TripActivityEditInput> ActivityEdits { get; set; } = new();

    public string? EditError { get; set; }

    public IReadOnlyList<string> Countries => _countries.Countries;
    public IReadOnlyDictionary<string, string> CountryCurrencyMap => _countries.Map;
    public IReadOnlyDictionary<string, IReadOnlyList<string>> DestinationPlacesMap => _places.Map;

    // Available travel types. Users may select one or more (mix and match).
    public static readonly IReadOnlyList<string> AvailableTravelTypes = new[]
    {
        "Foodie", "Adventure", "Artistic", "Cultural", "Historical",
        "Nature", "Beach", "Nightlife", "Shopping", "Relaxation",
        "Family", "Romantic", "Business", "Wellness", "Sports",
        "Wildlife & safari", "Photography", "Spiritual / pilgrimage",
        "Road trip", "Architecture & design", "Festivals & events",
        "Eco / sustainable", "LGBTQ+ friendly", "Backpacking", "Luxury",
        "Stargazing / astro",
    };

    public static readonly IReadOnlyList<string> AvailableDietaryPreferences = new[]
    {
        "Vegetarian", "Vegan", "Pescatarian", "Halal", "Kosher", "Jain",
        "Gluten-free", "Dairy-free", "Egg-free",
        "Low-carb / keto", "Diabetic-friendly",
        "No pork", "No beef", "No alcohol",
    };

    public static readonly IReadOnlyList<string> AvailableFoodAllergies = new[]
    {
        "Peanuts", "Tree nuts", "Shellfish", "Fish", "Eggs", "Milk",
        "Wheat", "Soy", "Sesame",
    };

    // Common activities/cuisines travelers ask to avoid. Free-form also supported via "Other".
    public static readonly IReadOnlyList<string> AvailableAvoidInterests = new[]
    {
        "Hiking", "Long walks", "Heights", "Flying (small planes / helicopters)",
        "Boats / cruises", "Water sports", "Extreme sports", "Theme parks",
        "Museums", "Religious sites", "Nightlife / bars", "Shopping",
        "Gambling / casinos", "Seafood", "Spicy food", "Street food",
        "Alcohol", "Smoking areas", "Crowded tourist traps",
        "Red-eye / overnight flights", "Overnight trains or buses",
        "Self-driving abroad", "Cold weather", "Hot / humid weather",
        "High altitude", "Long road journeys",
        "Mosquito-heavy areas", "Group tours", "Early mornings",
    };

    public static readonly IReadOnlyList<string> AccommodationTiers = new[]
    {
        "Budget / Hostel", "Mid-range (3-star)", "Premium (4-star)",
        "Luxury (5-star)", "Boutique", "Airbnb / Apartment",
    };

    public static readonly IReadOnlyList<string> PaceOptions = new[]
    {
        "Packed", "Balanced", "Relaxed",
    };

    public void OnGet()
    {
    }

    public IActionResult OnPostSample()
    {
        ModelState.Clear();
        Input = new TripInput
        {
            OriginCountry = "United States",
            DepartureLocation = "New York",
            DestinationCountry = "France",
            DestinationStops = new List<string> { "Paris", "", "", "", "" },
            Adults = 2,
            Budget = 2500m,
            DateMode = "Exact",
            StartDate = new DateOnly(2027, 5, 14),
            EndDate = new DateOnly(2027, 5, 16),
            Days = 3,
            TravelMonth = "May",
            AccommodationTier = "Mid-range (3-star)",
            Pace = "Balanced",
            TravelTypes = new List<string> { "Foodie", "Cultural", "Romantic" },
            IsFirstVisit = true,
            WantedPlaces = new List<string> { "Eiffel Tower", "Louvre Museum" },
        };
        RouteStops = new[] { "Paris" };
        AiProvider = "Sample preview";
        IsSamplePreview = true;
        HasIndependentSources = false;
        Plan = CreateSamplePlan();
        EditablePlanJson = JsonSerializer.Serialize(CreateSampleDraft());
        EditContext = new TripPlanEditContext
        {
            OriginCountry = "United States",
            DestinationCountry = "France",
            Budget = Input.Budget,
            Days = Input.Days,
            TravelMonth = Input.TravelMonth,
            DateDescription = Input.GetDateDescription(),
            Adults = Input.Adults,
            Children = Input.Children,
            DepartureLocation = Input.DepartureLocation,
            RouteStops = RouteStops.ToList(),
        };
        ResultMessage = "This is a sample preview of the itinerary format. It was not generated by a live AI request.";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var origin = Countries.FirstOrDefault(country =>
            string.Equals(country, Input.OriginCountry?.Trim(), StringComparison.OrdinalIgnoreCase));
        var destination = Countries.FirstOrDefault(country =>
            string.Equals(country, Input.DestinationCountry?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (origin is null && !string.IsNullOrWhiteSpace(Input.OriginCountry))
        {
            ModelState.AddModelError(nameof(Input) + "." + nameof(TripInput.OriginCountry),
                "Choose an origin country from the list.");
        }
        if (destination is null && !string.IsNullOrWhiteSpace(Input.DestinationCountry))
        {
            ModelState.AddModelError(nameof(Input) + "." + nameof(TripInput.DestinationCountry),
                "Choose a destination country from the list.");
        }

        if (origin is not null &&
            string.Equals(origin, destination, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(Input) + "." + nameof(TripInput.DestinationCountry),
                "Destination country must be different from the origin country.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        Input.OriginCountry = origin;
        Input.DestinationCountry = destination;
        Input.Days = Input.GetEffectiveDays();
        Input.TravelMonth = Input.GetTravelMonth();
        RouteStops = NormalizeStops(Input.DestinationStops);
        var currency = _countries.GetCurrency(origin);
        if (currency is null)
        {
            ModelState.AddModelError(nameof(Input) + "." + nameof(TripInput.OriginCountry),
                "A home currency could not be determined for the selected country.");
            return Page();
        }

        // Combine the checkbox-selected visited places with any free-text additions
        // (comma-separated). Only honored when the traveler is NOT a first-time visitor.
        var visitedPlaces = new List<string>();
        if (!Input.IsFirstVisit)
        {
            if (Input.VisitedPlaces is { Count: > 0 })
            {
                visitedPlaces.AddRange(Input.VisitedPlaces.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(Input.VisitedPlacesOther))
            {
                visitedPlaces.AddRange(Input.VisitedPlacesOther
                    .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
            visitedPlaces = visitedPlaces
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Mirror logic for first-time visitors who pick must-see places they want to include.
        var wantedPlaces = new List<string>();
        if (Input.IsFirstVisit)
        {
            if (Input.WantedPlaces is { Count: > 0 })
            {
                wantedPlaces.AddRange(Input.WantedPlaces.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(Input.WantedPlacesOther))
            {
                wantedPlaces.AddRange(Input.WantedPlacesOther
                    .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
            wantedPlaces = wantedPlaces
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var travelTypes = Input.TravelTypes is { Count: > 0 }
            ? string.Join(", ", Input.TravelTypes)
            : "general";

        var verifiedFacts = await _travelFacts.GetFactsAsync(new TravelFactQuery(
            Input.OriginCountry!,
            Input.DestinationCountry!,
            Input.TravelMonth), cancellationToken);

        var promptRequest = new TripPromptRequest(
            OriginCountry: Input.OriginCountry!,
            DepartureLocation: Input.DepartureLocation,
            DestinationCountry: Input.DestinationCountry!,
            DestinationStops: RouteStops,
            Budget: Input.Budget,
            Currency: currency,
            Days: Input.Days,
            DateDescription: Input.GetDateDescription(),
            TravelTypes: Input.TravelTypes,
            IsFirstVisit: Input.IsFirstVisit,
            Adults: Input.Adults,
            Children: Input.Children,
            TravelMonth: Input.TravelMonth,
            AccommodationTier: Input.AccommodationTier ?? "Mid-range (3-star)",
            Pace: Input.Pace ?? "Balanced",
            DietaryPreferences: Input.DietaryPreferences,
            FoodAllergies: NormalizeStops(Input.FoodAllergies)
                .Concat(SplitList(Input.FoodAllergiesOther))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            AvoidInterests: Input.AvoidInterests,
            AccessibilityNeeds: Input.AccessibilityNeeds,
            VisitedPlaces: visitedPlaces,
            WantedPlaces: wantedPlaces,
            TrustedFacts: verifiedFacts);
        var prompt = _promptBuilder.BuildPrompt(promptRequest);

        var result = await _aiClient.CompleteAsync(prompt, cancellationToken);
        AiProvider = result.Provider;
        AiModel = result.Model;
        if (result.Success)
        {
            var parsed = _planParser.Parse(
                result.Content!,
                Input.Days,
                Input.Budget,
                currency,
                verifiedFacts);
            if (parsed.Success)
            {
                Plan = parsed.Plan;
                EditablePlanJson = JsonSerializer.Serialize(parsed.Draft);
                EditContext = new TripPlanEditContext
                {
                    OriginCountry = Input.OriginCountry,
                    DestinationCountry = Input.DestinationCountry,
                    Budget = Input.Budget,
                    Days = Input.Days,
                    TravelMonth = Input.TravelMonth,
                    DateDescription = Input.GetDateDescription(),
                    Adults = Input.Adults,
                    Children = Input.Children,
                    DepartureLocation = Input.DepartureLocation,
                    RouteStops = RouteStops.ToList(),
                };
                HasIndependentSources = Plan!.Sources.Count > 0;
                _logger.LogInformation(
                    "AI plan validated for {Provider}/{Model}: dayCount={DayCount}, sourceCount={SourceCount}, budgetStatus={BudgetStatus}",
                    result.Provider,
                    result.Model,
                    Plan.Days.Count,
                    Plan.Sources.Count,
                    Plan.Costs.WithinBudget switch
                    {
                        true => "within-budget-estimate",
                        false => "over-budget-estimate",
                        null => "incomplete-estimate",
                    });
                ResultMessage = $"Your {Input.Days}-day {travelTypes} trip outline is ready. Review the estimates and assumptions below.";
            }
            else
            {
                AiError = parsed.Error;
                _logger.LogWarning(
                    "AI plan failed structured validation for {Provider}/{Model}: {ValidationError}",
                    result.Provider,
                    result.Model,
                    parsed.Error);
            }
        }
        else
        {
            AiError = result.Error;
            if (result.Provider is null)
            {
                GeneratedPrompt = _promptBuilder.BuildReadablePrompt(promptRequest);
            }
        }

        return Page();
    }

    public async Task<IActionResult> OnPostEditAsync(CancellationToken cancellationToken)
    {
        ModelState.Clear();
        if (EditContext is null || string.IsNullOrWhiteSpace(EditablePlanJson))
        {
            EditError = "The editable plan state was missing. Generate a new plan and try again.";
            return Page();
        }

        var origin = Countries.FirstOrDefault(country =>
            string.Equals(country, EditContext.OriginCountry?.Trim(), StringComparison.OrdinalIgnoreCase));
        var destination = Countries.FirstOrDefault(country =>
            string.Equals(country, EditContext.DestinationCountry?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (origin is null || destination is null ||
            string.Equals(origin, destination, StringComparison.OrdinalIgnoreCase) ||
            EditContext.Budget <= 0 ||
            EditContext.Days is < 1 or > 180)
        {
            EditError = "The plan context is invalid. Generate a new plan and try again.";
            return Page();
        }

        var stops = NormalizeStops(EditContext.RouteStops);
        if (stops.Count > 5 || stops.Any(stop => stop.Length > 120))
        {
            EditError = "The route contains invalid stop information. Generate a new plan and try again.";
            return Page();
        }

        var currency = _countries.GetCurrency(origin);
        if (currency is null)
        {
            EditError = "The plan currency could not be determined. Generate a new plan and try again.";
            return Page();
        }

        var travelMonth = string.IsNullOrWhiteSpace(EditContext.TravelMonth)
            ? "Flexible"
            : EditContext.TravelMonth;
        var facts = await _travelFacts.GetFactsAsync(
            new TravelFactQuery(origin, destination, travelMonth),
            cancellationToken);
        var current = _planParser.Parse(
            EditablePlanJson,
            EditContext.Days,
            EditContext.Budget,
            currency,
            facts);
        if (!current.Success || current.Draft is null)
        {
            EditError = current.Error ?? "The plan could not be validated. Generate a new plan and try again.";
            return Page();
        }

        if (!TryParseEditAction(EditAction, out var action, out var dayIndex, out var activityIndex))
        {
            SetEditedPage(current.Plan!, current.Draft, origin, destination, currency, travelMonth, stops);
            EditError = "That itinerary edit is not supported.";
            return Page();
        }

        var replacementDescription = ActivityEdits
            .FirstOrDefault(input => input.DayIndex == dayIndex && input.ActivityIndex == activityIndex)
            ?.Description;
        var edit = TripPlanEditor.Apply(
            current.Draft,
            action,
            dayIndex,
            activityIndex,
            replacementDescription);
        if (!edit.Success || edit.Draft is null)
        {
            SetEditedPage(current.Plan!, current.Draft, origin, destination, currency, travelMonth, stops);
            EditError = edit.Error;
            return Page();
        }

        var updatedJson = JsonSerializer.Serialize(edit.Draft);
        var updated = _planParser.Parse(
            updatedJson,
            EditContext.Days,
            EditContext.Budget,
            currency,
            facts);
        if (!updated.Success || updated.Draft is null)
        {
            SetEditedPage(current.Plan!, current.Draft, origin, destination, currency, travelMonth, stops);
            EditError = updated.Error ?? "The edit could not be validated. The previous plan was kept.";
            return Page();
        }

        SetEditedPage(updated.Plan!, updated.Draft, origin, destination, currency, travelMonth, stops);
        ResultMessage = "The itinerary was updated. Edits are temporary and will be lost when you leave this page.";
        return Page();
    }

    private void SetEditedPage(
        ValidatedTripPlan plan,
        TripPlanDraft draft,
        string origin,
        string destination,
        string currency,
        string travelMonth,
        IReadOnlyList<string> stops)
    {
        var budget = EditContext!.Budget;
        var days = EditContext.Days;
        var dateDescription = EditContext.DateDescription;
        var adults = EditContext.Adults;
        var children = EditContext.Children;
        var departureLocation = EditContext.DepartureLocation;
        Plan = plan;
        EditablePlanJson = JsonSerializer.Serialize(draft);
        EditContext = new TripPlanEditContext
        {
            OriginCountry = origin,
            DestinationCountry = destination,
            Budget = budget,
            Days = days,
            TravelMonth = travelMonth,
            DateDescription = dateDescription,
            Adults = adults,
            Children = children,
            DepartureLocation = departureLocation,
            RouteStops = stops.ToList(),
        };
        RouteStops = stops;
        AiProvider = "Edited plan";
        AiModel = null;
        HasIndependentSources = plan.Sources.Count > 0;
    }

    private static TripPlanDraft CreateSampleDraft() => new()
    {
        SchemaVersion = 2,
        Summary = "Three days in Paris, shaped around the feeling of the city: a gentle first glimpse, a day that follows art and appetite, and a final morning that leaves room to linger.",
        Days = new List<TripPlanDay>
        {
            new()
            {
                DayNumber = 1,
                Theme = "Let Paris unfold",
                Activities = new List<TripPlanActivity>
                {
                    new()
                    {
                        Description = "Begin at the Trocadero while the city is still easing into the morning; let the Eiffel Tower reveal itself before the day's bustle.",
                        Location = "Trocadero",
                        StartTime = "09:00",
                        DurationMinutes = 75,
                        TravelTimeMinutes = 20,
                        EstimatedCost = 0m,
                    },
                    new()
                    {
                        Description = "Cross the river on foot and take a slow lunch in a neighborhood cafe. Choose the day's set menu and let the meal set an unhurried pace.",
                        Location = "Seventh arrondissement",
                        StartTime = "12:00",
                        DurationMinutes = 90,
                        TravelTimeMinutes = 25,
                        EstimatedCost = 45m,
                    },
                    new()
                    {
                        Description = "Watch the light soften along the Seine, then pause on the riverbank instead of rushing straight to the next landmark.",
                        Location = "Seine riverbank",
                        StartTime = "17:30",
                        DurationMinutes = 60,
                        TravelTimeMinutes = 20,
                        EstimatedCost = 0m,
                    },
                },
            },
            new()
            {
                DayNumber = 2,
                Theme = "Art, then appetite",
                Activities = new List<TripPlanActivity>
                {
                    new()
                    {
                        Description = "Choose a few rooms at the Louvre rather than trying to see everything; leave with a favorite, not a checklist.",
                        Location = "Louvre Museum",
                        StartTime = "09:30",
                        DurationMinutes = 180,
                        TravelTimeMinutes = 20,
                        EstimatedCost = 40m,
                    },
                    new()
                    {
                        Description = "Step away from the busiest streets for a bakery lunch. Follow the lunchtime queue and pick something freshly made.",
                        Location = "Palais-Royal neighborhood",
                        StartTime = "13:00",
                        DurationMinutes = 75,
                        TravelTimeMinutes = 15,
                        EstimatedCost = 30m,
                    },
                    new()
                    {
                        Description = "Wander the covered passages at an easy pace, browsing small bookshops and arcades as the afternoon turns golden.",
                        Location = "Galerie Vivienne",
                        StartTime = "16:00",
                        DurationMinutes = 90,
                        TravelTimeMinutes = 20,
                        EstimatedCost = 20m,
                    },
                },
            },
            new()
            {
                DayNumber = 3,
                Theme = "A softer farewell",
                Activities = new List<TripPlanActivity>
                {
                    new()
                    {
                        Description = "Take a late breakfast on a quiet side street, then browse a neighborhood food market for picnic treats and small gifts.",
                        Location = "Rue Cler area",
                        StartTime = "09:30",
                        DurationMinutes = 120,
                        TravelTimeMinutes = 20,
                        EstimatedCost = 55m,
                    },
                    new()
                    {
                        Description = "Spend the afternoon in a garden with no fixed agenda. Find a chair, notice the city around you, and let the trip settle.",
                        Location = "Jardin du Luxembourg",
                        StartTime = "13:30",
                        DurationMinutes = 120,
                        TravelTimeMinutes = 25,
                        EstimatedCost = 0m,
                    },
                    new()
                    {
                        Description = "End with a simple neighborhood dinner and a final evening walk, keeping enough space to follow whatever catches your eye.",
                        Location = "Saint-Germain-des-Pres",
                        StartTime = "18:30",
                        DurationMinutes = 120,
                        TravelTimeMinutes = 20,
                        EstimatedCost = 50m,
                    },
                },
            },
        },
        LocalTips = new List<TripPlanLocalTip>
        {
            new()
            {
                Category = "Eat",
                Suggestion = "At a busy boulangerie, order at the counter and step aside before choosing where to sit; a simple sandwich and pastry can make a lovely picnic.",
                Location = "Any neighborhood bakery",
            },
            new()
            {
                Category = "Shop",
                Suggestion = "Look for a local produce market early in the day for seasonal fruit, cheese, and picnic supplies; check current market days before setting out.",
                Location = "Your nearest quartier market",
            },
            new()
            {
                Category = "Local tip",
                Suggestion = "Give yourself time between neighborhoods. Paris is best experienced with a few unplanned pauses, not by racing between every famous stop.",
                Location = "Across the city",
            },
        },
        Costs = new TripPlanCostEstimate
        {
            Flights = 650m,
            Accommodation = 720m,
            Food = 360m,
            LocalTransport = 140m,
        },
        Assumptions = new List<string>
        {
            "All costs are illustrative estimates for two travelers and are not live prices.",
            "Flights, lodging, transport, opening hours, and venue details have not been independently verified.",
            "This sample is not a personalized recommendation or a live AI response.",
        },
        SourceReferences = new List<string>(),
    };

    private static ValidatedTripPlan CreateSamplePlan()
    {
        var draft = CreateSampleDraft();
        var days = draft.Days!;
        var costs = draft.Costs!;
        var activityTotal = days.SelectMany(day => day.Activities).Sum(activity => activity.EstimatedCost ?? 0m);
        var subtotal = costs.Flights!.Value + costs.Accommodation!.Value + costs.Food!.Value +
                       costs.LocalTransport!.Value + activityTotal;
        var buffer = decimal.Round(subtotal * 0.10m, 2, MidpointRounding.AwayFromZero);

        return new ValidatedTripPlan(
            draft.Summary,
            days,
            draft.LocalTips!,
            draft.Assumptions!,
            Array.Empty<TravelFact>(),
            "USD",
            new TripPlanCostBreakdown(
                costs.Flights,
                costs.Accommodation,
                costs.Food,
                costs.LocalTransport,
                activityTotal,
                subtotal,
                buffer,
                subtotal + buffer,
                subtotal + buffer <= 2500m));
    }

    private static List<string> NormalizeStops(IEnumerable<string>? values) =>
        values?
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToList() ?? new List<string>();

    private static IEnumerable<string> SplitList(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? Array.Empty<string>()
            : value.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool TryParseEditAction(
        string? value,
        out string action,
        out int dayIndex,
        out int activityIndex)
    {
        action = string.Empty;
        dayIndex = -1;
        activityIndex = -1;
        var parts = value?.Split(':');
        return parts is { Length: 3 } &&
               int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out dayIndex) &&
               int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out activityIndex) &&
               (action = parts[0]) is "replace" or "remove" or "move-up" or "move-down";
    }

    public sealed class TripActivityEditInput
    {
        public int DayIndex { get; set; }
        public int ActivityIndex { get; set; }
        public string? Description { get; set; }
    }

    public sealed class TripPlanEditContext
    {
        public string? OriginCountry { get; set; }
        public string? DestinationCountry { get; set; }
        public decimal Budget { get; set; }
        public int Days { get; set; }
        public string? TravelMonth { get; set; }
        public string? DateDescription { get; set; }
        public int Adults { get; set; }
        public int Children { get; set; }
        public string? DepartureLocation { get; set; }
        public List<string> RouteStops { get; set; } = new();
    }

    public class TripInput : IValidatableObject
    {
        [Required, Display(Name = "Origin country")]
        public string? OriginCountry { get; set; }

        [Required, Display(Name = "Destination country")]
        public string? DestinationCountry { get; set; }

        [StringLength(120)]
        [Display(Name = "Departure airport or city (optional)")]
        public string? DepartureLocation { get; set; }

        [Display(Name = "Stops within the destination country (in order)")]
        public List<string> DestinationStops { get; set; } = new()
        {
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
        };

        [Range(0, 50)]
        [Display(Name = "Adults")]
        public int Adults { get; set; } = 1;

        [Range(0, 50)]
        [Display(Name = "Children")]
        public int Children { get; set; }

        public int Travelers => Adults + Children;

        [Required, Range(1, double.MaxValue, ErrorMessage = "Budget must be greater than zero.")]
        [Display(Name = "Total budget")]
        public decimal Budget { get; set; }

        [Required]
        [Display(Name = "Date flexibility")]
        public string DateMode { get; set; } = "Flexible";

        [DataType(DataType.Date)]
        [Display(Name = "Start date")]
        public DateOnly? StartDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "End date")]
        public DateOnly? EndDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Earliest departure")]
        public DateOnly? EarliestDepartureDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Latest departure")]
        public DateOnly? LatestDepartureDate { get; set; }

        [Range(1, 180, ErrorMessage = "Trip length must be between 1 and 180 days.")]
        [Display(Name = "Trip length (days)")]
        public int Days { get; set; } = 7;

        public string TravelMonth { get; set; } = "Flexible";

        [Required, Display(Name = "Accommodation preference")]
        public string? AccommodationTier { get; set; } = "Mid-range (3-star)";

        [Required, Display(Name = "Preferred pace")]
        public string? Pace { get; set; } = "Balanced";

        [Required(ErrorMessage = "Select at least one travel type.")]
        [MinLength(1, ErrorMessage = "Select at least one travel type.")]
        [Display(Name = "Travel type")]
        public List<string> TravelTypes { get; set; } = new();

        [Display(Name = "Dietary preferences / restrictions")]
        public List<string> DietaryPreferences { get; set; } = new();

        [Display(Name = "Food allergies (safety-critical)")]
        public List<string> FoodAllergies { get; set; } = new();

        [StringLength(500)]
        [Display(Name = "Other food allergies")]
        public string? FoodAllergiesOther { get; set; }

        [StringLength(1000)]
        [Display(Name = "Accessibility or mobility needs")]
        public string? AccessibilityNeeds { get; set; }

        [Display(Name = "Interests to avoid")]
        public List<string> AvoidInterests { get; set; } = new();

        [Display(Name = "First time visiting the destination country?")]
        public bool IsFirstVisit { get; set; } = true;

        [Display(Name = "Places you've already visited")]
        public List<string> VisitedPlaces { get; set; } = new();

        [Display(Name = "Other places you've visited (comma-separated)")]
        [StringLength(1000)]
        public string? VisitedPlacesOther { get; set; }

        [Display(Name = "Must-sees you don't want to miss")]
        public List<string> WantedPlaces { get; set; } = new();

        [Display(Name = "Other places you'd like to include (comma-separated)")]
        [StringLength(1000)]
        public string? WantedPlacesOther { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if ((long)Adults + Children is < 1 or > 50)
            {
                yield return new ValidationResult(
                    "Travel party must include between 1 and 50 adults and children combined.",
                    new[] { nameof(Adults), nameof(Children) });
            }

            var stops = (DestinationStops ?? new List<string>())
                .Where(stop => !string.IsNullOrWhiteSpace(stop))
                .ToList();
            if (stops.Count > 5)
            {
                yield return new ValidationResult("Enter no more than five destination stops.", new[] { nameof(DestinationStops) });
            }
            if (stops.Any(stop => stop.Trim().Length > 120))
            {
                yield return new ValidationResult("Each destination stop must be 120 characters or fewer.", new[] { nameof(DestinationStops) });
            }
            if (stops.Select(stop => stop.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != stops.Count)
            {
                yield return new ValidationResult("Destination stops must be unique.", new[] { nameof(DestinationStops) });
            }
            if ((FoodAllergies ?? new List<string>()).Any(allergy =>
                    !AvailableFoodAllergies.Contains(allergy, StringComparer.OrdinalIgnoreCase)))
            {
                yield return new ValidationResult("Choose food allergies from the available options.", new[] { nameof(FoodAllergies) });
            }

            if (DateMode == "Exact")
            {
                if (!StartDate.HasValue)
                {
                    yield return new ValidationResult("Enter a start date.", new[] { nameof(StartDate) });
                }
                if (!EndDate.HasValue)
                {
                    yield return new ValidationResult("Enter an end date.", new[] { nameof(EndDate) });
                }
                if (StartDate.HasValue && EndDate.HasValue)
                {
                    var exactDays = (EndDate.Value.ToDateTime(TimeOnly.MinValue) -
                        StartDate.Value.ToDateTime(TimeOnly.MinValue)).Days + 1;
                    if (exactDays is < 1 or > 180)
                    {
                        yield return new ValidationResult("Exact trip dates must span between 1 and 180 days.", new[] { nameof(EndDate) });
                    }
                }
            }
            else if (DateMode == "Flexible")
            {
                if (!EarliestDepartureDate.HasValue)
                {
                    yield return new ValidationResult("Enter the earliest possible departure date.", new[] { nameof(EarliestDepartureDate) });
                }
                if (!LatestDepartureDate.HasValue)
                {
                    yield return new ValidationResult("Enter the latest possible departure date.", new[] { nameof(LatestDepartureDate) });
                }
                if (EarliestDepartureDate.HasValue &&
                    LatestDepartureDate.HasValue &&
                    LatestDepartureDate.Value < EarliestDepartureDate.Value)
                {
                    yield return new ValidationResult("Latest departure must be on or after earliest departure.", new[] { nameof(LatestDepartureDate) });
                }
            }
            else
            {
                yield return new ValidationResult("Choose exact dates or a flexible departure window.", new[] { nameof(DateMode) });
            }
        }

        public int GetEffectiveDays() =>
            DateMode == "Exact" && StartDate.HasValue && EndDate.HasValue
                ? (EndDate.Value.ToDateTime(TimeOnly.MinValue) - StartDate.Value.ToDateTime(TimeOnly.MinValue)).Days + 1
                : Days;

        public string GetDateDescription() =>
            DateMode == "Exact"
                ? $"Exact dates: {StartDate:yyyy-MM-dd} to {EndDate:yyyy-MM-dd}"
                : $"Flexible departure between {EarliestDepartureDate:yyyy-MM-dd} and {LatestDepartureDate:yyyy-MM-dd}; trip length {Days} days";

        public string GetTravelMonth() =>
            DateMode == "Exact" && StartDate.HasValue
                ? StartDate.Value.ToString("MMMM", CultureInfo.InvariantCulture)
                : EarliestDepartureDate.HasValue &&
                  LatestDepartureDate.HasValue &&
                  EarliestDepartureDate.Value.Month == LatestDepartureDate.Value.Month
                    ? EarliestDepartureDate.Value.ToString("MMMM", CultureInfo.InvariantCulture)
                    : "Flexible";
    }
}
