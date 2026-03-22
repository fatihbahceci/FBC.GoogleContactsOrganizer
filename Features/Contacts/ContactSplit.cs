using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Google.Apis.PeopleService.v1.Data;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactSplit
{
    public record Command(
        List<string> ResourceNames,
        bool CopyOtherFields,
        bool KeepSameLabels,
        bool AddExtraLabel,
        string? ExtraLabelResourceName,
        string? NewLabelName
    ) : IRequest<SplitResult>;

    public record SplitResult(int OriginalCount, int NewContactsCreated, string? NewLabelCreated);

    internal sealed class Handler(GooglePeopleService peopleService, BulkProgressService progress)
        : IRequestHandler<Command, SplitResult>
    {
        public async Task<SplitResult> Handle(Command request, CancellationToken token = default)
        {
            progress.Start("split", request.ResourceNames.Count);
            progress.Update(0, "Loading contacts...");

            var allContacts = await peopleService.GetAllContactsAsync(token);
            var contactMap = allContacts
                .Where(c => c.ResourceName != null)
                .ToDictionary(c => c.ResourceName!);

            string? extraLabelRn = request.ExtraLabelResourceName;

            // Create new label only if no existing label was selected and a name was provided
            string? newLabelCreated = null;
            if (request.AddExtraLabel && string.IsNullOrEmpty(extraLabelRn) && !string.IsNullOrEmpty(request.NewLabelName))
            {
                try
                {
                    var newLabel = await peopleService.CreateLabelAsync(request.NewLabelName, token);
                    extraLabelRn = newLabel.ResourceName;
                    newLabelCreated = request.NewLabelName;
                }
                catch (Google.GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.Conflict)
                {
                    // Label already exists — find it by name
                    var allLabels = await peopleService.GetAllLabelsAsync(token);
                    var existing = allLabels.FirstOrDefault(l =>
                        string.Equals(l.Name, request.NewLabelName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(l.FormattedName, request.NewLabelName, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        extraLabelRn = existing.ResourceName;
                        newLabelCreated = request.NewLabelName;
                    }
                }
            }

            int newContactsCreated = 0;

            for (int ri = 0; ri < request.ResourceNames.Count; ri++)
            {
                var rn = request.ResourceNames[ri];
                if (!contactMap.TryGetValue(rn, out var contact)) continue;
                var displayName = contact.Names?.FirstOrDefault()?.DisplayName ?? rn;
                progress.Update(ri + 1, displayName);
                if (contact.PhoneNumbers == null || contact.PhoneNumbers.Count <= 1) continue;

                var phones = contact.PhoneNumbers.ToList();
                var lastName = contact.Names?.FirstOrDefault()?.FamilyName ?? "";
                var firstName = contact.Names?.FirstOrDefault()?.GivenName ?? "";

                // Keep first phone on original, create new contacts for rest
                for (int i = 1; i < phones.Count; i++)
                {
                    var newPerson = new Person
                    {
                        Names = new List<Name>
                        {
                            new()
                            {
                                GivenName = firstName,
                                FamilyName = $"{lastName} ({i + 1})"
                            }
                        },
                        // Copy only value+type, strip metadata/source to avoid Google API errors
                        PhoneNumbers = new List<PhoneNumber>
                        {
                            new() { Value = phones[i].Value, Type = phones[i].Type }
                        }
                    };

                    if (request.CopyOtherFields)
                    {
                        if (contact.EmailAddresses?.Count > 0)
                            newPerson.EmailAddresses = contact.EmailAddresses
                                .Select(e => new EmailAddress { Value = e.Value, Type = e.Type }).ToList();
                        if (contact.Addresses?.Count > 0)
                            newPerson.Addresses = contact.Addresses
                                .Select(a => new Address
                                {
                                    StreetAddress = a.StreetAddress, City = a.City, Region = a.Region,
                                    PostalCode = a.PostalCode, Country = a.Country, CountryCode = a.CountryCode,
                                    Type = a.Type
                                }).ToList();
                        if (contact.Organizations?.Count > 0)
                            newPerson.Organizations = contact.Organizations
                                .Select(o => new Organization { Name = o.Name, Title = o.Title, Type = o.Type }).ToList();
                        if (contact.Birthdays?.Count > 0)
                            newPerson.Birthdays = contact.Birthdays
                                .Select(b => new Birthday { Date = b.Date, Text = b.Text }).ToList();
                        if (contact.Biographies?.Count > 0)
                            newPerson.Biographies = contact.Biographies
                                .Select(b => new Biography { Value = b.Value, ContentType = b.ContentType }).ToList();
                        if (contact.Nicknames?.Count > 0)
                            newPerson.Nicknames = contact.Nicknames
                                .Select(n => new Nickname { Value = n.Value }).ToList();
                        if (contact.Urls?.Count > 0)
                            newPerson.Urls = contact.Urls
                                .Select(u => new Url { Value = u.Value, Type = u.Type }).ToList();
                        if (contact.Relations?.Count > 0)
                            newPerson.Relations = contact.Relations
                                .Select(r => new Relation { Person = r.Person, Type = r.Type }).ToList();
                    }

                    Person? created = null;
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        try
                        {
                            created = await peopleService.CreateContactAsync(newPerson, token);
                            newContactsCreated++;
                            break;
                        }
                        catch (Google.GoogleApiException ex) when (
                            ex.HttpStatusCode == System.Net.HttpStatusCode.BadGateway ||
                            ex.HttpStatusCode == System.Net.HttpStatusCode.ServiceUnavailable ||
                            ex.HttpStatusCode == (System.Net.HttpStatusCode)429)
                        {
                            if (attempt < 2) await Task.Delay((attempt + 1) * 1500, token);
                        }
                    }
                    if (created == null) continue;
                    await Task.Delay(200, token);

                    // Add labels to new contact
                    var labelsToAdd = new List<string>();

                    if (request.KeepSameLabels && contact.Memberships != null)
                    {
                        labelsToAdd.AddRange(
                            contact.Memberships
                                .Where(m => m.ContactGroupMembership != null)
                                .Select(m => m.ContactGroupMembership.ContactGroupResourceName)
                                .Where(r => r != null && !r.Contains("myContacts"))!
                        );
                    }

                    if (request.AddExtraLabel && !string.IsNullOrEmpty(extraLabelRn))
                    {
                        if (!labelsToAdd.Contains(extraLabelRn))
                            labelsToAdd.Add(extraLabelRn);
                    }

                    foreach (var labelRn in labelsToAdd)
                    {
                        try
                        {
                            await peopleService.AddContactsToLabelAsync(
                                labelRn, new List<string> { created.ResourceName! }, token);
                        }
                        catch { /* label might not exist, skip */ }
                    }
                }

                // Update original to keep only first phone
                var updatePerson = new Person
                {
                    ETag = contact.ETag,
                    PhoneNumbers = new List<PhoneNumber> { phones[0] }
                };
                await peopleService.UpdateContactAsync(rn, updatePerson, "phoneNumbers", token);
            }

            progress.Complete();
            return new SplitResult(request.ResourceNames.Count, newContactsCreated, newLabelCreated);
        }
    }
}
