using ChurchPortal.Core.Dtos.Request;

namespace ChurchPortal.Core.Dtos.Reports
{
    /// <summary>Shared paging, search and sort options for the fellowship tables.</summary>
    public class FellowshipTableQuery
    {
        private int _pageSize = 10;

        public int PageNumber { get; set; } = 1;

        /// <summary>10, 20 or 50; anything else is clamped into 1–50.</summary>
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = Math.Clamp(value, 1, 50);
        }

        public string? Search { get; set; }
        /// <summary>Column to sort by; each endpoint lists the ones it accepts.</summary>
        public string? SortBy { get; set; }
        /// <summary>"asc" or "desc".</summary>
        public string? SortDir { get; set; }
    }

    /// <summary>Reporting period and centre filter. Dates are inclusive calendar days.</summary>
    public class FellowshipReportQuery
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        /// <summary>One centre, or null for all centres.</summary>
        public Guid? CenterId { get; set; }
    }

    public class AssignmentQuery : FellowshipTableQuery
    {
        /// <summary>all (default), assigned, unassigned or archived.</summary>
        public string? Status { get; set; }
    }

    public class CenterPerformanceQuery : FellowshipTableQuery
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public Guid? CenterId { get; set; }
        public Guid? OfficerUserId { get; set; }
        /// <summary>all (default), complete, missing or none.</summary>
        public string? SubmissionStatus { get; set; }
    }

    public class AttendanceRecordQuery : FellowshipTableQuery
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public Guid? CenterId { get; set; }
    }

    public class AssignOfficerRequest
    {
        public Guid OfficerUserId { get; set; }
    }

    public class SetCenterArchivedRequest
    {
        public bool IsArchived { get; set; }
    }

    // ------------------------------------------------------------------ assignments

    public class CenterAssignmentDto
    {
        public Guid CenterId { get; set; }
        public string CenterName { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string? Area { get; set; }
        public string? ContactPhone { get; set; }
        public string HostName { get; set; } = string.Empty;
        public bool IsArchived { get; set; }
        public Guid? OfficerUserId { get; set; }
        public string? OfficerName { get; set; }
        public string? OfficerEmail { get; set; }
        public DateTime? OfficerAssignedDate { get; set; }
        /// <summary>Assigned, Unassigned or Archived.</summary>
        public string Status { get; set; } = "Unassigned";
        public DateTime? LastSubmissionDate { get; set; }
    }

    public class AssignmentSummaryDto
    {
        public int TotalCenters { get; set; }
        public int Assigned { get; set; }
        public int Unassigned { get; set; }
        public int Archived { get; set; }
        public int Officers { get; set; }
        public int OfficersWithoutCenter { get; set; }
    }

    public class AssignmentPageDto
    {
        public AssignmentSummaryDto Summary { get; set; } = new();
        public PaginatedResponse<CenterAssignmentDto> Page { get; set; } = new();
    }

    public class OfficerOptionDto
    {
        public Guid UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        /// <summary>The centre this officer already holds, if any (they are then not selectable).</summary>
        public Guid? AssignedCenterId { get; set; }
        public string? AssignedCenterName { get; set; }
    }

    // ------------------------------------------------------------------ officer home

    public class OfficerHomeDto
    {
        public string OfficerName { get; set; } = string.Empty;
        /// <summary>Null when no centre is assigned yet.</summary>
        public FellowshipCenterDto? Center { get; set; }
        public DateTime Today { get; set; }
        public DateTime WeekStart { get; set; }
        public DateTime WeekEnd { get; set; }
        /// <summary>This week's record, if one was already submitted.</summary>
        public FellowshipAttendanceDto? ThisWeek { get; set; }
        public int TotalSubmissions { get; set; }
    }

    // ------------------------------------------------------------------ reports

    public class FellowshipSummaryDto
    {
        public int TotalCenters { get; set; }
        public int AssignedCenters { get; set; }
        public int UnassignedCenters { get; set; }
        public int TotalOfficers { get; set; }
        public int Men { get; set; }
        public int Women { get; set; }
        public int Children { get; set; }
        public int TotalAttendance { get; set; }
        public int NewConverts { get; set; }
        public int Records { get; set; }
        public double AveragePerMeeting { get; set; }
        /// <summary>Weeks in the period (up to today) times centres expected to submit.</summary>
        public int ExpectedSubmissions { get; set; }
        public int ReceivedSubmissions { get; set; }
        public double SubmissionRate { get; set; }
    }

    public class WeeklyPointDto
    {
        public DateTime WeekStart { get; set; }
        public int Men { get; set; }
        public int Women { get; set; }
        public int Children { get; set; }
        public int Total { get; set; }
        public int NewConverts { get; set; }
        public int CentersSubmitted { get; set; }
        public int CentersExpected { get; set; }
    }

    public class MonthlyPointDto
    {
        /// <summary>First day of the month.</summary>
        public DateTime Month { get; set; }
        public int Total { get; set; }
        public int NewConverts { get; set; }
    }

    public class CenterPerformanceDto
    {
        public Guid CenterId { get; set; }
        public string CenterName { get; set; } = string.Empty;
        public string? Area { get; set; }
        public bool IsArchived { get; set; }
        public Guid? OfficerUserId { get; set; }
        public string? OfficerName { get; set; }
        public int Men { get; set; }
        public int Women { get; set; }
        public int Children { get; set; }
        public int TotalAttendance { get; set; }
        public int NewConverts { get; set; }
        public int Records { get; set; }
        public double AveragePerMeeting { get; set; }
        public int WeeksExpected { get; set; }
        public int WeeksSubmitted { get; set; }
        /// <summary>Complete, Missing, None or NotExpected (archived).</summary>
        public string SubmissionStatus { get; set; } = "None";
        public DateTime? LastSubmissionDate { get; set; }
        /// <summary>Change in average attendance, second half of the period against the first half (%). Null if not enough data.</summary>
        public double? TrendPercent { get; set; }
        public bool IsDeclining { get; set; }
    }

    public class FellowshipReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public Guid? CenterId { get; set; }
        public string? CenterName { get; set; }
        public DateTime GeneratedAt { get; set; }
        public FellowshipSummaryDto Summary { get; set; } = new();
        public List<WeeklyPointDto> Weekly { get; set; } = new();
        public List<MonthlyPointDto> Monthly { get; set; } = new();
        /// <summary>Every centre in the filter, sorted by total attendance (for charts).</summary>
        public List<CenterPerformanceDto> Centers { get; set; } = new();
    }

    /// <summary>Everything the PDF and Excel exports need, for the chosen filters.</summary>
    public class FellowshipExportDto
    {
        public FellowshipReportDto Report { get; set; } = new();
        public List<FellowshipAttendanceDto> Records { get; set; } = new();
        public List<CenterAssignmentDto> Assignments { get; set; } = new();
    }
}
