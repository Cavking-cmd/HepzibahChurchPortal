using ChurchPortal.Core.Entities;

namespace ChurchPortal.Repositories.Interfaces
{
    public interface IFellowshipAttendanceRepository : IBaseRepository<FellowshipAttendance>
    {
        Task<List<FellowshipAttendance>> GetAllWithCenterAsync();
        Task<FellowshipAttendance?> GetByIdWithCenterAsync(Guid id);

        /// <summary>Not-deleted records, read-only, for projections.</summary>
        IQueryable<FellowshipAttendance> QueryRecords();

        /// <summary>True when the centre already has a (not deleted) record on this calendar day.</summary>
        Task<bool> ExistsOnDateAsync(Guid centerId, DateTime date, Guid? exceptId);
    }
}
