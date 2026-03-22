using System.Text;
using System.Text.Json;
using FBC.GoogleContactsOrganizer.Data;
using FBC.GoogleContactsOrganizer.Features.Contacts;
using FBC.Mediator;
using Microsoft.EntityFrameworkCore;

namespace FBC.GoogleContactsOrganizer.Features.Export;

public sealed class ExportContacts
{
    public record Command(
        string Format,            // "csv" or "fixed"
        List<string> Fields,      // field keys to export
        bool IncludeHeader,
        int ExtraPadding,         // for fixed-length format
        List<string>? ContactResourceNames // optional: export only these contacts
    ) : IRequest<ExportResult>;

    public record ExportResult(string Content, string ContentType, string FileName);

    internal sealed class Handler(AppDbContext db)
        : IRequestHandler<Command, ExportResult>
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public async Task<ExportResult> Handle(Command request, CancellationToken token = default)
        {
            // Read from cached contacts in DB — no Google API call
            var cachedQuery = db.CachedContacts.AsNoTracking();
            var cached = await cachedQuery.ToListAsync(token);

            var contacts = cached
                .Select(c => JsonSerializer.Deserialize<ContactsGetAll.ContactDto>(c.JsonData, JsonOpts)!)
                .ToList();

            // If specific contacts requested, filter
            if (request.ContactResourceNames is { Count: > 0 })
            {
                var rnSet = new HashSet<string>(request.ContactResourceNames);
                contacts = contacts.Where(c => rnSet.Contains(c.ResourceName)).ToList();
            }

            // Build rows
            var rows = contacts.Select(c => BuildRow(c)).ToList();

            var fields = request.Fields.Count > 0
                ? request.Fields
                : new List<string> { "displayName", "phones" };

            if (request.Format == "csv")
                return BuildCsv(rows, fields, request.IncludeHeader);
            else
                return BuildFixedLength(rows, fields, request.IncludeHeader, request.ExtraPadding);
        }

        private static Dictionary<string, string> BuildRow(ContactsGetAll.ContactDto c)
        {
            return new Dictionary<string, string>
            {
                ["firstName"] = c.FirstName,
                ["middleName"] = c.MiddleName,
                ["lastName"] = c.LastName,
                ["honorificPrefix"] = c.HonorificPrefix,
                ["honorificSuffix"] = c.HonorificSuffix,
                ["displayName"] = c.DisplayName,
                ["phones"] = string.Join("; ", c.PhoneNumbers.Select(p => p.Value)),
                ["emails"] = string.Join("; ", c.Emails.Select(e => e.Value)),
                ["organization"] = c.Organization,
                ["jobTitle"] = c.JobTitle,
                ["addresses"] = string.Join("; ", c.Addresses.Select(a => a.FormattedValue)),
                ["birthday"] = c.Birthday,
                ["notes"] = c.Notes,
                ["labels"] = string.Join("; ", c.Labels.Select(l => l.Name)),
                ["nickname"] = c.Nickname,
                ["urls"] = string.Join("; ", c.Urls.Select(u => u.Value)),
                ["relations"] = string.Join("; ", c.Relations.Select(r => $"{r.Person} ({r.Type})")),
                ["gender"] = c.Gender,
                ["occupations"] = string.Join("; ", c.Occupations),
                ["events"] = string.Join("; ", c.Events.Select(e => $"{e.Date} ({e.Type})")),
                ["imClients"] = string.Join("; ", c.ImClients.Select(im => $"{im.Username} ({im.Protocol})")),
                ["sipAddresses"] = string.Join("; ", c.SipAddresses.Select(s => s.Value)),
                ["externalIds"] = string.Join("; ", c.ExternalIds.Select(e => $"{e.Value} ({e.Type})")),
                ["userDefined"] = string.Join("; ", c.UserDefined.Select(u => $"{u.Key}: {u.Value}")),
                ["fileAs"] = c.FileAs,
                ["locations"] = string.Join("; ", c.Locations.Select(l => l.Value)),
                ["calendarUrls"] = string.Join("; ", c.CalendarUrls.Select(cu => cu.Url)),
                ["clientData"] = string.Join("; ", c.ClientData.Select(cd => $"{cd.Key}: {cd.Value}")),
                ["miscKeywords"] = string.Join("; ", c.MiscKeywords.Select(m => m.Value))
            };
        }

        private static ExportResult BuildCsv(List<Dictionary<string, string>> rows,
            List<string> fields, bool includeHeader)
        {
            var sb = new StringBuilder();

            if (includeHeader)
                sb.AppendLine(string.Join(",", fields.Select(f => $"\"{f}\"")));

            foreach (var row in rows)
            {
                var values = fields.Select(f =>
                {
                    var val = row.GetValueOrDefault(f, "");
                    return $"\"{val.Replace("\"", "\"\"")}\"";
                });
                sb.AppendLine(string.Join(",", values));
            }

            return new ExportResult(sb.ToString(), "text/csv", "contacts.csv");
        }

        private static ExportResult BuildFixedLength(List<Dictionary<string, string>> rows,
            List<string> fields, bool includeHeader, int extraPadding)
        {
            var padding = Math.Max(extraPadding, 2);

            var widths = fields.ToDictionary(f => f, f =>
            {
                var maxData = rows.Count > 0
                    ? rows.Max(r => (r.GetValueOrDefault(f, "")?.Length ?? 0))
                    : 0;
                var headerLen = includeHeader ? f.Length : 0;
                return Math.Max(maxData, headerLen) + padding;
            });

            var sb = new StringBuilder();

            if (includeHeader)
            {
                foreach (var f in fields)
                    sb.Append(f.PadRight(widths[f]));
                sb.AppendLine();
                foreach (var f in fields)
                    sb.Append(new string('-', widths[f] - padding) + new string(' ', padding));
                sb.AppendLine();
            }

            foreach (var row in rows)
            {
                foreach (var f in fields)
                {
                    var val = row.GetValueOrDefault(f, "") ?? "";
                    sb.Append(val.PadRight(widths[f]));
                }
                sb.AppendLine();
            }

            return new ExportResult(sb.ToString(), "text/plain", "contacts.txt");
        }
    }
}
