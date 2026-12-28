using System;
using ChurchPortal.DataContext;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchPortal.Migrations
{
    /// <summary>
    /// A physical item on a reimbursement request now records its inventory sub-category
    /// (e.g. Furniture → Chairs), how many units were bought and where they will be kept. At final
    /// approval the item is added to inventory with that and each unit gets its serial number.
    /// Existing rows get Quantity 1 and no category or location, so nothing changes for them.
    /// </summary>
    [DbContext(typeof(ChurchPortalDbContext))]
    [Migration("20261228180000_ReimbursementItemInventoryDetails")]
    public partial class ReimbursementItemInventoryDetails : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SubCategoryId",
                table: "ReimbursementItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "ReimbursementItems",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Location",
                table: "ReimbursementItems",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReimbursementItems_SubCategoryId",
                table: "ReimbursementItems",
                column: "SubCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReimbursementItems_InventorySubCategories_SubCategoryId",
                table: "ReimbursementItems",
                column: "SubCategoryId",
                principalTable: "InventorySubCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReimbursementItems_InventorySubCategories_SubCategoryId",
                table: "ReimbursementItems");

            migrationBuilder.DropIndex(
                name: "IX_ReimbursementItems_SubCategoryId",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(name: "SubCategoryId", table: "ReimbursementItems");
            migrationBuilder.DropColumn(name: "Quantity", table: "ReimbursementItems");
            migrationBuilder.DropColumn(name: "Location", table: "ReimbursementItems");
        }
    }
}
