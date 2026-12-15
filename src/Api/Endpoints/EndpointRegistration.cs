namespace Api.Endpoints;

public static class EndpointRegistration
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app) =>
        app.MapCrewMemberEndpoints()
           .MapDutyEndpoints();
}