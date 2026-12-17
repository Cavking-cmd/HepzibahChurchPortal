using ChurchPortal.Core.Dtos;
using ChurchPortal.Core.Dtos.Request;
using ChurchPortal.Core.Entities;
using ChurchPortal.Repositories.Interfaces;
using ChurchPortal.Services.Interfaces;

namespace ChurchPortal.Services.Implementations
{
    public class FellowshipCenterService : IFellowshipCenterService
    {
        private readonly IFellowshipCenterRepository _fellowshipCenterRepository;
        private readonly IFellowshipAttendanceRepository _fellowshipAttendanceRepository;
        private readonly IAuditLogRepository _auditLogRepository;
        private readonly IUnitOfWork _unitOfWork;

        public FellowshipCenterService(
            IFellowshipCenterRepository fellowshipCenterRepository,
            IFellowshipAttendanceRepository fellowshipAttendanceRepository,
            IAuditLogRepository auditLogRepository,
            IUnitOfWork unitOfWork)
        {
            _fellowshipCenterRepository = fellowshipCenterRepository;
            _fellowshipAttendanceRepository = fellowshipAttendanceRepository;
            _auditLogRepository = auditLogRepository;
            _unitOfWork = unitOfWork;
        }

        internal static FellowshipCenterDto ToDto(FellowshipCenter c) => new FellowshipCenterDto
        {
            Id = c.Id,
            CenterName = c.CenterName,
            LeaderName = c.LeaderName,
            Location = c.Location,
            Area = c.Area,
            ContactPhone = c.ContactPhone,
            Description = c.Description,
            IsArchived = c.IsArchived,
            OfficerUserId = c.OfficerUserId,
            OfficerName = c.OfficerUser == null ? null : (string.IsNullOrWhiteSpace(c.OfficerUser.DisplayName) ? c.OfficerUser.Email : c.OfficerUser.DisplayName),
            OfficerAssignedDate = c.OfficerAssignedDate
        };

        private static string? Clean(string? value, int max)
        {
            var trimmed = value?.Trim();
            if (string.IsNullOrEmpty(trimmed)) return null;
            return trimmed.Length > max ? trimmed[..max] : trimmed;
        }

        public async Task<BaseResponse<FellowshipCenterDto>> CreateAsync(CreateFellowshipCenterRequestModel model, Guid userId)
        {
            try
            {
                if (Validator.CheckNull(model) || Validator.CheckString(model.CenterName))
                {
                    return new BaseResponse<FellowshipCenterDto> { Message = "Center name is required.", Status = false, Data = null };
                }

                var name = model.CenterName.Trim();
                var duplicate = await _fellowshipCenterRepository.CheckAsync(a => a.CenterName.ToLower() == name.ToLower() && !a.IsDeleted);
                if (Validator.CheckDuplicate(duplicate))
                {
                    return new BaseResponse<FellowshipCenterDto> { Message = "A fellowship center with this name already exists.", Status = false, Data = null };
                }

                if (Validator.CheckString(model.Location))
                {
                    return new BaseResponse<FellowshipCenterDto> { Message = "The centre's address is required.", Status = false, Data = null };
                }

                var center = new FellowshipCenter
                {
                    CenterName = name,
                    // The leader is whoever gets linked as the centre's officer.
                    LeaderName = FellowshipRoles.UnlinkedLeader,
                    Location = model.Location.Trim(),
                    Area = Clean(model.Area, 120),
                    ContactPhone = Clean(model.ContactPhone, 40),
                    Description = Clean(model.Description, 1000)
                };

                await _fellowshipCenterRepository.CreateAsync(center);
                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(FellowshipCenter),
                    EntityId = center.Id,
                    Action = "Create",
                    UserId = userId
                });
                await _unitOfWork.SaveChangesAsync();

                return new BaseResponse<FellowshipCenterDto> { Message = "Fellowship center created successfully.", Status = true, Data = ToDto(center) };
            }
            catch (Exception ex)
            {
                return new BaseResponse<FellowshipCenterDto> { Message = ex.Message, Status = false, Data = null };
            }
        }

        public async Task<BaseResponse<ICollection<FellowshipCenterDto>>> GetAll()
        {
            try
            {
                var centers = await _fellowshipCenterRepository.GetAllWithOfficerAsync();
                return new BaseResponse<ICollection<FellowshipCenterDto>> { Message = "Fellowship centers found", Status = true, Data = centers.Select(ToDto).ToList() };
            }
            catch (Exception ex)
            {
                return new BaseResponse<ICollection<FellowshipCenterDto>> { Message = ex.Message, Status = false, Data = null };
            }
        }

        public async Task<BaseResponse<FellowshipCenterDto>> GetAsync(Guid id)
        {
            var center = await _fellowshipCenterRepository.GetWithOfficerAsync(id);
            if (center == null)
            {
                return new BaseResponse<FellowshipCenterDto> { Message = "Fellowship center not found.", Status = false, Data = null };
            }
            return new BaseResponse<FellowshipCenterDto> { Message = "Fellowship center found", Status = true, Data = ToDto(center) };
        }

        public async Task<BaseResponse<FellowshipCenterDto>> UpdateAsync(UpdateFellowshipCenterModel model, Guid userId)
        {
            try
            {
                var center = await _fellowshipCenterRepository.GetByIdAsync(model.Id);
                if (center == null)
                {
                    return new BaseResponse<FellowshipCenterDto> { Message = "Fellowship center not found.", Status = false, Data = null };
                }

                if (Validator.CheckString(model.CenterName) || Validator.CheckString(model.Location))
                {
                    return new BaseResponse<FellowshipCenterDto> { Message = "Centre name and address are required.", Status = false, Data = null };
                }

                var name = model.CenterName.Trim();
                var duplicate = await _fellowshipCenterRepository.CheckAsync(a => a.Id != model.Id && a.CenterName.ToLower() == name.ToLower() && !a.IsDeleted);
                if (duplicate)
                {
                    return new BaseResponse<FellowshipCenterDto> { Message = "A fellowship center with this name already exists.", Status = false, Data = null };
                }

                center.CenterName = name;
                // LeaderName follows the linked officer (see Centre linking), so it is not edited here.
                center.Location = model.Location.Trim();
                center.Area = Clean(model.Area, 120);
                center.ContactPhone = Clean(model.ContactPhone, 40);
                if (model.Description != null)
                {
                    center.Description = Clean(model.Description, 1000);
                }

                await _fellowshipCenterRepository.Update(center);
                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(FellowshipCenter),
                    EntityId = center.Id,
                    Action = "Update",
                    UserId = userId
                });
                await _unitOfWork.SaveChangesAsync();

                return new BaseResponse<FellowshipCenterDto> { Message = "Fellowship center updated successfully.", Status = true, Data = ToDto(center) };
            }
            catch (Exception ex)
            {
                return new BaseResponse<FellowshipCenterDto> { Message = ex.Message, Status = false, Data = null };
            }
        }

        public async Task<BaseResponse<bool>> SoftDeleteAsync(Guid id, Guid userId)
        {
            try
            {
                var center = await _fellowshipCenterRepository.GetByIdAsync(id);
                if (center == null)
                {
                    return new BaseResponse<bool> { Message = "Fellowship center not found.", Status = false, Data = false };
                }

                var hasAttendance = await _fellowshipAttendanceRepository.CheckAsync(a => a.FellowshipCenterId == id && !a.IsDeleted);
                if (hasAttendance)
                {
                    return new BaseResponse<bool> { Message = "Cannot delete this fellowship center because attendance records depend on it.", Status = false, Data = false };
                }

                // A deleted centre frees its officer for another centre.
                center.OfficerUserId = null;
                center.OfficerAssignedDate = null;
                await _fellowshipCenterRepository.SoftDeleteAsync(center);
                await _auditLogRepository.CreateAsync(new AuditLog
                {
                    EntityName = nameof(FellowshipCenter),
                    EntityId = center.Id,
                    Action = "Delete",
                    UserId = userId
                });
                await _unitOfWork.SaveChangesAsync();

                return new BaseResponse<bool> { Message = "Fellowship center deleted successfully.", Status = true, Data = true };
            }
            catch (Exception ex)
            {
                return new BaseResponse<bool> { Message = ex.Message, Status = false, Data = false };
            }
        }
    }
}
