using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShipingPalletSystem.Migrations
{
    /// <inheritdoc />
    public partial class FixPalletTransportationUnitIdRequired : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TransportationUnitId",
                table: "Pallets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "QtyBox",
                table: "LoadingRecords",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TransportationUnitId",
                table: "LoadingRecords",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSuperAdmin",
                table: "Employees",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "TransportationUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportationUnits", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pallets_TransportationUnitId",
                table: "Pallets",
                column: "TransportationUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_LoadingRecords_TransportationUnitId",
                table: "LoadingRecords",
                column: "TransportationUnitId");

            migrationBuilder.AddForeignKey(
                name: "FK_LoadingRecords_TransportationUnits_TransportationUnitId",
                table: "LoadingRecords",
                column: "TransportationUnitId",
                principalTable: "TransportationUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Pallets_TransportationUnits_TransportationUnitId",
                table: "Pallets",
                column: "TransportationUnitId",
                principalTable: "TransportationUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LoadingRecords_TransportationUnits_TransportationUnitId",
                table: "LoadingRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_Pallets_TransportationUnits_TransportationUnitId",
                table: "Pallets");

            migrationBuilder.DropTable(
                name: "TransportationUnits");

            migrationBuilder.DropIndex(
                name: "IX_Pallets_TransportationUnitId",
                table: "Pallets");

            migrationBuilder.DropIndex(
                name: "IX_LoadingRecords_TransportationUnitId",
                table: "LoadingRecords");

            migrationBuilder.DropColumn(
                name: "TransportationUnitId",
                table: "Pallets");

            migrationBuilder.DropColumn(
                name: "QtyBox",
                table: "LoadingRecords");

            migrationBuilder.DropColumn(
                name: "TransportationUnitId",
                table: "LoadingRecords");

            migrationBuilder.DropColumn(
                name: "IsSuperAdmin",
                table: "Employees");
        }
    }
}
