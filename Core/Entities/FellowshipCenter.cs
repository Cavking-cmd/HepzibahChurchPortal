namespace ChurchPortal.Core.Entities
{
    public class FellowshipCenter : BaseEntity
    {
        public required string CenterName { get; set; }
        /// <summary>Name of the house host (kept for older reports).</summary>
        public required string LeaderName { get; set; }
        /// <summary>Street address of the house.</summary>
        public required string Location { get; set; }
        /// <summary>Part of the city, e.g. "Chalmers (Elmwood)".</summary>
        public string? Area { get; set; }
        /// <summary>Host's contact phone number.</summary>
        public string? ContactPhone { get; set; }
        public string? Description { get; set; }

        /// <summary>
        /// True for a centre that no longer meets. It stays in history and reports but cannot be
        /// assigned an officer and is not expected to submit attendance.
        /// </summary>
        public bool IsArchived { get; set; }

        /// <summary>
        /// The Fellowship Officer responsible for this centre. A unique index makes sure one officer
        /// holds at most one centre (and each centre has at most one officer).
        /// </summary>
        public Guid? OfficerUserId { get; set; }
        public User? OfficerUser { get; set; }
        public DateTime? OfficerAssignedDate { get; set; }

        public ICollection<FellowshipAttendance> FellowshipAttendances { get; set; } = new List<FellowshipAttendance>();
    }
}
