namespace Api.Domain;

public enum ScheduleConflict { None, Overlap, InsufficientRest }

public static class DutySchedule
{
    public static ScheduleConflict Check(
        DateTimeOffset start, DateTimeOffset end, IReadOnlyCollection<Duty> existing)
    {
        if (existing.Any(d => d.StartUtc < end && d.EndUtc > start))
            return ScheduleConflict.Overlap;

        var enoughRest = existing.All(d => d.EndUtc <= start
            ? RestRule.HasEnoughRest(d.EndUtc, start)    // service précédent
            : RestRule.HasEnoughRest(end, d.StartUtc));  // service suivant

        return enoughRest ? ScheduleConflict.None : ScheduleConflict.InsufficientRest;
    }
}