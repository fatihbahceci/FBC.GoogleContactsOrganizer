using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Labels;

public sealed class LabelsEndpoint : IEndpoint
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/labels").WithTags("Labels");

        group.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(new LabelsGetAll.Query(), ct));
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPost("/", async (LabelCreate.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                var label = await mediator.Send(cmd, ct);
                return Results.Created($"/api/labels/{label.ResourceName}", label);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapDelete("/{*resourceName}", async (string resourceName, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new LabelDelete.Command(resourceName), ct);
                return Results.NoContent();
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });
    }
}
