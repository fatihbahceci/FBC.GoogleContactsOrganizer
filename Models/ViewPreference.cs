using FBC.DBRepository;

namespace FBC.GoogleContactsOrganizer.Models;

public class ViewPreference : Entity<int, ViewPreference>
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
