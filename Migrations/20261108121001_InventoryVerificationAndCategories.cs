using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchPortal.Migrations
{
    /// <inheritdoc />
    public partial class InventoryVerificationAndCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "InventoryOverride",
                table: "ReimbursementRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "InventoryOverrideReason",
                table: "ReimbursementRequests",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InventoryItemId",
                table: "ReimbursementItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ItemType",
                table: "ReimbursementItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "VerificationNotes",
                table: "ReimbursementItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VerificationStatus",
                table: "ReimbursementItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "VerifiedBy",
                table: "ReimbursementItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerifiedByName",
                table: "ReimbursementItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedDate",
                table: "ReimbursementItems",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SubCategoryId",
                table: "InventoryItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InventoryCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InventorySubCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventorySubCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InventorySubCategories_InventoryCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "InventoryCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3887));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3891));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333333"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3892));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444444"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3898));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555555"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3899));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666666"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3901));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("77777777-7777-7777-7777-777777777777"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3902));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3903));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3904));

            migrationBuilder.UpdateData(
                table: "UserRoles",
                keyColumn: "Id",
                keyValue: new Guid("88888888-8888-8888-8888-888888888888"),
                column: "CreatedDate",
                value: new DateTime(2026, 11, 8, 12, 10, 0, 997, DateTimeKind.Utc).AddTicks(3655));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("99999999-9999-9999-9999-999999999999"),
                columns: new[] { "CreatedDate", "Password" },
                values: new object[] { new DateTime(2026, 11, 8, 12, 10, 0, 997, DateTimeKind.Utc).AddTicks(3405), "$2a$11$i2cmPYfaHBJFdbA0VlK7wusFEZ0oj8TuefmABawOMBQJcVdgVKrGK" });

            migrationBuilder.CreateIndex(
                name: "IX_ReimbursementItems_InventoryItemId",
                table: "ReimbursementItems",
                column: "InventoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ReimbursementItems_VerificationStatus",
                table: "ReimbursementItems",
                column: "VerificationStatus");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryItems_SubCategoryId",
                table: "InventoryItems",
                column: "SubCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryCategories_NormalizedName",
                table: "InventoryCategories",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventorySubCategories_CategoryId_NormalizedName",
                table: "InventorySubCategories",
                columns: new[] { "CategoryId", "NormalizedName" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryItems_InventorySubCategories_SubCategoryId",
                table: "InventoryItems",
                column: "SubCategoryId",
                principalTable: "InventorySubCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReimbursementItems_InventoryItems_InventoryItemId",
                table: "ReimbursementItems",
                column: "InventoryItemId",
                principalTable: "InventoryItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ReimbursementRequests_Users_PayeeUserId",
                table: "ReimbursementRequests",
                column: "PayeeUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InventoryItems_InventorySubCategories_SubCategoryId",
                table: "InventoryItems");

            migrationBuilder.DropForeignKey(
                name: "FK_ReimbursementItems_InventoryItems_InventoryItemId",
                table: "ReimbursementItems");

            migrationBuilder.DropForeignKey(
                name: "FK_ReimbursementRequests_Users_PayeeUserId",
                table: "ReimbursementRequests");

            migrationBuilder.DropTable(
                name: "InventorySubCategories");

            migrationBuilder.DropTable(
                name: "InventoryCategories");

            migrationBuilder.DropIndex(
                name: "IX_ReimbursementItems_InventoryItemId",
                table: "ReimbursementItems");

            migrationBuilder.DropIndex(
                name: "IX_ReimbursementItems_VerificationStatus",
                table: "ReimbursementItems");

            migrationBuilder.DropIndex(
                name: "IX_InventoryItems_SubCategoryId",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "InventoryOverride",
                table: "ReimbursementRequests");

            migrationBuilder.DropColumn(
                name: "InventoryOverrideReason",
                table: "ReimbursementRequests");

            migrationBuilder.DropColumn(
                name: "InventoryItemId",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(
                name: "ItemType",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(
                name: "VerificationNotes",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(
                name: "VerificationStatus",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(
                name: "VerifiedBy",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(
                name: "VerifiedByName",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(
                name: "VerifiedDate",
                table: "ReimbursementItems");

            migrationBuilder.DropColumn(
                name: "SubCategoryId",
                table: "InventoryItems");

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7889));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7892));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333333"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7894));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444444"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7895));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555555"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7896));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666666"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7897));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("77777777-7777-7777-7777-777777777777"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7898));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7903));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 44, 871, DateTimeKind.Utc).AddTicks(7904));

            migrationBuilder.UpdateData(
                table: "UserRoles",
                keyColumn: "Id",
                keyValue: new Guid("88888888-8888-8888-8888-888888888888"),
                column: "CreatedDate",
                value: new DateTime(2026, 10, 28, 1, 34, 45, 61, DateTimeKind.Utc).AddTicks(4904));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("99999999-9999-9999-9999-999999999999"),
                columns: new[] { "CreatedDate", "Password" },
                values: new object[] { new DateTime(2026, 10, 28, 1, 34, 45, 61, DateTimeKind.Utc).AddTicks(4826), "$2a$11$omLcjPUFEEzivULTBob8jO.cns.heltGZulyV9RPGNue45obTVa6m" });
        }
    }
}
