using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChurchPortal.Migrations
{
    /// <inheritdoc />
    public partial class FellowshipManagementAndAssetTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FellowshipAttendances_FellowshipCenterId",
                table: "FellowshipAttendances");

            migrationBuilder.AddColumn<string>(
                name: "ETransferEmail",
                table: "Users",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ETransferEmail",
                table: "ReimbursementRequests",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "InventorySubCategories",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssetTag",
                table: "InventoryItems",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "InventoryCategories",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "FellowshipCenters",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "FellowshipCenters",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "FellowshipCenters",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "OfficerAssignedDate",
                table: "FellowshipCenters",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OfficerUserId",
                table: "FellowshipCenters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecordedByUserId",
                table: "FellowshipAttendances",
                type: "uuid",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2677));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2681));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333333"),
                columns: new[] { "CreatedDate", "Description", "Name" },
                values: new object[] { new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2682), "Records weekly attendance for the one House Fellowship centre assigned to them", "FellowshipOfficer" });

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444444"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2693));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555555"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2696));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666666"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2698));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("77777777-7777-7777-7777-777777777777"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2700));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2701));

            migrationBuilder.UpdateData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2702));

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "CreatedDate", "Description", "IsDeleted", "Name" },
                values: new object[] { new Guid("cccccccc-cccc-cccc-cccc-cccccccccccc"), new DateTime(2026, 12, 17, 17, 22, 3, 468, DateTimeKind.Utc).AddTicks(2692), "Oversees all House Fellowship centres: officer assignments, attendance and reports", false, "FellowshipAdmin" });

            migrationBuilder.UpdateData(
                table: "UserRoles",
                keyColumn: "Id",
                keyValue: new Guid("88888888-8888-8888-8888-888888888888"),
                column: "CreatedDate",
                value: new DateTime(2026, 12, 17, 17, 22, 3, 616, DateTimeKind.Utc).AddTicks(2835));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("99999999-9999-9999-9999-999999999999"),
                columns: new[] { "CreatedDate", "ETransferEmail", "Password" },
                values: new object[] { new DateTime(2026, 12, 17, 17, 22, 3, 616, DateTimeKind.Utc).AddTicks(2671), null, "$2a$11$hBkThi9mBgrzyqiN.Z4wgeJExW.epxra.yRYSUVsNotUf8vWjbxHi" });

            migrationBuilder.CreateIndex(
                name: "IX_InventorySubCategories_CategoryId_Code",
                table: "InventorySubCategories",
                columns: new[] { "CategoryId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryItems_AssetTag",
                table: "InventoryItems",
                column: "AssetTag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryCategories_Code",
                table: "InventoryCategories",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FellowshipCenters_OfficerUserId",
                table: "FellowshipCenters",
                column: "OfficerUserId",
                unique: true,
                filter: "\"OfficerUserId\" IS NOT NULL AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_FellowshipAttendances_Date",
                table: "FellowshipAttendances",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_FellowshipAttendances_FellowshipCenterId_Date",
                table: "FellowshipAttendances",
                columns: new[] { "FellowshipCenterId", "Date" });

            migrationBuilder.AddForeignKey(
                name: "FK_FellowshipCenters_Users_OfficerUserId",
                table: "FellowshipCenters",
                column: "OfficerUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FellowshipCenters_Users_OfficerUserId",
                table: "FellowshipCenters");

            migrationBuilder.DropIndex(
                name: "IX_InventorySubCategories_CategoryId_Code",
                table: "InventorySubCategories");

            migrationBuilder.DropIndex(
                name: "IX_InventoryItems_AssetTag",
                table: "InventoryItems");

            migrationBuilder.DropIndex(
                name: "IX_InventoryCategories_Code",
                table: "InventoryCategories");

            migrationBuilder.DropIndex(
                name: "IX_FellowshipCenters_OfficerUserId",
                table: "FellowshipCenters");

            migrationBuilder.DropIndex(
                name: "IX_FellowshipAttendances_Date",
                table: "FellowshipAttendances");

            migrationBuilder.DropIndex(
                name: "IX_FellowshipAttendances_FellowshipCenterId_Date",
                table: "FellowshipAttendances");

            migrationBuilder.DeleteData(
                table: "Roles",
                keyColumn: "Id",
                keyValue: new Guid("cccccccc-cccc-cccc-cccc-cccccccccccc"));

            migrationBuilder.DropColumn(
                name: "ETransferEmail",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ETransferEmail",
                table: "ReimbursementRequests");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "InventorySubCategories");

            migrationBuilder.DropColumn(
                name: "AssetTag",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "InventoryCategories");

            migrationBuilder.DropColumn(
                name: "Area",
                table: "FellowshipCenters");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "FellowshipCenters");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "FellowshipCenters");

            migrationBuilder.DropColumn(
                name: "OfficerAssignedDate",
                table: "FellowshipCenters");

            migrationBuilder.DropColumn(
                name: "OfficerUserId",
                table: "FellowshipCenters");

            migrationBuilder.DropColumn(
                name: "RecordedByUserId",
                table: "FellowshipAttendances");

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
                columns: new[] { "CreatedDate", "Description", "Name" },
                values: new object[] { new DateTime(2026, 11, 8, 12, 10, 0, 831, DateTimeKind.Utc).AddTicks(3892), "Manages FellowshipCenters and FellowshipAttendance records", "FellowshipLeader" });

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
                name: "IX_FellowshipAttendances_FellowshipCenterId",
                table: "FellowshipAttendances",
                column: "FellowshipCenterId");
        }
    }
}
