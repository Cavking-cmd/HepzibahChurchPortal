using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchPortal.Migrations
{
    /// <summary>
    /// One-time clean start for Accounts (requested 17 Dec 2026). Deletes every reimbursement
    /// request with its items, receipts and history, the notifications about them, the inventory
    /// records that were created when items on a request were verified, and clears the department
    /// budgets (departments themselves stay). Changes no schema. Cannot be undone.
    /// </summary>
    [DbContext(typeof(ChurchPortalDbContext))]
    [Migration("20261217190000_ResetAccountsData")]
    public partial class ResetAccountsData : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE TEMP TABLE ""_ReimbursedInventory"" AS
    SELECT DISTINCT ""InventoryItemId"" AS ""Id""
    FROM ""ReimbursementItems""
    WHERE ""InventoryItemId"" IS NOT NULL;

DELETE FROM ""Notifications"" WHERE ""ReimbursementRequestId"" IS NOT NULL;
DELETE FROM ""ReimbursementHistories"";
DELETE FROM ""ReimbursementReceipts"";
DELETE FROM ""ReimbursementItems"";
DELETE FROM ""ReimbursementRequests"";

DELETE FROM ""AuditLogs""
WHERE ""EntityName"" = 'InventoryItem'
  AND ""EntityId"" IN (SELECT ""Id"" FROM ""_ReimbursedInventory"");
DELETE FROM ""InventoryItems"" WHERE ""Id"" IN (SELECT ""Id"" FROM ""_ReimbursedInventory"");

UPDATE ""Departments"" SET ""AnnualBudget"" = 0, ""MonthlyBudget"" = NULL;

DROP TABLE ""_ReimbursedInventory"";
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Deleted data cannot be restored.
        }
    }
}
