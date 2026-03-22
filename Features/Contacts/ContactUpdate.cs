using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Google.Apis.PeopleService.v1.Data;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactUpdate
{
    public record Command(
        string ResourceName,
        string Etag,
        string FirstName,
        string? MiddleName,
        string LastName,
        string? HonorificPrefix,
        string? HonorificSuffix,
        List<ContactsGetAll.PhoneDto>? PhoneNumbers,
        List<ContactsGetAll.EmailDto>? Emails,
        List<AddressInput>? Addresses,
        string? Organization,
        string? JobTitle,
        string? Notes,
        string? Birthday,
        string? Nickname,
        List<ContactsGetAll.UrlDto>? Urls,
        List<ContactsGetAll.RelationDto>? Relations,
        string? Gender,
        List<string>? Occupations,
        List<ContactsGetAll.EventDto>? Events,
        List<ContactsGetAll.ImClientDto>? ImClients,
        List<ContactsGetAll.SipAddressDto>? SipAddresses,
        List<ContactsGetAll.ExternalIdDto>? ExternalIds,
        List<ContactsGetAll.UserDefinedDto>? UserDefined,
        string? FileAs,
        List<ContactsGetAll.LocationDto>? Locations,
        List<ContactsGetAll.CalendarUrlDto>? CalendarUrls,
        List<ContactsGetAll.ClientDataDto>? ClientData,
        List<ContactsGetAll.MiscKeywordDto>? MiscKeywords
    ) : IRequest;

    public record AddressInput(string Type, string StreetAddress, string City,
        string Region, string PostalCode, string Country, string CountryCode);

    internal sealed class Handler(GooglePeopleService peopleService)
        : IRequestHandler<Command>
    {
        public async Task Handle(Command request, CancellationToken token = default)
        {
            var person = new Person
            {
                ETag = request.Etag,
                Names = new List<Name>
                {
                    new()
                    {
                        GivenName = request.FirstName,
                        MiddleName = request.MiddleName ?? "",
                        FamilyName = request.LastName,
                        HonorificPrefix = request.HonorificPrefix ?? "",
                        HonorificSuffix = request.HonorificSuffix ?? ""
                    }
                }
            };

            var updateFields = new List<string> { "names" };

            if (request.PhoneNumbers != null)
            {
                person.PhoneNumbers = request.PhoneNumbers
                    .Select(p => new PhoneNumber { Value = p.Value, Type = p.Type })
                    .ToList();
                updateFields.Add("phoneNumbers");
            }

            if (request.Emails != null)
            {
                person.EmailAddresses = request.Emails
                    .Select(e => new EmailAddress { Value = e.Value, Type = e.Type })
                    .ToList();
                updateFields.Add("emailAddresses");
            }

            if (request.Addresses != null)
            {
                person.Addresses = request.Addresses
                    .Select(a => new Address
                    {
                        Type = a.Type,
                        StreetAddress = a.StreetAddress,
                        City = a.City,
                        Region = a.Region,
                        PostalCode = a.PostalCode,
                        Country = a.Country,
                        CountryCode = a.CountryCode
                    })
                    .ToList();
                updateFields.Add("addresses");
            }

            if (request.Organization != null || request.JobTitle != null)
            {
                person.Organizations = new List<Organization>
                {
                    new() { Name = request.Organization ?? "", Title = request.JobTitle ?? "" }
                };
                updateFields.Add("organizations");
            }

            if (request.Notes != null)
            {
                person.Biographies = new List<Biography>
                {
                    new() { Value = request.Notes, ContentType = "TEXT_PLAIN" }
                };
                updateFields.Add("biographies");
            }

            if (request.Birthday != null)
            {
                // Try to parse date — expected format: YYYY-MM-DD
                if (DateOnly.TryParse(request.Birthday, out var bd))
                {
                    person.Birthdays = new List<Birthday>
                    {
                        new() { Date = new Date { Year = bd.Year, Month = bd.Month, Day = bd.Day } }
                    };
                    updateFields.Add("birthdays");
                }
            }

            if (request.Nickname != null)
            {
                person.Nicknames = new List<Nickname>
                {
                    new() { Value = request.Nickname }
                };
                updateFields.Add("nicknames");
            }

            if (request.Urls != null)
            {
                person.Urls = request.Urls
                    .Select(u => new Url { Value = u.Value, Type = u.Type })
                    .ToList();
                updateFields.Add("urls");
            }

            if (request.Relations != null)
            {
                person.Relations = request.Relations
                    .Select(r => new Relation { Person = r.Person, Type = r.Type })
                    .ToList();
                updateFields.Add("relations");
            }

            if (request.Gender != null)
            {
                person.Genders = new List<Gender>
                {
                    new() { Value = request.Gender }
                };
                updateFields.Add("genders");
            }

            if (request.Occupations != null)
            {
                person.Occupations = request.Occupations
                    .Select(o => new Occupation { Value = o })
                    .ToList();
                updateFields.Add("occupations");
            }

            if (request.Events != null)
            {
                person.Events = request.Events
                    .Select(e =>
                    {
                        var ev = new Event { Type = e.Type };
                        if (DateOnly.TryParse(e.Date, out var d))
                            ev.Date = new Date { Year = d.Year, Month = d.Month, Day = d.Day };
                        return ev;
                    })
                    .ToList();
                updateFields.Add("events");
            }

            if (request.ImClients != null)
            {
                person.ImClients = request.ImClients
                    .Select(im => new ImClient { Username = im.Username, Protocol = im.Protocol, Type = im.Type })
                    .ToList();
                updateFields.Add("imClients");
            }

            if (request.SipAddresses != null)
            {
                person.SipAddresses = request.SipAddresses
                    .Select(s => new SipAddress { Value = s.Value, Type = s.Type })
                    .ToList();
                updateFields.Add("sipAddresses");
            }

            if (request.ExternalIds != null)
            {
                person.ExternalIds = request.ExternalIds
                    .Select(e => new ExternalId { Value = e.Value, Type = e.Type })
                    .ToList();
                updateFields.Add("externalIds");
            }

            if (request.UserDefined != null)
            {
                person.UserDefined = request.UserDefined
                    .Select(u => new UserDefined { Key = u.Key, Value = u.Value })
                    .ToList();
                updateFields.Add("userDefined");
            }

            if (request.FileAs != null)
            {
                person.FileAses = new List<FileAs>
                {
                    new() { Value = request.FileAs }
                };
                updateFields.Add("fileAses");
            }

            if (request.Locations != null)
            {
                person.Locations = request.Locations
                    .Select(l => new Location { Value = l.Value, Type = l.Type })
                    .ToList();
                updateFields.Add("locations");
            }

            if (request.CalendarUrls != null)
            {
                person.CalendarUrls = request.CalendarUrls
                    .Select(c => new CalendarUrl { Url = c.Url, Type = c.Type })
                    .ToList();
                updateFields.Add("calendarUrls");
            }

            if (request.ClientData != null)
            {
                person.ClientData = request.ClientData
                    .Select(c => new ClientData { Key = c.Key, Value = c.Value })
                    .ToList();
                updateFields.Add("clientData");
            }

            if (request.MiscKeywords != null)
            {
                person.MiscKeywords = request.MiscKeywords
                    .Select(m => new MiscKeyword { Value = m.Value, Type = m.Type })
                    .ToList();
                updateFields.Add("miscKeywords");
            }

            await peopleService.UpdateContactAsync(
                request.ResourceName, person, string.Join(",", updateFields), token);
        }
    }
}
