using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanShark.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLendingOffersAndMatchingCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Purpose",
                table: "LoanRequests",
                type: "nvarchar(100)",
                nullable: false,
                defaultValue: "Unspecified");

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "LoanRequests",
                type: "nvarchar(100)",
                nullable: false,
                defaultValue: "Unspecified");

            migrationBuilder.CreateTable(
                name: "LendingOffers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LenderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AmountAvailable = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    MaximumAnnualInterestRate = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    MaximumTermDays = table.Column<int>(type: "int", nullable: false),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LendingOffers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LendingOffers_Users_LenderId",
                        column: x => x.LenderId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LendingOffers_LenderId",
                table: "LendingOffers",
                column: "LenderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LendingOffers");

            migrationBuilder.DropColumn(
                name: "Purpose",
                table: "LoanRequests");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "LoanRequests");
        }
    }
}
