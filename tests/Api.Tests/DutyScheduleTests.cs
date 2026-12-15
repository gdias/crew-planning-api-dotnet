using Api.Domain;

namespace Api.Tests;

public class DutyScheduleTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);

    // Service existant : de 8 h à 12 h
    private static readonly Duty[] Existing =
    [
        new() { Type = "Flight", Reference = "AF1234", StartUtc = Day.AddHours(8), EndUtc = Day.AddHours(12) }
    ];

    [Theory]
    [InlineData(10, 14, ScheduleConflict.Overlap)]
    [InlineData(20, 23, ScheduleConflict.InsufficientRest)] // 8 h après
    [InlineData(24, 28, ScheduleConflict.None)]             // 12 h après
    [InlineData(-6, -3, ScheduleConflict.InsufficientRest)] // 11 h avant
    [InlineData(-8, -4, ScheduleConflict.None)]             // 12 h avant
    public void Check_detects_conflicts(int startHour, int endHour, ScheduleConflict expected)
        => Assert.Equal(expected,
            DutySchedule.Check(Day.AddHours(startHour), Day.AddHours(endHour), Existing));
}