using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactDelete
{
    public record Command(string ResourceName) : IRequest;

    internal sealed class Handler(GooglePeopleService peopleService)
        : IRequestHandler<Command>
    {
        public async Task Handle(Command request, CancellationToken token = default)
        {
            await peopleService.DeleteContactAsync(request.ResourceName, token);
        }
    }
}
