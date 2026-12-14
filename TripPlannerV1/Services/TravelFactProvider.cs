namespace TripPlannerV1.Services;

public sealed record TravelFactQuery(
    string OriginCountry,
    string DestinationCountry,
    string TravelMonth);

public sealed record TravelFact(
    string Id,
    string Category,
    string Content,
    string SourceName,
    string Url,
    DateTimeOffset LastCheckedUtc);

public interface ITravelFactProvider
{
    Task<IReadOnlyList<TravelFact>> GetFactsAsync(
        TravelFactQuery query,
        CancellationToken cancellationToken = default);
}

public sealed class NoTravelFactProvider : ITravelFactProvider
{
    public Task<IReadOnlyList<TravelFact>> GetFactsAsync(
        TravelFactQuery query,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TravelFact>>(Array.Empty<TravelFact>());
}
