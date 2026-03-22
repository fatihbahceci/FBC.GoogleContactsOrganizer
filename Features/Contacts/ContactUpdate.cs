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
        string LastName,
        List<ContactsGetAll.PhoneDto>? PhoneNumbers,
        List<ContactsGetAll.EmailDto>? Emails,
        List<AddressInput>? Addresses,
        string? Organization,
        string? JobTitle,
        string? Notes,
        string? Birthday,
        string? Nickname,
        List<ContactsGetAll.UrlDto>? Urls,
        List<ContactsGetAll.RelationDto>? Relations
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
                    new() { GivenName = request.FirstName, FamilyName = request.LastName }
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

            await peopleService.UpdateContactAsync(
                request.ResourceName, person, string.Join(",", updateFields), token);
        }
    }
}
