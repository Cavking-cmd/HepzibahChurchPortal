using System.Linq.Expressions;
using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Dtos.Reports;
using ChurchPortal.Core.Dtos.Request;
using ChurchPortal.Core.Entities;
using ChurchPortal.Repositories.Interfaces;
using ChurchPortal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChurchPortal.Services.Implementations
{
    /// <summary>
    /// House Fellowship management. Officers only ever work on the centre assigned to them (taken
    /// from their sign-in, never from the request). Fellowship Admins manage assignments and see
    /// department-wide reports.
    /// </summary>
    public class FellowshipManagementService : IFellowshipManagementService
    {
        /// <summary>A centre whose average fell by this much (second half of the period vs first) is flagged.</summary>
        private const double DecliningThresholdPercent = -10;

        private readonly IFellowshipCenterRepository _centers;
        private readonly IFellowshipAttendanceRepository _attendance;
        private readonly IUserRepository _users;
        private readonly IAuditLogRepository _auditLog;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<FellowshipManagementService> _logger;

        public FellowshipManagementService(
            IFellowshipCenterRepository centers,
            IFellowshipAttendanceRepository attendance,
            IUserRepository users,
            IAuditLogRepository auditLog,
            IUnitOfWork unitOfWork,
            ILogger<FellowshipManagementService> logger)
        {
            _centers = centers;
            _attendance = attendance;
            _users = users;
            _auditLog = auditLog;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        // ------------------------------------------------------------------ helpers

        private static BaseResponse<T> Ok<T>(T data, string message = "OK") =>
            new() { Status = true, Message = message, Data = data };

        private static BaseResponse<T> Fail<T>(string message) =>
            new() { Status = false, Message = message, Data = default };

        private static string Truncate(string value, int max) => value.Length > max ? value[..max] : value;

        private static string NameOf(User user) =>
            string.IsNullOrWhiteSpace(user.DisplayName) ? user.Email : user.DisplayName!;

        private static readonly Expression<Func<FellowshipAttendance, FellowshipAttendanceDto>> AttendanceProjection = a => new FellowshipAttendanceDto
        {
            Id = a.Id,
            FellowshipCenterId = a.FellowshipCenterId,
            CenterName = a.FellowshipCenter!.CenterName,
            Date = a.Date,
            Men = a.Men,
            Women = a.Women,
            Children = a.Children,
            NewConverts = a.NewConverts,
            Total = a.Total,
            IsApproved = a.IsApproved,
            IsLocked = a.IsLocked,
            ApprovedByUserId = a.ApprovedByUserId,
            ApprovedDate = a.ApprovedDate,
            RecordedByUserId = a.RecordedByUserId,
            CreatedDate = a.CreatedDate
        };

        private static readonly Expression<Func<FellowshipCenter, CenterAssignmentDto>> AssignmentProjection = c => new CenterAssignmentDto
        {
            CenterId = c.Id,
            CenterName = c.CenterName,
            Location = c.Location,
            Area = c.Area,
            ContactPhone = c.ContactPhone,
            HostName = c.LeaderName,
            IsArchived = c.IsArchived,
            OfficerUserId = c.OfficerUserId,
            OfficerName = c.OfficerUser == null
                ? null
                : (c.OfficerUser.DisplayName != null && c.OfficerUser.DisplayName != "" ? c.OfficerUser.DisplayName : c.OfficerUser.Email),
            OfficerEmail = c.OfficerUser == null ? null : c.OfficerUser.Email,
            OfficerAssignedDate = c.OfficerAssignedDate,
            Status = c.IsArchived ? "Archived" : (c.OfficerUserId != null ? "Assigned" : "Unassigned"),
            LastSubmissionDate = c.FellowshipAttendances.Where(a => !a.IsDeleted).Max(a => (DateTime?)a.Date)
        };

        private static async Task<PaginatedResponse<T>> PageAsync<T>(IQueryable<T> query, int pageNumber, int pageSize)
        {
            var total = await query.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            var page = Math.Clamp(pageNumber, 1, pages);
            var data = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return Paged(data, total, page, pageSize, pages);
        }

        private static PaginatedResponse<T> PageList<T>(IReadOnlyList<T> rows, int pageNumber, int pageSize)
        {
            var total = rows.Count;
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            var page = Math.Clamp(pageNumber, 1, pages);
            var data = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return Paged(data, total, page, pageSize, pages);
        }

        private static PaginatedResponse<T> Paged<T>(List<T> data, int total, int page, int pageSize, int pages) => new()
        {
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = pages,
            HasPrevious = page > 1,
            HasNext = page < pages,
            Data = data
        };

        private static bool Descending(string? dir) => string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);

        private static string? SearchText(string? search)
        {
            var text = search?.Trim().ToLower();
            return string.IsNullOrEmpty(text) ? null : text;
        }

        private async Task FillRecordedByAsync(IEnumerable<FellowshipAttendanceDto> rows)
        {
            var list = rows.ToList();
            var names = await _users.GetDisplayNamesAsync(list.Where(r => r.RecordedByUserId.HasValue).Select(r => r.RecordedByUserId!.Value));
            foreach (var row in list)
            {
                if (row.RecordedByUserId.HasValue && names.TryGetValue(row.RecordedByUserId.Value, out var name))
                {
                    row.RecordedByName = name;
                }
            }
        }

        private Task AuditAsync(string entity, Guid id, string action, Guid userId, string? details) =>
            _auditLog.CreateAsync(new AuditLog
            {
                EntityName = entity,
                EntityId = id,
                Action = action,
                UserId = userId,
                Details = details
            });

        // ------------------------------------------------------------------ officer

        private const string NoCentreMessage =
            "You haven't been assigned to a House Fellowship centre yet. Ask the Fellowship Admin to link you to your centre.";

        public async Task<BaseResponse<OfficerHomeDto>> GetOfficerHomeAsync(Guid officerUserId)
        {
            try
            {
                var user = await _users.GetByIdAsync(officerUserId);
                if (user == null)
                {
                    return Fail<OfficerHomeDto>("We could not find your account.");
                }

                var today = FellowshipCalendar.Today();
                var weekStart = FellowshipCalendar.WeekStart(today);
                var home = new OfficerHomeDto
                {
                    OfficerName = NameOf(user),
                    Today = today,
                    WeekStart = weekStart,
                    WeekEnd = weekStart.AddDays(6)
                };

                var center = await _centers.GetByOfficerAsync(officerUserId);
                if (center == null)
                {
                    return Ok(home, NoCentreMessage);
                }

                home.Center = FellowshipCenterService.ToDto(center);

                var weekEndExclusive = weekStart.AddDays(7);
                home.ThisWeek = await _attendance.QueryRecords()
                    .Where(a => a.FellowshipCenterId == center.Id && a.Date >= weekStart && a.Date < weekEndExclusive)
                    .OrderByDescending(a => a.Date)
                    .Select(AttendanceProjection)
                    .FirstOrDefaultAsync();
                home.TotalSubmissions = await _attendance.QueryRecords().CountAsync(a => a.FellowshipCenterId == center.Id);

                return Ok(home);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load the fellowship officer home for {UserId}.", officerUserId);
                return Fail<OfficerHomeDto>("Something went wrong while loading your centre. Please try again.");
            }
        }

        public async Task<BaseResponse<PaginatedResponse<FellowshipAttendanceDto>>> GetOfficerHistoryAsync(Guid officerUserId, FellowshipTableQuery query)
        {
            try
            {
                var center = await _centers.GetByOfficerAsync(officerUserId);
                if (center == null)
                {
                    return Fail<PaginatedResponse<FellowshipAttendanceDto>>(NoCentreMessage);
                }

                var records = _attendance.QueryRecords().Where(a => a.FellowshipCenterId == center.Id);
                var desc = query.SortDir == null || Descending(query.SortDir);
                records = (query.SortBy ?? "date").ToLowerInvariant() switch
                {
                    "total" => desc ? records.OrderByDescending(a => a.Total).ThenByDescending(a => a.Date) : records.OrderBy(a => a.Total).ThenByDescending(a => a.Date),
                    _ => desc ? records.OrderByDescending(a => a.Date).ThenByDescending(a => a.CreatedDate) : records.OrderBy(a => a.Date).ThenBy(a => a.CreatedDate)
                };

                var page = await PageAsync(records.Select(AttendanceProjection), query.PageNumber, query.PageSize);
                await FillRecordedByAsync(page.Data);
                return Ok(page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load fellowship history for {UserId}.", officerUserId);
                return Fail<PaginatedResponse<FellowshipAttendanceDto>>("Something went wrong while loading your submissions.");
            }
        }

        public async Task<BaseResponse<FellowshipAttendanceDto>> RecordOfficerAttendanceAsync(Guid officerUserId, OfficerAttendanceModel model)
        {
            try
            {
                if (model == null)
                {
                    return Fail<FellowshipAttendanceDto>("Enter the attendance figures.");
                }

                var center = await _centers.GetByOfficerAsync(officerUserId);
                if (center == null)
                {
                    return Fail<FellowshipAttendanceDto>(NoCentreMessage);
                }

                if (center.IsArchived)
                {
                    return Fail<FellowshipAttendanceDto>("Your centre has been switched off. Ask the Fellowship Admin.");
                }

                var problem = FellowshipCalendar.CheckAttendance(model.Date, model.Men, model.Women, model.Children, model.NewConverts);
                if (problem != null)
                {
                    return Fail<FellowshipAttendanceDto>(problem);
                }

                if (await _attendance.ExistsOnDateAsync(center.Id, model.Date, null))
                {
                    return Fail<FellowshipAttendanceDto>(FellowshipAttendanceService.DuplicateMessage(model.Date));
                }

                var record = new FellowshipAttendance
                {
                    FellowshipCenterId = center.Id,
                    Date = FellowshipCalendar.Day(model.Date),
                    Men = model.Men,
                    Women = model.Women,
                    Children = model.Children,
                    NewConverts = model.NewConverts,
                    Total = model.Men + model.Women + model.Children,
                    RecordedByUserId = officerUserId
                };

                await _attendance.CreateAsync(record);
                await AuditAsync(nameof(FellowshipAttendance), record.Id, "Create", officerUserId, $"Recorded by the centre's officer for {center.CenterName}.");
                await _unitOfWork.SaveChangesAsync();

                var dto = FellowshipAttendanceService.ToDto(record);
                dto.CenterName = center.CenterName;
                return Ok(dto, $"Attendance for {record.Date:ddd d MMM yyyy} submitted. Thank you!");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to save fellowship attendance for officer {UserId}.", officerUserId);
                return Fail<FellowshipAttendanceDto>("The attendance could not be saved. Please try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to record fellowship attendance for officer {UserId}.", officerUserId);
                return Fail<FellowshipAttendanceDto>("Something went wrong while saving the attendance. Please try again.");
            }
        }

        public async Task<BaseResponse<FellowshipAttendanceDto>> UpdateOfficerAttendanceAsync(Guid officerUserId, Guid attendanceId, OfficerAttendanceModel model)
        {
            try
            {
                if (model == null)
                {
                    return Fail<FellowshipAttendanceDto>("Enter the attendance figures.");
                }

                var center = await _centers.GetByOfficerAsync(officerUserId);
                if (center == null)
                {
                    return Fail<FellowshipAttendanceDto>(NoCentreMessage);
                }

                var record = await _attendance.GetByIdAsync(attendanceId);
                // Records of other centres are reported as not found, so officers learn nothing about them.
                if (record == null || record.FellowshipCenterId != center.Id)
                {
                    return Fail<FellowshipAttendanceDto>("That attendance record was not found.");
                }

                if (record.IsLocked)
                {
                    return Fail<FellowshipAttendanceDto>("This record has been locked by the Fellowship Admin and can't be changed.");
                }

                var problem = FellowshipCalendar.CheckAttendance(model.Date, model.Men, model.Women, model.Children, model.NewConverts);
                if (problem != null)
                {
                    return Fail<FellowshipAttendanceDto>(problem);
                }

                if (await _attendance.ExistsOnDateAsync(center.Id, model.Date, record.Id))
                {
                    return Fail<FellowshipAttendanceDto>(FellowshipAttendanceService.DuplicateMessage(model.Date));
                }

                var before = $"{record.Date:yyyy-MM-dd} M{record.Men} W{record.Women} C{record.Children} NC{record.NewConverts}";
                record.Date = FellowshipCalendar.Day(model.Date);
                record.Men = model.Men;
                record.Women = model.Women;
                record.Children = model.Children;
                record.NewConverts = model.NewConverts;
                record.Total = model.Men + model.Women + model.Children;

                // A changed record needs to be approved again.
                var wasApproved = record.IsApproved;
                record.IsApproved = false;
                record.ApprovedByUserId = null;
                record.ApprovedDate = null;

                var after = $"{record.Date:yyyy-MM-dd} M{record.Men} W{record.Women} C{record.Children} NC{record.NewConverts}";
                await AuditAsync(nameof(FellowshipAttendance), record.Id, "Update", officerUserId,
                    $"Edited by the centre's officer: {before} → {after}.{(wasApproved ? " Approval removed." : string.Empty)}");
                await _unitOfWork.SaveChangesAsync();

                var dto = FellowshipAttendanceService.ToDto(record);
                dto.CenterName = center.CenterName;
                return Ok(dto, "Attendance updated.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update fellowship attendance {Id} for officer {UserId}.", attendanceId, officerUserId);
                return Fail<FellowshipAttendanceDto>("Something went wrong while saving the attendance. Please try again.");
            }
        }

        // ------------------------------------------------------------------ assignments

        public async Task<BaseResponse<AssignmentPageDto>> GetAssignmentsAsync(AssignmentQuery query)
        {
            try
            {
                var all = _centers.QueryCenters();
                var heldIds = all.Where(c => c.OfficerUserId != null).Select(c => c.OfficerUserId!.Value);
                var officers = _centers.QueryOfficers();

                var summary = new AssignmentSummaryDto
                {
                    TotalCenters = await all.CountAsync(c => !c.IsArchived),
                    Assigned = await all.CountAsync(c => !c.IsArchived && c.OfficerUserId != null),
                    Unassigned = await all.CountAsync(c => !c.IsArchived && c.OfficerUserId == null),
                    Archived = await all.CountAsync(c => c.IsArchived),
                    Officers = await officers.CountAsync(),
                    OfficersWithoutCenter = await officers.CountAsync(u => !heldIds.Contains(u.Id))
                };

                var centers = _centers.QueryCenters();
                var text = SearchText(query.Search);
                if (text != null)
                {
                    centers = centers.Where(c =>
                        c.CenterName.ToLower().Contains(text) ||
                        c.Location.ToLower().Contains(text) ||
                        c.LeaderName.ToLower().Contains(text) ||
                        (c.Area != null && c.Area.ToLower().Contains(text)) ||
                        (c.OfficerUser != null && (
                            (c.OfficerUser.DisplayName != null && c.OfficerUser.DisplayName.ToLower().Contains(text)) ||
                            c.OfficerUser.Email.ToLower().Contains(text))));
                }

                centers = (query.Status ?? "all").ToLowerInvariant() switch
                {
                    "assigned" => centers.Where(c => !c.IsArchived && c.OfficerUserId != null),
                    "unassigned" => centers.Where(c => !c.IsArchived && c.OfficerUserId == null),
                    "archived" => centers.Where(c => c.IsArchived),
                    "active" => centers.Where(c => !c.IsArchived),
                    _ => centers
                };

                var desc = Descending(query.SortDir);
                IOrderedQueryable<FellowshipCenter> ordered = (query.SortBy ?? "status").ToLowerInvariant() switch
                {
                    "name" => desc ? centers.OrderByDescending(c => c.CenterName) : centers.OrderBy(c => c.CenterName),
                    "location" => desc ? centers.OrderByDescending(c => c.Location) : centers.OrderBy(c => c.Location),
                    "area" => desc ? centers.OrderByDescending(c => c.Area) : centers.OrderBy(c => c.Area),
                    "officer" => desc
                        ? centers.OrderByDescending(c => c.OfficerUser == null ? null : (c.OfficerUser.DisplayName ?? c.OfficerUser.Email))
                        : centers.OrderBy(c => c.OfficerUser == null ? "~" : (c.OfficerUser.DisplayName ?? c.OfficerUser.Email)),
                    // Default: active centres first, unassigned ones on top so they stand out.
                    _ => desc
                        ? centers.OrderBy(c => c.IsArchived).ThenByDescending(c => c.OfficerUserId == null)
                        : centers.OrderBy(c => c.IsArchived).ThenBy(c => c.OfficerUserId != null)
                };

                var page = await PageAsync(ordered.ThenBy(c => c.CenterName).Select(AssignmentProjection), query.PageNumber, query.PageSize);
                return Ok(new AssignmentPageDto { Summary = summary, Page = page });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load fellowship centre assignments.");
                return Fail<AssignmentPageDto>("Something went wrong while loading the centres.");
            }
        }

        public async Task<BaseResponse<List<OfficerOptionDto>>> GetEligibleOfficersAsync(Guid actorUserId)
        {
            try
            {
                var held = await _centers.QueryCenters()
                    .Where(c => c.OfficerUserId != null)
                    .Select(c => c.OfficerUserId!.Value)
                    .ToListAsync();
                var heldSet = held.ToHashSet();

                var officers = await _centers.QueryOfficers()
                    .Select(u => new { u.Id, u.DisplayName, u.Email })
                    .ToListAsync();

                // Only officers without a centre, and never the person making the assignment.
                var options = officers
                    .Where(o => !heldSet.Contains(o.Id) && o.Id != actorUserId)
                    .Select(o => new OfficerOptionDto
                    {
                        UserId = o.Id,
                        Name = string.IsNullOrWhiteSpace(o.DisplayName) ? o.Email : o.DisplayName!,
                        Email = o.Email
                    })
                    .OrderBy(o => o.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                return Ok(options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load eligible fellowship officers.");
                return Fail<List<OfficerOptionDto>>("Something went wrong while loading the officers.");
            }
        }

        private Task<CenterAssignmentDto?> AssignmentOfAsync(Guid centerId) =>
            _centers.QueryCenters().Where(c => c.Id == centerId).Select(AssignmentProjection).FirstOrDefaultAsync();

        public async Task<BaseResponse<CenterAssignmentDto>> AssignOfficerAsync(Guid centerId, Guid officerUserId, Guid actorUserId)
        {
            try
            {
                if (officerUserId == Guid.Empty)
                {
                    return Fail<CenterAssignmentDto>("Choose an officer.");
                }

                if (officerUserId == actorUserId)
                {
                    return Fail<CenterAssignmentDto>("You can't assign yourself to a centre. Ask another Fellowship Admin to do it.");
                }

                // Tracked, without the officer navigation, so only the foreign key changes.
                var center = await _centers.GetByIdAsync(centerId);
                if (center == null)
                {
                    return Fail<CenterAssignmentDto>("That centre was not found.");
                }

                if (center.IsArchived)
                {
                    return Fail<CenterAssignmentDto>($"{center.CenterName} is switched off. Switch it back on before linking an officer.");
                }

                var officer = await _users.GetByIdAsync(officerUserId);
                if (officer == null || !await _centers.IsOfficerAsync(officerUserId))
                {
                    return Fail<CenterAssignmentDto>("That person doesn't have the Fellowship Officer role. Give them the role in Users & Roles first.");
                }

                if (center.OfficerUserId == officerUserId)
                {
                    var unchanged = await AssignmentOfAsync(centerId);
                    return Ok(unchanged!, $"{NameOf(officer)} is already the officer for {center.CenterName}.");
                }

                var held = await _centers.GetByOfficerAsync(officerUserId);
                if (held != null && held.Id != center.Id)
                {
                    return Fail<CenterAssignmentDto>($"{NameOf(officer)} is already the officer for {held.CenterName}. An officer can only look after one centre; unassign them there first.");
                }

                var previous = center.OfficerUserId;
                string? previousName = null;
                if (previous.HasValue)
                {
                    var names = await _users.GetDisplayNamesAsync(new[] { previous.Value });
                    names.TryGetValue(previous.Value, out previousName);
                }

                center.OfficerUserId = officerUserId;
                center.OfficerAssignedDate = DateTime.UtcNow;
                // The linked officer becomes the centre's leader.
                center.LeaderName = Truncate(NameOf(officer), 200);

                await AuditAsync(nameof(FellowshipCenter), center.Id, previous.HasValue ? "ReassignOfficer" : "AssignOfficer", actorUserId,
                    previous.HasValue
                        ? $"Officer changed from {previousName ?? previous.ToString()} to {NameOf(officer)}."
                        : $"{NameOf(officer)} linked as officer.");
                await _unitOfWork.SaveChangesAsync();

                var dto = await AssignmentOfAsync(centerId);
                return Ok(dto!, $"{NameOf(officer)} is now the officer for {center.CenterName}.");
            }
            catch (DbUpdateException ex)
            {
                // The unique index caught a race: the officer was linked somewhere else meanwhile.
                _logger.LogWarning(ex, "Assigning officer {Officer} to centre {Center} hit a constraint.", officerUserId, centerId);
                return Fail<CenterAssignmentDto>("That officer was just linked to another centre. Refresh the list and try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to assign officer {Officer} to centre {Center}.", officerUserId, centerId);
                return Fail<CenterAssignmentDto>("Something went wrong while linking the officer. Please try again.");
            }
        }

        public async Task<BaseResponse<CenterAssignmentDto>> UnassignOfficerAsync(Guid centerId, Guid actorUserId)
        {
            try
            {
                var center = await _centers.GetByIdAsync(centerId);
                if (center == null)
                {
                    return Fail<CenterAssignmentDto>("That centre was not found.");
                }

                if (center.OfficerUserId == null)
                {
                    var same = await AssignmentOfAsync(centerId);
                    return Ok(same!, $"{center.CenterName} has no officer.");
                }

                var previous = center.OfficerUserId.Value;
                var names = await _users.GetDisplayNamesAsync(new[] { previous });
                names.TryGetValue(previous, out var previousName);

                center.OfficerUserId = null;
                center.OfficerAssignedDate = null;
                center.LeaderName = FellowshipRoles.UnlinkedLeader;
                await AuditAsync(nameof(FellowshipCenter), center.Id, "UnassignOfficer", actorUserId, $"{previousName ?? previous.ToString()} unlinked.");
                await _unitOfWork.SaveChangesAsync();

                var dto = await AssignmentOfAsync(centerId);
                return Ok(dto!, $"{previousName ?? "The officer"} is no longer linked to {center.CenterName}.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to unassign the officer of centre {Center}.", centerId);
                return Fail<CenterAssignmentDto>("Something went wrong while removing the officer. Please try again.");
            }
        }

        public async Task<BaseResponse<CenterAssignmentDto>> SetArchivedAsync(Guid centerId, bool archived, Guid actorUserId)
        {
            try
            {
                var center = await _centers.GetByIdAsync(centerId);
                if (center == null)
                {
                    return Fail<CenterAssignmentDto>("That centre was not found.");
                }

                if (center.IsArchived == archived)
                {
                    var same = await AssignmentOfAsync(centerId);
                    return Ok(same!, archived ? $"{center.CenterName} is already switched off." : $"{center.CenterName} is already active.");
                }

                center.IsArchived = archived;
                string details = archived ? "Centre switched off." : "Centre switched back on.";
                if (archived && center.OfficerUserId.HasValue)
                {
                    // A centre that no longer meets has no officer; the officer becomes free for another centre.
                    details += " Its officer was unlinked.";
                    center.OfficerUserId = null;
                    center.OfficerAssignedDate = null;
                    center.LeaderName = FellowshipRoles.UnlinkedLeader;
                }

                await AuditAsync(nameof(FellowshipCenter), center.Id, archived ? "Archive" : "Restore", actorUserId, details);
                await _unitOfWork.SaveChangesAsync();

                var dto = await AssignmentOfAsync(centerId);
                return Ok(dto!, archived
                    ? $"{center.CenterName} is switched off. Its history stays in the reports."
                    : $"{center.CenterName} is active again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change the archived state of centre {Center}.", centerId);
                return Fail<CenterAssignmentDto>("Something went wrong while saving the centre. Please try again.");
            }
        }

        // ------------------------------------------------------------------ reports

        private sealed class CenterInfo
        {
            public Guid Id { get; init; }
            public string CenterName { get; init; } = string.Empty;
            public string? Area { get; init; }
            public bool IsArchived { get; init; }
            public Guid? OfficerUserId { get; init; }
            public string? OfficerName { get; init; }
            public DateTime CreatedDate { get; init; }
        }

        private sealed class Row
        {
            public Guid CenterId { get; init; }
            public DateTime Date { get; init; }
            public int Men { get; init; }
            public int Women { get; init; }
            public int Children { get; init; }
            public int NewConverts { get; init; }
            public int Total { get; init; }
        }

        /// <summary>Builds the whole report for a period; tables and exports reuse it.</summary>
        private async Task<FellowshipReportDto?> BuildReportAsync(DateTime? fromValue, DateTime? toValue, Guid? centerId)
        {
            var (from, to) = FellowshipCalendar.Period(fromValue, toValue);
            var toExclusive = to.AddDays(1);

            var centers = await _centers.QueryCenters()
                .Where(c => centerId == null || c.Id == centerId)
                .Select(c => new CenterInfo
                {
                    Id = c.Id,
                    CenterName = c.CenterName,
                    Area = c.Area,
                    IsArchived = c.IsArchived,
                    OfficerUserId = c.OfficerUserId,
                    OfficerName = c.OfficerUser == null
                        ? null
                        : (c.OfficerUser.DisplayName != null && c.OfficerUser.DisplayName != "" ? c.OfficerUser.DisplayName : c.OfficerUser.Email),
                    CreatedDate = c.CreatedDate
                })
                .ToListAsync();

            if (centerId != null && centers.Count == 0)
            {
                return null;
            }

            var centerIds = centers.Select(c => c.Id).ToList();
            var rows = await _attendance.QueryRecords()
                .Where(a => a.Date >= from && a.Date < toExclusive && centerIds.Contains(a.FellowshipCenterId))
                .Select(a => new Row
                {
                    CenterId = a.FellowshipCenterId,
                    Date = a.Date,
                    Men = a.Men,
                    Women = a.Women,
                    Children = a.Children,
                    NewConverts = a.NewConverts,
                    Total = a.Total
                })
                .ToListAsync();

            var lastDates = await _attendance.QueryRecords()
                .Where(a => centerIds.Contains(a.FellowshipCenterId))
                .GroupBy(a => a.FellowshipCenterId)
                .Select(g => new { CenterId = g.Key, Last = g.Max(a => a.Date) })
                .ToDictionaryAsync(x => x.CenterId, x => x.Last);

            var officerCount = centerId == null
                ? await _centers.QueryOfficers().CountAsync()
                : centers.Count(c => c.OfficerUserId != null);

            var allWeeks = FellowshipCalendar.AllWeeks(from, to);
            var completedWeeks = FellowshipCalendar.CompletedWeeks(from, to);

            // Weeks each active centre was expected to submit in (not before it was added).
            List<DateTime> ExpectedWeeks(CenterInfo c) => c.IsArchived
                ? new List<DateTime>()
                : completedWeeks.Where(w => w.AddDays(6) >= FellowshipCalendar.Day(c.CreatedDate)).ToList();

            var byCenter = rows.GroupBy(r => r.CenterId).ToDictionary(g => g.Key, g => g.OrderBy(r => r.Date).ToList());
            var midpoint = from.AddDays((to - from).TotalDays / 2);

            var performance = new List<CenterPerformanceDto>();
            var expectedTotal = 0;
            var receivedTotal = 0;
            foreach (var center in centers)
            {
                var list = byCenter.TryGetValue(center.Id, out var found) ? found : new List<Row>();
                if (center.IsArchived && list.Count == 0 && centerId == null)
                {
                    continue; // switched-off centres only show when they have records in the period
                }

                var submittedWeeks = list.Select(r => FellowshipCalendar.WeekStart(r.Date)).ToHashSet();
                var expected = ExpectedWeeks(center);
                var submitted = expected.Count(w => submittedWeeks.Contains(w));
                expectedTotal += expected.Count;
                receivedTotal += submitted;

                var total = list.Sum(r => r.Total);
                double? trend = null;
                var firstHalf = list.Where(r => r.Date < midpoint).ToList();
                var secondHalf = list.Where(r => r.Date >= midpoint).ToList();
                if (firstHalf.Count >= 2 && secondHalf.Count >= 2)
                {
                    var before = firstHalf.Average(r => r.Total);
                    var after = secondHalf.Average(r => r.Total);
                    if (before > 0)
                    {
                        trend = Math.Round((after - before) / before * 100.0, 1);
                    }
                }

                string status;
                if (center.IsArchived) status = "NotExpected";
                else if (expected.Count == 0) status = submittedWeeks.Count > 0 ? "Complete" : "NotDue";
                else if (submitted == expected.Count) status = "Complete";
                else if (submitted == 0) status = "None";
                else status = "Missing";

                performance.Add(new CenterPerformanceDto
                {
                    CenterId = center.Id,
                    CenterName = center.CenterName,
                    Area = center.Area,
                    IsArchived = center.IsArchived,
                    OfficerUserId = center.OfficerUserId,
                    OfficerName = center.OfficerName,
                    Men = list.Sum(r => r.Men),
                    Women = list.Sum(r => r.Women),
                    Children = list.Sum(r => r.Children),
                    TotalAttendance = total,
                    NewConverts = list.Sum(r => r.NewConverts),
                    Records = list.Count,
                    AveragePerMeeting = list.Count == 0 ? 0 : Math.Round(total / (double)list.Count, 1),
                    WeeksExpected = expected.Count,
                    WeeksSubmitted = submitted,
                    SubmissionStatus = status,
                    LastSubmissionDate = lastDates.TryGetValue(center.Id, out var last) ? last : null,
                    TrendPercent = trend,
                    IsDeclining = trend.HasValue && trend.Value <= DecliningThresholdPercent
                });
            }

            var activeCenters = centers.Where(c => !c.IsArchived).ToList();
            var summary = new FellowshipSummaryDto
            {
                TotalCenters = activeCenters.Count,
                AssignedCenters = activeCenters.Count(c => c.OfficerUserId != null),
                UnassignedCenters = activeCenters.Count(c => c.OfficerUserId == null),
                TotalOfficers = officerCount,
                Men = rows.Sum(r => r.Men),
                Women = rows.Sum(r => r.Women),
                Children = rows.Sum(r => r.Children),
                TotalAttendance = rows.Sum(r => r.Total),
                NewConverts = rows.Sum(r => r.NewConverts),
                Records = rows.Count,
                AveragePerMeeting = rows.Count == 0 ? 0 : Math.Round(rows.Sum(r => r.Total) / (double)rows.Count, 1),
                ExpectedSubmissions = expectedTotal,
                ReceivedSubmissions = receivedTotal,
                SubmissionRate = expectedTotal == 0 ? 0 : Math.Round(receivedTotal * 100.0 / expectedTotal, 1)
            };

            var weekly = allWeeks.Select(week =>
            {
                var weekRows = rows.Where(r => r.Date >= week && r.Date < week.AddDays(7)).ToList();
                return new WeeklyPointDto
                {
                    WeekStart = week,
                    Men = weekRows.Sum(r => r.Men),
                    Women = weekRows.Sum(r => r.Women),
                    Children = weekRows.Sum(r => r.Children),
                    Total = weekRows.Sum(r => r.Total),
                    NewConverts = weekRows.Sum(r => r.NewConverts),
                    CentersSubmitted = weekRows.Select(r => r.CenterId).Distinct().Count(),
                    CentersExpected = activeCenters.Count(c => week.AddDays(6) >= FellowshipCalendar.Day(c.CreatedDate))
                };
            }).ToList();

            var monthly = new List<MonthlyPointDto>();
            for (var month = new DateTime(from.Year, from.Month, 1, 0, 0, 0, DateTimeKind.Utc); month <= to; month = month.AddMonths(1))
            {
                var next = month.AddMonths(1);
                var monthRows = rows.Where(r => r.Date >= month && r.Date < next).ToList();
                monthly.Add(new MonthlyPointDto
                {
                    Month = month,
                    Total = monthRows.Sum(r => r.Total),
                    NewConverts = monthRows.Sum(r => r.NewConverts)
                });
            }

            return new FellowshipReportDto
            {
                From = from,
                To = to,
                CenterId = centerId,
                CenterName = centerId == null ? null : centers[0].CenterName,
                GeneratedAt = DateTime.UtcNow,
                Summary = summary,
                Weekly = weekly,
                Monthly = monthly,
                Centers = performance
                    .OrderByDescending(p => p.TotalAttendance)
                    .ThenBy(p => p.CenterName, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            };
        }

        public async Task<BaseResponse<FellowshipReportDto>> GetReportAsync(FellowshipReportQuery query)
        {
            try
            {
                var report = await BuildReportAsync(query.From, query.To, query.CenterId);
                return report == null ? Fail<FellowshipReportDto>("That centre was not found.") : Ok(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build the fellowship report.");
                return Fail<FellowshipReportDto>("Something went wrong while building the report.");
            }
        }

        public async Task<BaseResponse<PaginatedResponse<CenterPerformanceDto>>> GetCenterPerformanceAsync(CenterPerformanceQuery query)
        {
            try
            {
                var report = await BuildReportAsync(query.From, query.To, query.CenterId);
                if (report == null)
                {
                    return Fail<PaginatedResponse<CenterPerformanceDto>>("That centre was not found.");
                }

                IEnumerable<CenterPerformanceDto> rows = report.Centers;
                var text = SearchText(query.Search);
                if (text != null)
                {
                    rows = rows.Where(r =>
                        r.CenterName.ToLowerInvariant().Contains(text) ||
                        (r.Area ?? string.Empty).ToLowerInvariant().Contains(text) ||
                        (r.OfficerName ?? string.Empty).ToLowerInvariant().Contains(text));
                }

                if (query.OfficerUserId.HasValue)
                {
                    rows = query.OfficerUserId.Value == Guid.Empty
                        ? rows.Where(r => r.OfficerUserId == null)
                        : rows.Where(r => r.OfficerUserId == query.OfficerUserId);
                }

                rows = (query.SubmissionStatus ?? "all").ToLowerInvariant() switch
                {
                    "complete" => rows.Where(r => r.SubmissionStatus == "Complete"),
                    "missing" => rows.Where(r => r.SubmissionStatus is "Missing" or "None"),
                    "none" => rows.Where(r => r.SubmissionStatus == "None"),
                    "declining" => rows.Where(r => r.IsDeclining),
                    _ => rows
                };

                var desc = query.SortDir == null || Descending(query.SortDir);
                Func<CenterPerformanceDto, object> key = (query.SortBy ?? "total").ToLowerInvariant() switch
                {
                    "name" => r => r.CenterName.ToLowerInvariant(),
                    "officer" => r => (r.OfficerName ?? "~").ToLowerInvariant(),
                    "men" => r => r.Men,
                    "women" => r => r.Women,
                    "children" => r => r.Children,
                    "converts" => r => r.NewConverts,
                    "average" => r => r.AveragePerMeeting,
                    "submitted" => r => r.WeeksExpected == 0 ? 1.0 : r.WeeksSubmitted / (double)r.WeeksExpected,
                    "trend" => r => r.TrendPercent ?? 0,
                    _ => r => r.TotalAttendance
                };
                var sorted = (desc ? rows.OrderByDescending(key) : rows.OrderBy(key))
                    .ThenBy(r => r.CenterName, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                return Ok(PageList(sorted, query.PageNumber, query.PageSize));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load fellowship centre performance.");
                return Fail<PaginatedResponse<CenterPerformanceDto>>("Something went wrong while loading the centre table.");
            }
        }

        private IQueryable<FellowshipAttendance> FilterRecords(DateTime? from, DateTime? to, Guid? centerId, string? search)
        {
            var records = _attendance.QueryRecords();
            if (from.HasValue)
            {
                var start = FellowshipCalendar.Day(from.Value);
                records = records.Where(a => a.Date >= start);
            }

            if (to.HasValue)
            {
                var end = FellowshipCalendar.Day(to.Value).AddDays(1);
                records = records.Where(a => a.Date < end);
            }

            if (centerId.HasValue)
            {
                records = records.Where(a => a.FellowshipCenterId == centerId.Value);
            }

            var text = SearchText(search);
            if (text != null)
            {
                records = records.Where(a => a.FellowshipCenter != null && a.FellowshipCenter.CenterName.ToLower().Contains(text));
            }

            return records;
        }

        public async Task<BaseResponse<PaginatedResponse<FellowshipAttendanceDto>>> GetAttendanceRecordsAsync(AttendanceRecordQuery query)
        {
            try
            {
                var records = FilterRecords(query.From, query.To, query.CenterId, query.Search);
                var desc = query.SortDir == null || Descending(query.SortDir);
                records = (query.SortBy ?? "date").ToLowerInvariant() switch
                {
                    "center" => desc
                        ? records.OrderByDescending(a => a.FellowshipCenter!.CenterName).ThenByDescending(a => a.Date)
                        : records.OrderBy(a => a.FellowshipCenter!.CenterName).ThenByDescending(a => a.Date),
                    "total" => desc ? records.OrderByDescending(a => a.Total).ThenByDescending(a => a.Date) : records.OrderBy(a => a.Total).ThenByDescending(a => a.Date),
                    "converts" => desc ? records.OrderByDescending(a => a.NewConverts).ThenByDescending(a => a.Date) : records.OrderBy(a => a.NewConverts).ThenByDescending(a => a.Date),
                    _ => desc
                        ? records.OrderByDescending(a => a.Date).ThenBy(a => a.FellowshipCenter!.CenterName)
                        : records.OrderBy(a => a.Date).ThenBy(a => a.FellowshipCenter!.CenterName)
                };

                var page = await PageAsync(records.Select(AttendanceProjection), query.PageNumber, query.PageSize);
                await FillRecordedByAsync(page.Data);
                return Ok(page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load fellowship attendance records.");
                return Fail<PaginatedResponse<FellowshipAttendanceDto>>("Something went wrong while loading the attendance records.");
            }
        }

        public async Task<BaseResponse<FellowshipExportDto>> GetExportAsync(FellowshipReportQuery query)
        {
            try
            {
                var report = await BuildReportAsync(query.From, query.To, query.CenterId);
                if (report == null)
                {
                    return Fail<FellowshipExportDto>("That centre was not found.");
                }

                var records = await FilterRecords(report.From, report.To, query.CenterId, null)
                    .OrderBy(a => a.Date)
                    .ThenBy(a => a.FellowshipCenter!.CenterName)
                    .Select(AttendanceProjection)
                    .ToListAsync();
                await FillRecordedByAsync(records);

                var assignments = await _centers.QueryCenters()
                    .Where(c => query.CenterId == null || c.Id == query.CenterId)
                    .OrderBy(c => c.IsArchived)
                    .ThenBy(c => c.CenterName)
                    .Select(AssignmentProjection)
                    .ToListAsync();

                return Ok(new FellowshipExportDto { Report = report, Records = records, Assignments = assignments });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build the fellowship export.");
                return Fail<FellowshipExportDto>("Something went wrong while preparing the export.");
            }
        }
    }
}
