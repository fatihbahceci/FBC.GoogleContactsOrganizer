using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Google.Apis.PeopleService.v1.Data;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactAddPhonePrefix
{
    public record Command(
        List<string> ResourceNames,
        string Prefix,
        bool OnlyIfMissing
    ) : IRequest<PrefixResult>;

    public record PrefixResult(int UpdatedCount, int PhonesChanged);

    internal sealed class Handler(GooglePeopleService peopleService, BulkProgressService progress)
        : IRequestHandler<Command, PrefixResult>
    {
        public async Task<PrefixResult> Handle(Command request, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(request.Prefix))
                return new PrefixResult(0, 0);

            progress.Start("addPrefix", request.ResourceNames.Count);
            progress.Update(0, "Loading contacts...");

            var allContacts = await peopleService.GetAllContactsAsync(token);
            var contactMap = allContacts
                .Where(c => c.ResourceName != null)
                .ToDictionary(c => c.ResourceName!);

            int updatedCount = 0;
            int phonesChanged = 0;

            for (int i = 0; i < request.ResourceNames.Count; i++)
            {
                var rn = request.ResourceNames[i];
                if (!contactMap.TryGetValue(rn, out var contact)) continue;
                var displayName = contact.Names?.FirstOrDefault()?.DisplayName ?? rn;
                progress.Update(i + 1, displayName);

                if (contact.PhoneNumbers == null || contact.PhoneNumbers.Count == 0) continue;

                bool anyChanged = false;
                var updatedPhones = new List<PhoneNumber>();

                foreach (var phone in contact.PhoneNumbers)
                {
                    var value = phone.Value ?? "";
                    var stripped = value.Replace(" ", "");

                    bool shouldAdd;
                    if (request.OnlyIfMissing)
                    {
                        shouldAdd = !stripped.StartsWith(request.Prefix, StringComparison.Ordinal);
                    }
                    else
                    {
                        shouldAdd = true;
                    }

                    if (shouldAdd)
                    {
                        value = request.Prefix + value;
                        anyChanged = true;
                        phonesChanged++;
                    }

                    updatedPhones.Add(new PhoneNumber { Value = value, Type = phone.Type });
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
                                PhoneNumbers = updatedPhones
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
            return new PrefixResult(updatedCount, phonesChanged);
        }
    }
}
