using System.Text.Json;
using FBC.GoogleContactsOrganizer.Data;
using FBC.GoogleContactsOrganizer.Models;
using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Microsoft.EntityFrameworkCore;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

/// <summary>
/// Fetches a single contact from Google, updates the local cache, and returns the DTO.
/// </summary>
public sealed class ContactGetOne
{
    public record Query(string ResourceName) : IRequest<ContactsGetAll.ContactDto?>;

    internal sealed class Handler(GooglePeopleService peopleService, AppDbContext db)
        : IRequestHandler<Query, ContactsGetAll.ContactDto?>
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public async Task<ContactsGetAll.ContactDto?> Handle(Query request, CancellationToken token = default)
        {
            try
            {
                var person = await peopleService.GetContactAsync(request.ResourceName, token);
                var labels = await peopleService.GetAllLabelsAsync(token);
                var labelMap = labels.ToDictionary(
                    l => l.ResourceName ?? "",
                    l => l.Name ?? l.FormattedName ?? "");

                var dto = ContactsGetAll.Handler.MapPersonToDto(person, labelMap);

                // Update in cache
                var cached = await db.CachedContacts
                    .FirstOrDefaultAsync(c => c.ResourceName == request.ResourceName, token);
                var json = JsonSerializer.Serialize(dto, JsonOpts);
                if (cached is not null)
                {
                    cached.JsonData = json;
                    cached.FetchedAt = DateTime.UtcNow;
                }
                else
                {
                    db.CachedContacts.Add(new CachedContact
                    {
                        ResourceName = dto.ResourceName,
                        JsonData = json,
                        FetchedAt = DateTime.UtcNow
                    });
                }
                await db.SaveChangesAsync(token);

                return dto;
            }
            catch
            {
                return null;
            }
        }
    }
}
