using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Export;

public sealed class ExportEndpoint : IEndpoint
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/export").WithTags("Export");

        group.MapPost("/", async (ExportContacts.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                var result = await mediator.Send(cmd, ct);
                return Results.File(
                    System.Text.Encoding.UTF8.GetBytes(result.Content),
                    result.ContentType,
                    result.FileName);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });
    }
}
