using Api.Domain;

namespace Api.Contracts;

public record CreateDutyRequest(
    int CrewMemberId, string Type, string Reference,
    DateTimeOffset StartUtc, DateTimeOffset EndUtc);

public record DutyResponse(
    int Id, int CrewMemberId, string Type, string Reference,
    DateTimeOffset StartUtc, DateTimeOffset EndUtc)
{
    public static DutyResponse From(Duty d) =>
        new(d.Id, d.CrewMemberId, d.Type, d.Reference, d.StartUtc, d.EndUtc);
}