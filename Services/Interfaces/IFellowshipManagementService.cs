using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Dtos.Reports;
using ChurchPortal.Core.Dtos.Request;

namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// House Fellowship management: officer-to-centre assignments, the officer's own centre and
    /// attendance, and department reports for Fellowship Admins.
    /// </summary>
    public interface IFellowshipManagementService
    {
        // Fellowship Officer (the centre always comes from the signed-in user)
        Task<BaseResponse<OfficerHomeDto>> GetOfficerHomeAsync(Guid officerUserId);
        Task<BaseResponse<PaginatedResponse<FellowshipAttendanceDto>>> GetOfficerHistoryAsync(Guid officerUserId, FellowshipTableQuery query);
        Task<BaseResponse<FellowshipAttendanceDto>> RecordOfficerAttendanceAsync(Guid officerUserId, OfficerAttendanceModel model);
        Task<BaseResponse<FellowshipAttendanceDto>> UpdateOfficerAttendanceAsync(Guid officerUserId, Guid attendanceId, OfficerAttendanceModel model);

        // Fellowship Admin: assignments
        Task<BaseResponse<AssignmentPageDto>> GetAssignmentsAsync(AssignmentQuery query);
        Task<BaseResponse<List<OfficerOptionDto>>> GetEligibleOfficersAsync(Guid actorUserId);
        Task<BaseResponse<CenterAssignmentDto>> AssignOfficerAsync(Guid centerId, Guid officerUserId, Guid actorUserId);
        Task<BaseResponse<CenterAssignmentDto>> UnassignOfficerAsync(Guid centerId, Guid actorUserId);
        Task<BaseResponse<CenterAssignmentDto>> SetArchivedAsync(Guid centerId, bool archived, Guid actorUserId);

        // Fellowship Admin: reports
        Task<BaseResponse<FellowshipReportDto>> GetReportAsync(FellowshipReportQuery query);
        Task<BaseResponse<PaginatedResponse<CenterPerformanceDto>>> GetCenterPerformanceAsync(CenterPerformanceQuery query);
        Task<BaseResponse<PaginatedResponse<FellowshipAttendanceDto>>> GetAttendanceRecordsAsync(AttendanceRecordQuery query);
        Task<BaseResponse<FellowshipExportDto>> GetExportAsync(FellowshipReportQuery query);
    }
}
