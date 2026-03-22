using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Settings;

public sealed class SettingsUpdate
{
    public record Command(string? ClientId, string? ClientSecret, string? AuthMode) : IRequest;

    internal sealed class Handler(GoogleAuthService authService)
        : IRequestHandler<Command>
    {
        public async Task Handle(Command request, CancellationToken token = default)
        {
            if (!string.IsNullOrWhiteSpace(request.ClientId))
                await authService.SetSettingAsync("ClientId", request.ClientId.Trim(), token);

            if (!string.IsNullOrWhiteSpace(request.ClientSecret))
                await authService.SetSettingAsync("ClientSecret", request.ClientSecret.Trim(), token);

            if (!string.IsNullOrWhiteSpace(request.AuthMode))
                await authService.SetSettingAsync("AuthMode", request.AuthMode.Trim(), token);
        }
    }
}
