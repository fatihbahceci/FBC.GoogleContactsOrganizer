using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Auth;

public sealed class AuthStatus
{
    public record Query() : IRequest<AuthStatusResult>;
    public record AuthStatusResult(bool IsAuthenticated, string? Email);

    internal sealed class Handler(GoogleAuthService authService, GooglePeopleService peopleService)
        : IRequestHandler<Query, AuthStatusResult>
    {
        public async Task<AuthStatusResult> Handle(Query request, CancellationToken token = default)
        {
            var isAuth = await authService.IsAuthenticatedAsync(token);
            string? email = null;

            if (isAuth)
            {
                // Try to get cached email first
                email = await authService.GetSettingAsync("ConnectedEmail", token);
                if (string.IsNullOrEmpty(email))
                {
                    // Fetch from Google and cache
                    email = await peopleService.GetConnectedEmailAsync(token);
                    if (!string.IsNullOrEmpty(email))
                        await authService.SetSettingAsync("ConnectedEmail", email, token);
                }
            }

            return new AuthStatusResult(isAuth, email);
        }
    }
}
