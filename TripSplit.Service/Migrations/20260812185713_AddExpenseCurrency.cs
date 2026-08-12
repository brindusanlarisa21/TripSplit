using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripSplit.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Expenses",
                type: "text",
                nullable: false,
                defaultValue: "EUR");

            // Existing rows predate per-expense currency — they were priced in
            // whatever their trip's currency was, so that is what backfills them.
            migrationBuilder.Sql(@"
                UPDATE ""Expenses"" e
                SET ""Currency"" = t.""Currency""
                FROM ""Trips"" t
                WHERE e.""TripId"" = t.""Id"";
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Expenses");
        }
    }
}
