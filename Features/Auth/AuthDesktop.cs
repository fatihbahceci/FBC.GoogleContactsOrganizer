using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Auth;

public sealed class AuthDesktop
{
    public record Command() : IRequest;

    internal sealed class Handler(GoogleAuthService authService)
        : IRequestHandler<Command>
    {
        public async Task Handle(Command request, CancellationToken token = default)
        {
            await authService.AuthorizeDesktopAsync(token);
        }
    }
}
