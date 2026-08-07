using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripSplit.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentFilesAndActivityLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ActivityId",
                table: "TripDocuments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "TripDocuments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalFileName",
                table: "TripDocuments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SizeBytes",
                table: "TripDocuments",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StoredFileName",
                table: "TripDocuments",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TripDocuments_ActivityId",
                table: "TripDocuments",
                column: "ActivityId");

            migrationBuilder.AddForeignKey(
                name: "FK_TripDocuments_Activities_ActivityId",
                table: "TripDocuments",
                column: "ActivityId",
                principalTable: "Activities",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TripDocuments_Activities_ActivityId",
                table: "TripDocuments");

            migrationBuilder.DropIndex(
                name: "IX_TripDocuments_ActivityId",
                table: "TripDocuments");

            migrationBuilder.DropColumn(
                name: "ActivityId",
                table: "TripDocuments");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "TripDocuments");

            migrationBuilder.DropColumn(
                name: "OriginalFileName",
                table: "TripDocuments");

            migrationBuilder.DropColumn(
                name: "SizeBytes",
                table: "TripDocuments");

            migrationBuilder.DropColumn(
                name: "StoredFileName",
                table: "TripDocuments");
        }
    }
}
