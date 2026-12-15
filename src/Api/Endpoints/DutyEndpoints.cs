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
        var startUtc = request.StartUtc.ToUniversalTime();
        var endUtc = request.EndUtc.ToUniversalTime();

        if (endUtc <= startUtc)
            return TypedResults.BadRequest("la fin d'un service doit être après le début");

        if (!await db.CrewMembers.AnyAsync(c => c.Id == request.CrewMemberId, ct))
            return TypedResults.NotFound();

        // Check if the duty overlaps an existing one
        var from = startUtc - RestRule.MinimumRest;
        var to = endUtc + RestRule.MinimumRest;

        var nearbyDuties = await db.Duties.AsNoTracking()
            .Where(d => d.CrewMemberId == request.CrewMemberId && d.EndUtc > from && d.StartUtc < to)
            .ToListAsync(ct);

        switch (DutySchedule.Check(startUtc, endUtc, nearbyDuties))
        {
            case ScheduleConflict.Overlap:
                return TypedResults.Conflict("Ce service chevauche un service existant");
            case ScheduleConflict.InsufficientRest:
               return TypedResults.Conflict(
    $"Le repos minimum de {RestRule.MinimumRest.TotalHours} heures n'est pas respecté");
        }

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
        // Convertir les dates en UTC pour éviter les problèmes de timezone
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