using FBC.DBRepository;

namespace FBC.GoogleContactsOrganizer.Models;

public class CachedContact : Entity<int, CachedContact>
{
    public string ResourceName { get; set; } = string.Empty;
    public string JsonData { get; set; } = string.Empty;
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
}
