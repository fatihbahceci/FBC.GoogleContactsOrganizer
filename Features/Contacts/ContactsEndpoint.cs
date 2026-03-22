using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactsEndpoint : IEndpoint
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contacts").WithTags("Contacts");

        // SSE endpoint for bulk operation progress
        group.MapGet("/progress", async (BulkProgressService progress, HttpContext ctx, CancellationToken ct) =>
        {
            ctx.Response.ContentType = "text/event-stream";
            ctx.Response.Headers.CacheControl = "no-cache";
            ctx.Response.Headers.Connection = "keep-alive";

            while (!ct.IsCancellationRequested)
            {
                var state = progress.Current;
                if (state != null)
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        state.Current, state.Total, state.CurrentName, state.Operation
                    });
                    await ctx.Response.WriteAsync($"data: {json}\n\n", ct);
                    await ctx.Response.Body.FlushAsync(ct);
                }
                else
                {
                    await ctx.Response.WriteAsync("data: null\n\n", ct);
                    await ctx.Response.Body.FlushAsync(ct);
                }
                await Task.Delay(300, ct);
            }
        });

        // Get contacts from cache (default) — fast, no Google API call
        group.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(new ContactsGetAll.Query(FromCache: true), ct));
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        // Fetch fresh contacts from Google API and cache them
        group.MapPost("/fetch", async (IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(new ContactsGetAll.Query(FromCache: false), ct));
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        // Fetch a single contact fresh from Google (after edit)
        group.MapGet("/{resourceName}", async (string resourceName, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                var result = await mediator.Send(new ContactGetOne.Query($"people/{resourceName}"), ct);
                return result is not null ? Results.Ok(result) : Results.NotFound();
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPut("/", async (ContactUpdate.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(cmd, ct);
                return Results.NoContent();
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapDelete("/{resourceName}", async (string resourceName, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new ContactDelete.Command($"people/{resourceName}"), ct);
                return Results.NoContent();
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPost("/split", async (ContactSplit.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(cmd, ct));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPost("/find-replace", async (ContactFindReplace.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(cmd, ct));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPost("/add-phone-prefix", async (ContactAddPhonePrefix.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(cmd, ct));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPost("/change-phone-type", async (ContactChangePhoneType.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(cmd, ct));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPost("/clean-phones", async (ContactCleanPhones.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(cmd, ct));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapPost("/batch-label", async (ContactBatchLabel.Command cmd, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await mediator.Send(cmd, ct));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });
    }
}
