using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Auth;

public sealed class AuthEndpoint : IEndpoint
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        // Web flow: redirect to Google consent screen
        group.MapGet("/start", async (IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                var url = await mediator.Send(new AuthStart.Query(), ct);
                return Results.Redirect(url);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        // Web flow: handle OAuth callback
        group.MapGet("/callback", async (string? code, string? error, IMediator mediator, CancellationToken ct) =>
        {
            if (!string.IsNullOrEmpty(error))
                return Results.Redirect("/?auth=error&message=" + Uri.EscapeDataString(error));

            if (string.IsNullOrEmpty(code))
                return Results.Redirect("/?auth=error&message=No+code+received");

            try
            {
                await mediator.Send(new AuthCallback.Command(code), ct);
                return Results.Redirect("/?auth=success");
            }
            catch (Exception ex)
            {
                return Results.Redirect("/?auth=error&message=" + Uri.EscapeDataString(ex.Message));
            }
        });

        // Desktop flow: opens browser, listens on loopback, handles everything
        group.MapPost("/desktop", async (IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new AuthDesktop.Command(), ct);
                return Results.Ok(true);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        group.MapGet("/status", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new AuthStatus.Query(), ct)));

        group.MapPost("/disconnect", async (IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new AuthDisconnect.Command(), ct);
            return Results.Ok();
        });
    }
}
