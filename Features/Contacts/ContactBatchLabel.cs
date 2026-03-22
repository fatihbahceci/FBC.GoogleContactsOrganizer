using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactBatchLabel
{
    public record Command(
        List<string> ContactResourceNames,
        List<string>? LabelsToAdd,
        List<string>? LabelsToRemove
    ) : IRequest<BatchLabelResult>;

    public record BatchLabelResult(int ContactsProcessed, int LabelsAdded, int LabelsRemoved);

    internal sealed class Handler(GooglePeopleService peopleService)
        : IRequestHandler<Command, BatchLabelResult>
    {
        public async Task<BatchLabelResult> Handle(Command request, CancellationToken token = default)
        {
            int labelsAdded = 0;
            int labelsRemoved = 0;

            if (request.LabelsToAdd?.Count > 0)
            {
                foreach (var labelRn in request.LabelsToAdd)
                {
                    await peopleService.AddContactsToLabelAsync(
                        labelRn, request.ContactResourceNames, token);
                    labelsAdded++;
                }
            }

            if (request.LabelsToRemove?.Count > 0)
            {
                foreach (var labelRn in request.LabelsToRemove)
                {
                    await peopleService.RemoveContactsFromLabelAsync(
                        labelRn, request.ContactResourceNames, token);
                    labelsRemoved++;
                }
            }

            return new BatchLabelResult(request.ContactResourceNames.Count, labelsAdded, labelsRemoved);
        }
    }
}
