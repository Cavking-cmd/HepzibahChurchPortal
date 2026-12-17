using System.Security.Claims;
using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Dtos.Reports;
using ChurchPortal.Core.Dtos.Request;
using ChurchPortal.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChurchPortal.Controllers
{
    /// <summary>
    /// House Fellowship management. "me" endpoints are for Fellowship Officers and always use the
    /// centre assigned to the signed-in officer. Everything else is for Fellowship Admins
    /// (and Admin / Accounts Admin, who have full access).
    /// </summary>
    [Route("api/Fellowship")]
    [ApiController]
    [Authorize]
    public class FellowshipController : ControllerBase
    {
        private readonly IFellowshipManagementService _service;

        public FellowshipController(IFellowshipManagementService service)
        {
            _service = service;
        }

        private Guid CurrentUserId =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

        private IActionResult Result<T>(BaseResponse<T> result) => result.Status ? Ok(result) : BadRequest(result);

        // ------------------------------------------------------------------ Fellowship Officer

        [Authorize(Roles = FellowshipRoles.Officer)]
        [HttpGet("me")]
        public async Task<IActionResult> MyCentre() => Result(await _service.GetOfficerHomeAsync(CurrentUserId));

        [Authorize(Roles = FellowshipRoles.Officer)]
        [HttpGet("me/attendance")]
        public async Task<IActionResult> MyAttendance([FromQuery] FellowshipTableQuery query) =>
            Result(await _service.GetOfficerHistoryAsync(CurrentUserId, query));

        [Authorize(Roles = FellowshipRoles.Officer)]
        [HttpPost("me/attendance")]
        public async Task<IActionResult> RecordMyAttendance([FromBody] OfficerAttendanceModel model) =>
            Result(await _service.RecordOfficerAttendanceAsync(CurrentUserId, model));

        [Authorize(Roles = FellowshipRoles.Officer)]
        [HttpPut("me/attendance/{id:guid}")]
        public async Task<IActionResult> UpdateMyAttendance(Guid id, [FromBody] OfficerAttendanceModel model) =>
            Result(await _service.UpdateOfficerAttendanceAsync(CurrentUserId, id, model));

        // ------------------------------------------------------------------ Fellowship Admin: assignments

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpGet("assignments")]
        public async Task<IActionResult> Assignments([FromQuery] AssignmentQuery query) =>
            Result(await _service.GetAssignmentsAsync(query));

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpGet("officers/eligible")]
        public async Task<IActionResult> EligibleOfficers() =>
            Result(await _service.GetEligibleOfficersAsync(CurrentUserId));

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpPut("centers/{centerId:guid}/officer")]
        public async Task<IActionResult> AssignOfficer(Guid centerId, [FromBody] AssignOfficerRequest model) =>
            Result(await _service.AssignOfficerAsync(centerId, model?.OfficerUserId ?? Guid.Empty, CurrentUserId));

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpDelete("centers/{centerId:guid}/officer")]
        public async Task<IActionResult> UnassignOfficer(Guid centerId) =>
            Result(await _service.UnassignOfficerAsync(centerId, CurrentUserId));

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpPut("centers/{centerId:guid}/archived")]
        public async Task<IActionResult> SetArchived(Guid centerId, [FromBody] SetCenterArchivedRequest model) =>
            Result(await _service.SetArchivedAsync(centerId, model?.IsArchived ?? false, CurrentUserId));

        // ------------------------------------------------------------------ Fellowship Admin: reports

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpGet("report")]
        public async Task<IActionResult> Report([FromQuery] FellowshipReportQuery query) =>
            Result(await _service.GetReportAsync(query));

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpGet("report/centers")]
        public async Task<IActionResult> CenterPerformance([FromQuery] CenterPerformanceQuery query) =>
            Result(await _service.GetCenterPerformanceAsync(query));

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpGet("attendance")]
        public async Task<IActionResult> AttendanceRecords([FromQuery] AttendanceRecordQuery query) =>
            Result(await _service.GetAttendanceRecordsAsync(query));

        [Authorize(Roles = FellowshipRoles.Managers)]
        [HttpGet("report/export")]
        public async Task<IActionResult> Export([FromQuery] FellowshipReportQuery query) =>
            Result(await _service.GetExportAsync(query));
    }
}
