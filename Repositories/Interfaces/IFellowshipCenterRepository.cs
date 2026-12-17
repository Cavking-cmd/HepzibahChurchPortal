using ChurchPortal.Core.Entities;

namespace ChurchPortal.Repositories.Interfaces
{
    public interface IFellowshipCenterRepository : IBaseRepository<FellowshipCenter>
    {
        /// <summary>Centres that are not deleted, read-only, for projections.</summary>
        IQueryable<FellowshipCenter> QueryCenters();

        /// <summary>Not-deleted users who hold the Fellowship Officer role, read-only.</summary>
        IQueryable<User> QueryOfficers();

        /// <summary>Tracked centre (not deleted) with its officer.</summary>
        Task<FellowshipCenter?> GetWithOfficerAsync(Guid id);

        /// <summary>Read-only, not-deleted centre held by this officer (with the officer), if any.</summary>
        Task<FellowshipCenter?> GetByOfficerAsync(Guid officerUserId);

        Task<List<FellowshipCenter>> GetAllWithOfficerAsync();

        /// <summary>True when the user is active and holds the Fellowship Officer role.</summary>
        Task<bool> IsOfficerAsync(Guid userId);
    }
}
