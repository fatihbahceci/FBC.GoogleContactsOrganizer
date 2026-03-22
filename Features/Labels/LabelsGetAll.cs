using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;

namespace FBC.GoogleContactsOrganizer.Features.Labels;

public sealed class LabelsGetAll
{
    public record Query() : IRequest<List<LabelDto>>;

    public record LabelDto(string ResourceName, string Name, int MemberCount, string GroupType);

    internal sealed class Handler(GooglePeopleService peopleService)
        : IRequestHandler<Query, List<LabelDto>>
    {
        public async Task<List<LabelDto>> Handle(Query request, CancellationToken token = default)
        {
            var labels = await peopleService.GetAllLabelsAsync(token);
            return labels
                .Where(l => l.GroupType != "SYSTEM_CONTACT_GROUP" || l.ResourceName == "contactGroups/starred")
                .Select(l => new LabelDto(
                    l.ResourceName ?? "",
                    l.Name ?? l.FormattedName ?? "",
                    l.MemberCount ?? 0,
                    l.GroupType ?? ""))
                .OrderBy(l => l.Name)
                .ToList();
        }
    }
}
