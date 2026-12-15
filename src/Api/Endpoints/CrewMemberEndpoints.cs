using Api.Contracts;
using Api.Data;
using Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Api.Endpoints;

public static class CrewMemberEndpoints
{
    public static IEndpointRouteBuilder MapCrewMemberEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/crew-members").WithTags("Crew members");

        group.MapGet("/", GetAll);
        group.MapGet("/{id:int}", GetById);
        group.MapPost("/", Create);

        return app;
    }

    private static async Task<Ok<List<CrewMemberResponse>>> GetAll(
        AppDbContext db, CancellationToken ct)
    {
        var items = await db.CrewMembers
            .AsNoTracking()
            .OrderBy(c => c.LastName)
            .Select(c => new CrewMemberResponse(c.Id, c.FirstName, c.LastName, c.Role))
            .ToListAsync(ct);

        return TypedResults.Ok(items);
    }

    private static async Task<Results<Ok<CrewMemberResponse>, NotFound>> GetById(
        int id, AppDbContext db, CancellationToken ct)
    {
        var member = await db.CrewMembers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

        return member is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(CrewMemberResponse.From(member));
    }

    private static async Task<Created<CrewMemberResponse>> Create(
        CreateCrewMemberRequest request, AppDbContext db, CancellationToken ct)
    {
        var member = new CrewMember
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = request.Role
        };

        db.CrewMembers.Add(member);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/crew-members/{member.Id}", CrewMemberResponse.From(member));
    }
}