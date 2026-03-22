using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Google.Apis.PeopleService.v1.Data;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactCleanPhones
{
    public record Command(
        List<string> ResourceNames,
        List<string> CharsToRemove
    ) : IRequest<CleanResult>;

    public record CleanResult(int UpdatedCount, int TotalPhonesFixed);

    internal sealed class Handler(GooglePeopleService peopleService, BulkProgressService progress)
        : IRequestHandler<Command, CleanResult>
    {
        public async Task<CleanResult> Handle(Command request, CancellationToken token = default)
        {
            if (request.CharsToRemove.Count == 0)
                return new CleanResult(0, 0);

            progress.Start("cleanPhones", request.ResourceNames.Count);
            progress.Update(0, "Loading contacts...");

            var allContacts = await peopleService.GetAllContactsAsync(token);
            var contactMap = allContacts
                .Where(c => c.ResourceName != null)
                .ToDictionary(c => c.ResourceName!);

            int updatedCount = 0;
            int totalPhonesFixed = 0;

            for (int i = 0; i < request.ResourceNames.Count; i++)
            {
                var rn = request.ResourceNames[i];
                if (!contactMap.TryGetValue(rn, out var contact)) continue;
                var displayName = contact.Names?.FirstOrDefault()?.DisplayName ?? rn;
                progress.Update(i + 1, displayName);

                if (contact.PhoneNumbers == null || contact.PhoneNumbers.Count == 0) continue;

                bool anyChanged = false;
                var cleanedPhones = new List<PhoneNumber>();

                foreach (var phone in contact.PhoneNumbers)
                {
                    var original = phone.Value ?? "";
                    var cleaned = original;
                    foreach (var ch in request.CharsToRemove)
                    {
                        cleaned = cleaned.Replace(ch, "");
                    }

                    if (cleaned != original)
                    {
                        anyChanged = true;
                        totalPhonesFixed++;
                    }

                    cleanedPhones.Add(new PhoneNumber { Value = cleaned, Type = phone.Type });
                }

                if (anyChanged)
                {
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        try
                        {
                            var updatePerson = new Person
                            {
                                ETag = contact.ETag,
                                PhoneNumbers = cleanedPhones
                            };
                            await peopleService.UpdateContactAsync(rn, updatePerson, "phoneNumbers", token);
                            updatedCount++;
                            break;
                        }
                        catch (Google.GoogleApiException ex) when (
                            ex.HttpStatusCode == System.Net.HttpStatusCode.BadGateway ||
                            ex.HttpStatusCode == System.Net.HttpStatusCode.ServiceUnavailable ||
                            ex.HttpStatusCode == (System.Net.HttpStatusCode)429)
                        {
                            if (attempt < 2)
                                await Task.Delay((attempt + 1) * 1500, token);
                        }
                    }
                    await Task.Delay(200, token);
                }
            }

            progress.Complete();
            return new CleanResult(updatedCount, totalPhonesFixed);
        }
    }
}
