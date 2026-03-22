using FBC.DBRepository;
using FBC.GoogleContactsOrganizer.Models;

namespace FBC.GoogleContactsOrganizer.Data.Repositories;

public class SettingRepository : EFRepositoryBase<Setting, int, AppDbContext>
{
    public SettingRepository(AppDbContext context) : base(context) { }
}
