using FBC.GoogleContactsOrganizer.Data.Repositories;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Settings;

public sealed class SettingsGet
{
    public record Query() : IRequest<Dictionary<string, string>>;

    internal sealed class Handler(SettingRepository repo)
        : IRequestHandler<Query, Dictionary<string, string>>
    {
        // Keys that are safe to return to the frontend
        private static readonly HashSet<string> PublicKeys = new()
        {
            "ClientId", "ClientSecret", "AuthMode"
        };

        public async Task<Dictionary<string, string>> Handle(Query request, CancellationToken token = default)
        {
            var all = await repo.GetListAsync(
                predicate: x => PublicKeys.Contains(x.Key),
                enableTracking: false,
                cancellationToken: token);

            return all.Items.ToDictionary(s => s.Key, s => MaskSecret(s.Key, s.Value));
        }

        private static string MaskSecret(string key, string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (key == "ClientSecret" && value.Length > 6)
                return value[..3] + new string('*', value.Length - 6) + value[^3..];
            return value;
        }
    }
}
