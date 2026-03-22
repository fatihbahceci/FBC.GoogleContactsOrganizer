using FBC.DBRepository;
using FBC.GoogleContactsOrganizer.Data.Repositories;
using FBC.GoogleContactsOrganizer.Models;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.ViewPreferences;

public sealed class ViewPreferencesUpdate
{
    public record Command(Dictionary<string, string> Preferences) : IRequest;

    internal sealed class Handler(ViewPreferenceRepository repo)
        : IRequestHandler<Command>
    {
        public async Task Handle(Command request, CancellationToken token = default)
        {
            foreach (var (key, value) in request.Preferences)
            {
                var existing = await repo.GetAsync(x => x.Key == key, cancellationToken: token);
                if (existing is null)
                {
                    existing = new ViewPreference { Key = key, Value = value };
                    await repo.ApplyOperation(EntityOperation.Create, existing, alsoValidate: false);
                }
                else
                {
                    existing.Value = value;
                    await repo.ApplyOperation(EntityOperation.Update, existing, alsoValidate: false);
                }
            }
        }
    }
}
