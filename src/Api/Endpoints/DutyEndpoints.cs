using Api.Contracts;
using Api.Data;
using Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Api.Endpoints;

public static class DutyEndpoints
{
    public static IEndpointRouteBuilder MapDutyEndpoints(this IEndpointRouteBuilder app)
    {
        var duties = app.MapGroup("/duties").WithTags("Duties");
        duties.MapPost("/", Create);

        var byMember = app.MapGroup("/crew-members/{crewMemberId:int}/duties").WithTags("Duties");
        byMember.MapGet("/", GetForMember);

        return app;
    }

    private static async Task<Results<Created<DutyResponse>, NotFound, Conflict<string>, BadRequest<string>>> Create(
        CreateDutyRequest request, AppDbContext db, CancellationToken ct)
    {
        if (request.EndUtc <= request.StartUtc)
            return TypedResults.BadRequest("EndUtc must be after StartUtc.");

        if (!await db.CrewMembers.AnyAsync(c => c.Id == request.CrewMemberId, ct))
            return TypedResults.NotFound();

        var overlaps = await db.Duties.AnyAsync(d =>
            d.CrewMemberId == request.CrewMemberId &&
            d.StartUtc < request.EndUtc &&
            d.EndUtc > request.StartUtc, ct);

        if (overlaps)
            return TypedResults.Conflict("This duty overlaps an existing one.");

        var duty = new Duty
        {
            CrewMemberId = request.CrewMemberId,
            Type = request.Type,
            Reference = request.Reference,
            StartUtc = request.StartUtc,
            EndUtc = request.EndUtc
        };

        db.Duties.Add(duty);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/duties/{duty.Id}", DutyResponse.From(duty));
    }

    private static async Task<Ok<List<DutyResponse>>> GetForMember(
        int crewMemberId, DateTimeOffset? from, DateTimeOffset? to,
        AppDbContext db, CancellationToken ct)
    {
        var query = db.Duties.AsNoTracking().Where(d => d.CrewMemberId == crewMemberId);

        if (from is not null) query = query.Where(d => d.EndUtc > from);
        if (to is not null) query = query.Where(d => d.StartUtc < to);

        var items = await query
            .OrderBy(d => d.StartUtc)
            .Select(d => new DutyResponse(
                d.Id, d.CrewMemberId, d.Type, d.Reference, d.StartUtc, d.EndUtc))
            .ToListAsync(ct);

        return TypedResults.Ok(items);
    }
}