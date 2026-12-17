using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using ChurchPortal.Repositories.Interfaces;
using ChurchPortal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChurchPortal.Repositories.Implementattions
{
    public class FellowshipCenterRepository : BaseRepository<FellowshipCenter>, IFellowshipCenterRepository
    {
        public FellowshipCenterRepository(ChurchPortalDbContext context) : base(context)
        {
        }

        public IQueryable<FellowshipCenter> QueryCenters() =>
            _context.FellowshipCenters
                .AsNoTracking()
                .Where(c => !c.IsDeleted);

        public IQueryable<User> QueryOfficers() =>
            _context.Users
                .AsNoTracking()
                .Where(u => !u.IsDeleted && u.UserRoles.Any(ur =>
                    !ur.IsDeleted && ur.Role != null && !ur.Role.IsDeleted && ur.Role.Name == FellowshipRoles.Officer));

        public Task<FellowshipCenter?> GetWithOfficerAsync(Guid id) =>
            _context.FellowshipCenters
                .Include(c => c.OfficerUser)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        public Task<FellowshipCenter?> GetByOfficerAsync(Guid officerUserId) =>
            _context.FellowshipCenters
                .AsNoTracking()
                .Include(c => c.OfficerUser)
                .FirstOrDefaultAsync(c => c.OfficerUserId == officerUserId && !c.IsDeleted);

        public Task<List<FellowshipCenter>> GetAllWithOfficerAsync() =>
            _context.FellowshipCenters
                .Include(c => c.OfficerUser)
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.IsArchived).ThenBy(c => c.CenterName)
                .ToListAsync();

        public Task<bool> IsOfficerAsync(Guid userId) =>
            QueryOfficers().AnyAsync(u => u.Id == userId);
    }
}
