using FBC.GoogleContactsOrganizer.Models;
using Microsoft.EntityFrameworkCore;

namespace FBC.GoogleContactsOrganizer.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<ViewPreference> ViewPreferences => Set<ViewPreference>();
    public DbSet<CachedContact> CachedContacts => Set<CachedContact>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Setting>(e =>
        {
            e.HasIndex(s => s.Key).IsUnique();
        });

        modelBuilder.Entity<ViewPreference>(e =>
        {
            e.HasIndex(v => v.Key).IsUnique();
        });

        modelBuilder.Entity<CachedContact>(e =>
        {
            e.HasIndex(c => c.ResourceName).IsUnique();
        });
    }
}
