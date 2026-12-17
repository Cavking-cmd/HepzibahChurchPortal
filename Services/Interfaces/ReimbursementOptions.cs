namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// Reimbursement workflow switches, bound from the "Reimbursements" section of
    /// appsettings or environment variables (e.g. Reimbursements__RequireInventoryVerification=true).
    /// </summary>
    public class ReimbursementOptions
    {
        /// <summary>
        /// When true, physical items on a submitted request go to the Inventory Officer to verify,
        /// the Accounts Officer can't forward until they are verified, and the Accounts Admin needs
        /// an override reason to approve without it. Off for now: the Inventory Officer is not part
        /// of the reimbursement workflow, and items are only marked Physical or Service.
        /// </summary>
        public bool RequireInventoryVerification { get; set; }
    }
}
