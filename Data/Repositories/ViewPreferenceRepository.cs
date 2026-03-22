using FBC.DBRepository;
using FBC.GoogleContactsOrganizer.Models;

namespace FBC.GoogleContactsOrganizer.Data.Repositories;

public class ViewPreferenceRepository : EFRepositoryBase<ViewPreference, int, AppDbContext>
{
    public ViewPreferenceRepository(AppDbContext context) : base(context) { }
}
