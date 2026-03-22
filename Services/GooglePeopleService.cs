using Google.Apis.PeopleService.v1;
using Google.Apis.PeopleService.v1.Data;

namespace FBC.GoogleContactsOrganizer.Services;

public class GooglePeopleService
{
    private readonly GoogleAuthService _authService;

    private const string AllPersonFields =
        "names,phoneNumbers,emailAddresses,addresses,organizations,birthdays," +
        "biographies,memberships,nicknames,urls,relations,photos,metadata," +
        "events,genders,imClients,sipAddresses,externalIds,userDefined," +
        "occupations,fileAses,locations,calendarUrls,clientData,miscKeywords";

    public GooglePeopleService(GoogleAuthService authService)
    {
        _authService = authService;
    }

    private async Task<PeopleServiceService> GetServiceAsync(CancellationToken ct)
    {
        return await _authService.GetPeopleServiceAsync(ct)
            ?? throw new InvalidOperationException("Not authenticated with Google. Please connect your account first.");
    }

    public async Task<List<Person>> GetAllContactsAsync(CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var contacts = new List<Person>();
        string? pageToken = null;

        do
        {
            var request = service.People.Connections.List("people/me");
            request.PersonFields = AllPersonFields;
            request.PageSize = 1000;
            request.SortOrder = PeopleResource.ConnectionsResource.ListRequest.SortOrderEnum.LASTMODIFIEDDESCENDING;
            if (pageToken != null)
                request.PageToken = pageToken;

            var response = await request.ExecuteAsync(ct);
            if (response.Connections != null)
                contacts.AddRange(response.Connections);

            pageToken = response.NextPageToken;
        } while (!string.IsNullOrEmpty(pageToken));

        return contacts;
    }

    public async Task<List<ContactGroup>> GetAllLabelsAsync(CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.ContactGroups.List();
        request.PageSize = 1000;
        var response = await request.ExecuteAsync(ct);
        return response.ContactGroups?.ToList() ?? new List<ContactGroup>();
    }

    public async Task<ContactGroup> CreateLabelAsync(string name, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.ContactGroups.Create(new CreateContactGroupRequest
        {
            ContactGroup = new ContactGroup { Name = name }
        });
        return await request.ExecuteAsync(ct);
    }

    public async Task DeleteLabelAsync(string resourceName, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.ContactGroups.Delete(resourceName);
        request.DeleteContacts = false;
        await request.ExecuteAsync(ct);
    }

    public async Task AddContactsToLabelAsync(string labelResourceName, List<string> contactResourceNames, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.ContactGroups.Members.Modify(
            new ModifyContactGroupMembersRequest
            {
                ResourceNamesToAdd = contactResourceNames
            },
            labelResourceName);
        await request.ExecuteAsync(ct);
    }

    public async Task RemoveContactsFromLabelAsync(string labelResourceName, List<string> contactResourceNames, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.ContactGroups.Members.Modify(
            new ModifyContactGroupMembersRequest
            {
                ResourceNamesToRemove = contactResourceNames
            },
            labelResourceName);
        await request.ExecuteAsync(ct);
    }

    public async Task<Person> CreateContactAsync(Person person, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.People.CreateContact(person);
        request.PersonFields = AllPersonFields;
        return await request.ExecuteAsync(ct);
    }

    public async Task<Person> UpdateContactAsync(string resourceName, Person person, string updateFields, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.People.UpdateContact(person, resourceName);
        request.UpdatePersonFields = updateFields;
        request.PersonFields = AllPersonFields;
        return await request.ExecuteAsync(ct);
    }

    public async Task<Person> GetContactAsync(string resourceName, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        var request = service.People.Get(resourceName);
        request.PersonFields = AllPersonFields;
        return await request.ExecuteAsync(ct);
    }

    public async Task DeleteContactAsync(string resourceName, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct);
        await service.People.DeleteContact(resourceName).ExecuteAsync(ct);
    }

    /// <summary>
    /// Gets the authenticated user's email address via userinfo endpoint.
    /// </summary>
    public async Task<string?> GetConnectedEmailAsync(CancellationToken ct = default)
    {
        // Try Google userinfo endpoint (works with userinfo.email scope)
        try
        {
            var accessToken = await _authService.GetSettingAsync("AccessToken", ct);
            if (!string.IsNullOrEmpty(accessToken))
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
                var json = await http.GetStringAsync("https://www.googleapis.com/oauth2/v2/userinfo", ct);
                var doc = System.Text.Json.JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("email", out var emailProp))
                {
                    var email = emailProp.GetString();
                    if (!string.IsNullOrEmpty(email)) return email;
                }
            }
        }
        catch { /* fall through to People API */ }

        // Fallback: People API people/me
        try
        {
            var service = await GetServiceAsync(ct);
            var request = service.People.Get("people/me");
            request.PersonFields = "emailAddresses";
            var me = await request.ExecuteAsync(ct);
            return me.EmailAddresses?.FirstOrDefault()?.Value;
        }
        catch
        {
            return null;
        }
    }
}
