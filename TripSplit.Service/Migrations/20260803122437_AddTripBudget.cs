using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripSplit.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddTripBudget : Migration
    {
        // Note: ActivityProposals / Messages / ProposalVotes / Settlements were created
        // outside the migration history and already exist in the database, so the
        // scaffolded CreateTable operations for them were removed. The model snapshot
        // still tracks them, so future migrations stay correct.

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Budget",
                table: "Trips",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Trips",
                type: "text",
                nullable: false,
                defaultValue: "EUR");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Budget",
                table: "Trips");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Trips");
        }
    }
}
