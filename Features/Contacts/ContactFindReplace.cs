using FBC.GoogleContactsOrganizer.Services;
using FBC.Mediator;
using Google.Apis.PeopleService.v1.Data;

namespace FBC.GoogleContactsOrganizer.Features.Contacts;

public sealed class ContactFindReplace
{
    public record Command(
        List<string> ResourceNames,
        string Field,           // "firstName", "middleName", "lastName", "honorificPrefix", "honorificSuffix", "phone", "email", "organization", "jobTitle", "notes", "nickname", "gender", "fileAs", "occupation"
        string Find,
        string Replace,
        bool CaseSensitive,
        bool WholeField         // true = replace entire field value if it matches, false = substring replace
    ) : IRequest<FindReplaceResult>;

    public record FindReplaceResult(int ContactsUpdated, int ReplacementsMade);

    internal sealed class Handler(GooglePeopleService peopleService, BulkProgressService progress)
        : IRequestHandler<Command, FindReplaceResult>
    {
        public async Task<FindReplaceResult> Handle(Command request, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(request.Find))
                return new FindReplaceResult(0, 0);

            progress.Start("findReplace", request.ResourceNames.Count);
            progress.Update(0, "Loading contacts...");

            var allContacts = await peopleService.GetAllContactsAsync(token);
            var contactMap = allContacts
                .Where(c => c.ResourceName != null)
                .ToDictionary(c => c.ResourceName!);

            int contactsUpdated = 0;
            int replacementsMade = 0;
            var comparison = request.CaseSensitive
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;

            for (int i = 0; i < request.ResourceNames.Count; i++)
            {
                var rn = request.ResourceNames[i];
                if (!contactMap.TryGetValue(rn, out var contact)) continue;
                var displayName = contact.Names?.FirstOrDefault()?.DisplayName ?? rn;
                progress.Update(i + 1, displayName);

                var (person, updateFields, count) = BuildUpdate(contact, request, comparison);
                if (count == 0) continue;

                replacementsMade += count;

                for (int attempt = 0; attempt < 3; attempt++)
                {
                    try
                    {
                        person.ETag = contact.ETag;
                        await peopleService.UpdateContactAsync(rn, person, string.Join(",", updateFields), token);
                        contactsUpdated++;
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
                await Task.Delay(200, token);
            }

            progress.Complete();
            return new FindReplaceResult(contactsUpdated, replacementsMade);
        }

        private static (Person person, List<string> updateFields, int replacements) BuildUpdate(
            Person contact, Command req, StringComparison comparison)
        {
            var person = new Person();
            var fields = new List<string>();
            int count = 0;

            switch (req.Field)
            {
                case "firstName":
                case "middleName":
                case "lastName":
                case "honorificPrefix":
                case "honorificSuffix":
                {
                    var name = contact.Names?.FirstOrDefault();
                    if (name == null) break;
                    var first = name.GivenName ?? "";
                    var middle = name.MiddleName ?? "";
                    var last = name.FamilyName ?? "";
                    var prefix = name.HonorificPrefix ?? "";
                    var suffix = name.HonorificSuffix ?? "";

                    string target = req.Field switch
                    {
                        "firstName" => first,
                        "middleName" => middle,
                        "lastName" => last,
                        "honorificPrefix" => prefix,
                        "honorificSuffix" => suffix,
                        _ => ""
                    };

                    var (newVal, cnt) = DoReplace(target, req.Find, req.Replace, req.WholeField, comparison);
                    if (cnt > 0)
                    {
                        var n = new Name
                        {
                            GivenName = req.Field == "firstName" ? newVal : first,
                            MiddleName = req.Field == "middleName" ? newVal : middle,
                            FamilyName = req.Field == "lastName" ? newVal : last,
                            HonorificPrefix = req.Field == "honorificPrefix" ? newVal : prefix,
                            HonorificSuffix = req.Field == "honorificSuffix" ? newVal : suffix
                        };
                        person.Names = new List<Name> { n };
                        fields.Add("names");
                        count += cnt;
                    }
                    break;
                }

                case "phone":
                {
                    if (contact.PhoneNumbers == null || contact.PhoneNumbers.Count == 0) break;
                    var phones = new List<PhoneNumber>();
                    bool any = false;
                    foreach (var p in contact.PhoneNumbers)
                    {
                        var (newVal, c) = DoReplace(p.Value ?? "", req.Find, req.Replace, req.WholeField, comparison);
                        phones.Add(new PhoneNumber { Value = newVal, Type = p.Type });
                        if (c > 0) { any = true; count += c; }
                    }
                    if (any) { person.PhoneNumbers = phones; fields.Add("phoneNumbers"); }
                    break;
                }

                case "email":
                {
                    if (contact.EmailAddresses == null || contact.EmailAddresses.Count == 0) break;
                    var emails = new List<EmailAddress>();
                    bool any = false;
                    foreach (var e in contact.EmailAddresses)
                    {
                        var (newVal, c) = DoReplace(e.Value ?? "", req.Find, req.Replace, req.WholeField, comparison);
                        emails.Add(new EmailAddress { Value = newVal, Type = e.Type });
                        if (c > 0) { any = true; count += c; }
                    }
                    if (any) { person.EmailAddresses = emails; fields.Add("emailAddresses"); }
                    break;
                }

                case "organization":
                {
                    var org = contact.Organizations?.FirstOrDefault();
                    if (org == null) break;
                    var (newVal, c) = DoReplace(org.Name ?? "", req.Find, req.Replace, req.WholeField, comparison);
                    if (c > 0)
                    {
                        person.Organizations = new List<Organization> { new() { Name = newVal, Title = org.Title } };
                        fields.Add("organizations");
                        count += c;
                    }
                    break;
                }

                case "jobTitle":
                {
                    var org = contact.Organizations?.FirstOrDefault();
                    if (org == null) break;
                    var (newVal, c) = DoReplace(org.Title ?? "", req.Find, req.Replace, req.WholeField, comparison);
                    if (c > 0)
                    {
                        person.Organizations = new List<Organization> { new() { Name = org.Name, Title = newVal } };
                        fields.Add("organizations");
                        count += c;
                    }
                    break;
                }

                case "notes":
                {
                    var bio = contact.Biographies?.FirstOrDefault()?.Value ?? "";
                    var (newVal, c) = DoReplace(bio, req.Find, req.Replace, req.WholeField, comparison);
                    if (c > 0)
                    {
                        person.Biographies = new List<Biography> { new() { Value = newVal, ContentType = "TEXT_PLAIN" } };
                        fields.Add("biographies");
                        count += c;
                    }
                    break;
                }

                case "nickname":
                {
                    var nick = contact.Nicknames?.FirstOrDefault()?.Value ?? "";
                    var (newVal, c) = DoReplace(nick, req.Find, req.Replace, req.WholeField, comparison);
                    if (c > 0)
                    {
                        person.Nicknames = new List<Nickname> { new() { Value = newVal } };
                        fields.Add("nicknames");
                        count += c;
                    }
                    break;
                }

                case "gender":
                {
                    var gender = contact.Genders?.FirstOrDefault()?.Value ?? "";
                    var (newVal, c) = DoReplace(gender, req.Find, req.Replace, req.WholeField, comparison);
                    if (c > 0)
                    {
                        person.Genders = new List<Gender> { new() { Value = newVal } };
                        fields.Add("genders");
                        count += c;
                    }
                    break;
                }

                case "fileAs":
                {
                    var fileAs = contact.FileAses?.FirstOrDefault()?.Value ?? "";
                    var (newVal, c) = DoReplace(fileAs, req.Find, req.Replace, req.WholeField, comparison);
                    if (c > 0)
                    {
                        person.FileAses = new List<FileAs> { new() { Value = newVal } };
                        fields.Add("fileAses");
                        count += c;
                    }
                    break;
                }

                case "occupation":
                {
                    if (contact.Occupations == null || contact.Occupations.Count == 0) break;
                    var occupations = new List<Occupation>();
                    bool any = false;
                    foreach (var o in contact.Occupations)
                    {
                        var (newVal, c) = DoReplace(o.Value ?? "", req.Find, req.Replace, req.WholeField, comparison);
                        occupations.Add(new Occupation { Value = newVal });
                        if (c > 0) { any = true; count += c; }
                    }
                    if (any) { person.Occupations = occupations; fields.Add("occupations"); }
                    break;
                }
            }

            return (person, fields, count);
        }

        private static (string result, int count) DoReplace(string input, string find, string replace,
            bool wholeField, StringComparison comparison)
        {
            if (string.IsNullOrEmpty(input)) return (input, 0);

            if (wholeField)
            {
                if (input.Equals(find, comparison))
                    return (replace, 1);
                return (input, 0);
            }

            // Substring replace
            int count = 0;
            var result = input;
            int idx;
            var searchIn = result;
            var sb = new System.Text.StringBuilder();
            int pos = 0;

            while ((idx = searchIn.IndexOf(find, pos, comparison)) >= 0)
            {
                sb.Append(searchIn, pos, idx - pos);
                sb.Append(replace);
                pos = idx + find.Length;
                count++;
            }

            if (count > 0)
            {
                sb.Append(searchIn, pos, searchIn.Length - pos);
                return (sb.ToString(), count);
            }

            return (input, 0);
        }
    }
}
