using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShipingPalletSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddIsAdminToEmployees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "Destinations",
                schema: "dbo",
                columns: table => new
                {
                    DestinationCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DestinationName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Destinations", x => x.DestinationCode);
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WindowsUserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BadgeNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsAdmin = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pallets",
                columns: table => new
                {
                    PalletNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    ClosedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByEmployeeId = table.Column<int>(type: "int", nullable: true),
                    ClosedByEmployeeId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pallets", x => x.PalletNo);
                    table.ForeignKey(
                        name: "FK_Pallets_Employees_ClosedByEmployeeId",
                        column: x => x.ClosedByEmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Pallets_Employees_CreatedByEmployeeId",
                        column: x => x.CreatedByEmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "LoadingRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckOutTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BadgeNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DestinationCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PalletNo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LotNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    EmployeeId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoadingRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoadingRecords_Destinations_DestinationCode",
                        column: x => x.DestinationCode,
                        principalSchema: "dbo",
                        principalTable: "Destinations",
                        principalColumn: "DestinationCode",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LoadingRecords_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LoadingRecords_Pallets_PalletNo",
                        column: x => x.PalletNo,
                        principalTable: "Pallets",
                        principalColumn: "PalletNo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Destinations_DestinationName",
                schema: "dbo",
                table: "Destinations",
                column: "DestinationName");

            migrationBuilder.CreateIndex(
                name: "IX_Destinations_IsActive",
                schema: "dbo",
                table: "Destinations",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_BadgeNo",
                table: "Employees",
                column: "BadgeNo");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_WindowsUserName",
                table: "Employees",
                column: "WindowsUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoadingRecords_BadgeNo",
                table: "LoadingRecords",
                column: "BadgeNo");

            migrationBuilder.CreateIndex(
                name: "IX_LoadingRecords_CheckOutTime",
                table: "LoadingRecords",
                column: "CheckOutTime");

            migrationBuilder.CreateIndex(
                name: "IX_LoadingRecords_DestinationCode",
                table: "LoadingRecords",
                column: "DestinationCode");

            migrationBuilder.CreateIndex(
                name: "IX_LoadingRecords_EmployeeId",
                table: "LoadingRecords",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_LoadingRecords_PalletNo",
                table: "LoadingRecords",
                column: "PalletNo");

            migrationBuilder.CreateIndex(
                name: "IX_Pallets_ClosedByEmployeeId",
                table: "Pallets",
                column: "ClosedByEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Pallets_CreatedByEmployeeId",
                table: "Pallets",
                column: "CreatedByEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Pallets_Status",
                table: "Pallets",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LoadingRecords");

            migrationBuilder.DropTable(
                name: "Destinations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Pallets");

            migrationBuilder.DropTable(
                name: "Employees");
        }
    }
}
