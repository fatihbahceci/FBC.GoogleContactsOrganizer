using FBC.GoogleContactsOrganizer.Data.Repositories;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.ViewPreferences;

public sealed class ViewPreferencesGet
{
    public record Query() : IRequest<Dictionary<string, string>>;

    internal sealed class Handler(ViewPreferenceRepository repo)
        : IRequestHandler<Query, Dictionary<string, string>>
    {
        public async Task<Dictionary<string, string>> Handle(Query request, CancellationToken token = default)
        {
            var all = await repo.GetListAsync(
                enableTracking: false,
                cancellationToken: token);

            return all.Items.ToDictionary(v => v.Key, v => v.Value);
        }
    }
}
