namespace ChurchPortal.Core.Dtos.Request
{
    public class FellowshipCenterDto
    {
        public Guid Id { get; set; }
        public required string CenterName { get; set; }
        public required string LeaderName { get; set; }
        public required string Location { get; set; }
        public string? Area { get; set; }
        public string? ContactPhone { get; set; }
        public string? Description { get; set; }
        public bool IsArchived { get; set; }
        public Guid? OfficerUserId { get; set; }
        public string? OfficerName { get; set; }
        public DateTime? OfficerAssignedDate { get; set; }
    }

    public class CreateFellowshipCenterRequestModel
    {
        public required string CenterName { get; set; }
        /// <summary>Ignored: the leader is the linked officer.</summary>
        public string? LeaderName { get; set; }
        public required string Location { get; set; }
        public string? Area { get; set; }
        public string? ContactPhone { get; set; }
        public string? Description { get; set; }
    }

    public class UpdateFellowshipCenterModel
    {
        public required Guid Id { get; set; }
        public required string CenterName { get; set; }
        /// <summary>Ignored: the leader is the linked officer.</summary>
        public string? LeaderName { get; set; }
        public required string Location { get; set; }
        public string? Area { get; set; }
        public string? ContactPhone { get; set; }
        public string? Description { get; set; }
    }
}
