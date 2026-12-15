using Api.Domain;

namespace Api.Contracts;

public record CreateCrewMemberRequest(string FirstName, string LastName, string Role);

public record CrewMemberResponse(int Id, string FirstName, string LastName, string Role)
{
    public static CrewMemberResponse From(CrewMember c) =>
        new(c.Id, c.FirstName, c.LastName, c.Role);
}