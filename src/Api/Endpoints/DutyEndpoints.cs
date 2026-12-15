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


        // Convert to UTC before creating the duty to avoid timezone issues
        var startUtc = request.StartUtc.ToUniversalTime();
        var endUtc = request.EndUtc.ToUniversalTime();

        if (endUtc <= startUtc)
            return TypedResults.BadRequest("EndUtc must be after StartUtc.");

        if (!await db.CrewMembers.AnyAsync(c => c.Id == request.CrewMemberId, ct))
            return TypedResults.NotFound();

        var overlaps = await db.Duties.AnyAsync(d =>
            d.CrewMemberId == request.CrewMemberId &&
            d.StartUtc < endUtc &&
            d.EndUtc > startUtc, ct);

        // Check if the duty overlaps an existing one
        if (overlaps)
            return TypedResults.Conflict("This duty overlaps an existing one.");

        var memberDuties = db.Duties.Where(d => d.CrewMemberId == request.CrewMemberId);
        var previousEnd = await memberDuties
            .Where(d => d.EndUtc <= startUtc)
            .MaxAsync(d => (DateTimeOffset?)d.EndUtc, ct);

        var nextStart = await memberDuties
            .Where(d => d.StartUtc >= endUtc)
            .MinAsync(d => (DateTimeOffset?)d.StartUtc, ct);

        if ((previousEnd is not null && !RestRule.HasEnoughRest(previousEnd.Value, startUtc)) ||
            (nextStart is not null && !RestRule.HasEnoughRest(endUtc, nextStart.Value)))
            return TypedResults.Conflict("Minimum rest of 12 hours is not respected.");

        var duty = new Duty
        {
            CrewMemberId = request.CrewMemberId,
            Type = request.Type,
            Reference = request.Reference,
            StartUtc = startUtc,
            EndUtc = endUtc
        };

        db.Duties.Add(duty);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/duties/{duty.Id}", DutyResponse.From(duty));
    }

    private static async Task<Ok<List<DutyResponse>>> GetForMember(
        int crewMemberId, DateTimeOffset? from, DateTimeOffset? to,
        AppDbContext db, CancellationToken ct)
    {
        // Convert to UTC before querying the database to avoid timezone issues when comparing dates
        var fromUtc = from?.ToUniversalTime();
        var toUtc = to?.ToUniversalTime();

        var query = db.Duties.AsNoTracking().Where(d => d.CrewMemberId == crewMemberId);

        if (fromUtc is not null) query = query.Where(d => d.EndUtc > fromUtc);
        if (toUtc is not null) query = query.Where(d => d.StartUtc < toUtc);

        var items = await query
            .OrderBy(d => d.StartUtc)
            .Select(d => new DutyResponse(
                d.Id, d.CrewMemberId, d.Type, d.Reference, d.StartUtc, d.EndUtc))
            .ToListAsync(ct);

        return TypedResults.Ok(items);
    }
}