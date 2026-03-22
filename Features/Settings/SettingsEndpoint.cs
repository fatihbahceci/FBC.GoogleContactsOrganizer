using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Settings;

public sealed class SettingsEndpoint : IEndpoint
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/settings").WithTags("Settings");

        group.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new SettingsGet.Query(), ct)));

        group.MapPut("/", async (SettingsUpdate.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(cmd, ct);
            return Results.NoContent();
        });
    }
}
