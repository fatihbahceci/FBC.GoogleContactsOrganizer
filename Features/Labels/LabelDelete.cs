using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Labels;

public sealed class LabelDelete
{
    public record Command(string ResourceName) : IRequest;

    internal sealed class Handler(GooglePeopleService peopleService)
        : IRequestHandler<Command>
    {
        public async Task Handle(Command request, CancellationToken token = default)
        {
            await peopleService.DeleteLabelAsync(request.ResourceName, token);
        }
    }
}
