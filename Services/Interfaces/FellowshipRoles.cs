namespace ChurchPortal.Services.Interfaces
{
    /// <summary>Role names used by the House Fellowship module.</summary>
    public static class FellowshipRoles
    {
        /// <summary>Records attendance for the one centre assigned to them.</summary>
        public const string Officer = "FellowshipOfficer";

        /// <summary>Oversees every centre, assignments and reports.</summary>
        public const string Admin = "FellowshipAdmin";

        /// <summary>Everyone with Fellowship Admin powers (for [Authorize(Roles = ...)]).</summary>
        public const string Managers = "FellowshipAdmin,Admin,AccountsAdmin";

        /// <summary>Leader name shown on a centre with no linked officer; linking sets the officer's name.</summary>
        public const string UnlinkedLeader = "Not linked";

        public static readonly string[] ManagerRoles = { Admin, "Admin", "AccountsAdmin" };
    }
}
