using FBC.DBRepository;
using FBC.GoogleContactsOrganizer.Models;

namespace FBC.GoogleContactsOrganizer.Data.Repositories;

public class CachedContactRepository : EFRepositoryBase<CachedContact, int, AppDbContext>
{
    public CachedContactRepository(AppDbContext context) : base(context) { }
}
