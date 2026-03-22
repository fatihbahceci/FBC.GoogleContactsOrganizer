using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.ViewPreferences;

public sealed class ViewPreferencesEndpoint : IEndpoint
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/view-preferences").WithTags("ViewPreferences");

        group.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ViewPreferencesGet.Query(), ct)));

        group.MapPut("/", async (ViewPreferencesUpdate.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(cmd, ct);
            return Results.NoContent();
        });
    }
}
