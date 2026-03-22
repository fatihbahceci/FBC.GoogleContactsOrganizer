using System.Text.Json;
using FBC.GoogleContactsOrganizer.Data;
using FBC.GoogleContactsOrganizer.Models;
using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Microsoft.EntityFrameworkCore;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactsGetAll
{
    /// <summary>When FromCache is true, returns cached contacts from DB. When false, fetches from Google and caches.</summary>
    public record Query(bool FromCache = true) : IRequest<List<ContactDto>>;

    public record ContactDto(
        string ResourceName,
        string Etag,
        string FirstName,
        string MiddleName,
        string LastName,
        string HonorificPrefix,
        string HonorificSuffix,
        string DisplayName,
        List<PhoneDto> PhoneNumbers,
        List<EmailDto> Emails,
        string Organization,
        string JobTitle,
        List<AddressDto> Addresses,
        string Birthday,
        string Notes,
        List<LabelMembershipDto> Labels,
        string Nickname,
        List<UrlDto> Urls,
        List<RelationDto> Relations,
        string PhotoUrl,
        string Gender,
        List<string> Occupations,
        List<EventDto> Events,
        List<ImClientDto> ImClients,
        List<SipAddressDto> SipAddresses,
        List<ExternalIdDto> ExternalIds,
        List<UserDefinedDto> UserDefined,
        string FileAs,
        List<LocationDto> Locations,
        List<CalendarUrlDto> CalendarUrls,
        List<ClientDataDto> ClientData,
        List<MiscKeywordDto> MiscKeywords
    );

    public record PhoneDto(string Value, string Type);
    public record EmailDto(string Value, string Type);
    public record AddressDto(string FormattedValue, string Type, string StreetAddress, string City,
        string Region, string PostalCode, string Country, string CountryCode);
    public record LabelMembershipDto(string ResourceName, string Name);
    public record UrlDto(string Value, string Type);
    public record RelationDto(string Person, string Type);
    public record EventDto(string Date, string Type);
    public record ImClientDto(string Username, string Protocol, string Type);
    public record SipAddressDto(string Value, string Type);
    public record ExternalIdDto(string Value, string Type);
    public record UserDefinedDto(string Key, string Value);
    public record LocationDto(string Value, string Type);
    public record CalendarUrlDto(string Url, string Type);
    public record ClientDataDto(string Key, string Value);
    public record MiscKeywordDto(string Value, string Type);

    internal sealed class Handler(GooglePeopleService peopleService, AppDbContext db)
        : IRequestHandler<Query, List<ContactDto>>
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public async Task<List<ContactDto>> Handle(Query request, CancellationToken token = default)
        {
            if (request.FromCache)
            {
                return await GetFromCacheAsync(token);
            }

            return await FetchAndCacheAsync(token);
        }

        private async Task<List<ContactDto>> GetFromCacheAsync(CancellationToken ct)
        {
            var cached = await db.CachedContacts.AsNoTracking().ToListAsync(ct);
            if (cached.Count == 0)
            {
                // No cache yet, fetch from Google
                return await FetchAndCacheAsync(ct);
            }

            return cached.Select(c =>
                JsonSerializer.Deserialize<ContactDto>(c.JsonData, JsonOpts)!).ToList();
        }

        private async Task<List<ContactDto>> FetchAndCacheAsync(CancellationToken ct)
        {
            var contacts = await peopleService.GetAllContactsAsync(ct);
            var labels = await peopleService.GetAllLabelsAsync(ct);
            var labelMap = labels.ToDictionary(
                l => l.ResourceName ?? "",
                l => l.Name ?? l.FormattedName ?? "");

            var dtos = contacts.Select(p => MapPersonToDto(p, labelMap)).ToList();

            // Clear old cache and store new
            db.CachedContacts.RemoveRange(db.CachedContacts);
            await db.SaveChangesAsync(ct);

            var now = DateTime.UtcNow;
            foreach (var dto in dtos)
            {
                db.CachedContacts.Add(new CachedContact
                {
                    ResourceName = dto.ResourceName,
                    JsonData = JsonSerializer.Serialize(dto, JsonOpts),
                    FetchedAt = now
                });
            }
            await db.SaveChangesAsync(ct);

            return dtos;
        }

        public static ContactDto MapPersonToDto(Google.Apis.PeopleService.v1.Data.Person p,
            Dictionary<string, string> labelMap)
        {
            var name = p.Names?.FirstOrDefault();
            var org = p.Organizations?.FirstOrDefault();

            var memberLabels = (p.Memberships ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.Membership>())
                .Where(m => m.ContactGroupMembership != null)
                .Select(m =>
                {
                    var rn = m.ContactGroupMembership.ContactGroupResourceName ?? "";
                    labelMap.TryGetValue(rn, out var labelName);
                    return new LabelMembershipDto(rn, labelName ?? rn);
                })
                .Where(l => !l.ResourceName.Contains("myContacts"))
                .ToList();

            return new ContactDto(
                ResourceName: p.ResourceName ?? "",
                Etag: p.ETag ?? "",
                FirstName: name?.GivenName ?? "",
                MiddleName: name?.MiddleName ?? "",
                LastName: name?.FamilyName ?? "",
                HonorificPrefix: name?.HonorificPrefix ?? "",
                HonorificSuffix: name?.HonorificSuffix ?? "",
                DisplayName: name?.DisplayName ?? "",
                PhoneNumbers: (p.PhoneNumbers ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.PhoneNumber>())
                    .Select(ph => new PhoneDto(ph.Value ?? "", ph.Type ?? "")).ToList(),
                Emails: (p.EmailAddresses ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.EmailAddress>())
                    .Select(e => new EmailDto(e.Value ?? "", e.Type ?? "")).ToList(),
                Organization: org?.Name ?? "",
                JobTitle: org?.Title ?? "",
                Addresses: (p.Addresses ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.Address>())
                    .Select(a => new AddressDto(
                        a.FormattedValue ?? "",
                        a.Type ?? "",
                        a.StreetAddress ?? "",
                        a.City ?? "",
                        a.Region ?? "",
                        a.PostalCode ?? "",
                        a.Country ?? "",
                        a.CountryCode ?? ""
                    )).ToList(),
                Birthday: p.Birthdays?.FirstOrDefault()?.Text ?? "",
                Notes: p.Biographies?.FirstOrDefault()?.Value ?? "",
                Labels: memberLabels,
                Nickname: p.Nicknames?.FirstOrDefault()?.Value ?? "",
                Urls: (p.Urls ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.Url>())
                    .Select(u => new UrlDto(u.Value ?? "", u.Type ?? "")).ToList(),
                Relations: (p.Relations ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.Relation>())
                    .Select(r => new RelationDto(r.Person ?? "", r.Type ?? "")).ToList(),
                PhotoUrl: p.Photos?.FirstOrDefault()?.Url ?? "",
                Gender: p.Genders?.FirstOrDefault()?.Value ?? "",
                Occupations: (p.Occupations ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.Occupation>())
                    .Select(o => o.Value ?? "").Where(v => v != "").ToList(),
                Events: (p.Events ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.Event>())
                    .Select(e =>
                    {
                        var d = e.Date;
                        string dateStr;
                        if (d == null)
                            dateStr = "";
                        else if (d.Year == null || d.Year == 0)
                            dateStr = $"{d.Month:00}-{d.Day:00}";
                        else
                            dateStr = $"{d.Year:0000}-{d.Month:00}-{d.Day:00}";
                        return new EventDto(dateStr, e.Type ?? "");
                    }).ToList(),
                ImClients: (p.ImClients ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.ImClient>())
                    .Select(im => new ImClientDto(im.Username ?? "", im.Protocol ?? "", im.Type ?? "")).ToList(),
                SipAddresses: (p.SipAddresses ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.SipAddress>())
                    .Select(s => new SipAddressDto(s.Value ?? "", s.Type ?? "")).ToList(),
                ExternalIds: (p.ExternalIds ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.ExternalId>())
                    .Select(e => new ExternalIdDto(e.Value ?? "", e.Type ?? "")).ToList(),
                UserDefined: (p.UserDefined ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.UserDefined>())
                    .Select(u => new UserDefinedDto(u.Key ?? "", u.Value ?? "")).ToList(),
                FileAs: p.FileAses?.FirstOrDefault()?.Value ?? "",
                Locations: (p.Locations ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.Location>())
                    .Select(l => new LocationDto(l.Value ?? "", l.Type ?? "")).ToList(),
                CalendarUrls: (p.CalendarUrls ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.CalendarUrl>())
                    .Select(c => new CalendarUrlDto(c.Url ?? "", c.Type ?? "")).ToList(),
                ClientData: (p.ClientData ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.ClientData>())
                    .Select(c => new ClientDataDto(c.Key ?? "", c.Value ?? "")).ToList(),
                MiscKeywords: (p.MiscKeywords ?? Enumerable.Empty<Google.Apis.PeopleService.v1.Data.MiscKeyword>())
                    .Select(m => new MiscKeywordDto(m.Value ?? "", m.Type ?? "")).ToList()
            );
        }
    }
}
