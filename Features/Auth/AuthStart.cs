using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Auth;

public sealed class AuthStart
{
    public record Query() : IRequest<string>;

    internal sealed class Handler(GoogleAuthService authService)
        : IRequestHandler<Query, string>
    {
        public async Task<string> Handle(Query request, CancellationToken token = default)
        {
            return await authService.GetAuthorizationUrlAsync(token);
        }
    }
}
