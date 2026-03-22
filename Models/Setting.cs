using FBC.DBRepository;

namespace FBC.GoogleContactsOrganizer.Models;

public class Setting : Entity<int, Setting>
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
