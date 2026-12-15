namespace Api.Domain;

// Règle simplifiée pour l'exemple : 12 heures de repos min entre deux services
public static class RestRule
{
    public static readonly TimeSpan MinimumRest = TimeSpan.FromHours(12);

    public static bool HasEnoughRest(DateTimeOffset previousEnd, DateTimeOffset nextStart)
        => nextStart - previousEnd >= MinimumRest;
}