using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripSplit.Service.Migrations
{
    public partial class AddPaymentLink : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentLink",
                table: "Users",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaymentLink",
                table: "Users");
        }
    }
}
