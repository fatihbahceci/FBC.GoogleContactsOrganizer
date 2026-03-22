using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Labels;

public sealed class LabelCreate
{
    public record Command(string Name) : IRequest<LabelsGetAll.LabelDto>;

    internal sealed class Handler(GooglePeopleService peopleService)
        : IRequestHandler<Command, LabelsGetAll.LabelDto>
    {
        public async Task<LabelsGetAll.LabelDto> Handle(Command request, CancellationToken token = default)
        {
            try
            {
                var label = await peopleService.CreateLabelAsync(request.Name, token);
                return new LabelsGetAll.LabelDto(
                    label.ResourceName ?? "",
                    label.Name ?? "",
                    0,
                    label.GroupType ?? "USER_CONTACT_GROUP");
            }
            catch (Google.GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.Conflict)
            {
                // Label already exists — find and return it
                var allLabels = await peopleService.GetAllLabelsAsync(token);
                var existing = allLabels.FirstOrDefault(l =>
                    string.Equals(l.Name, request.Name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(l.FormattedName, request.Name, StringComparison.OrdinalIgnoreCase));

                if (existing != null)
                {
                    return new LabelsGetAll.LabelDto(
                        existing.ResourceName ?? "",
                        existing.Name ?? existing.FormattedName ?? "",
                        (int)(existing.MemberCount ?? 0),
                        existing.GroupType ?? "USER_CONTACT_GROUP");
                }

                throw; // re-throw if we can't find it
            }
        }
    }
}
