using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace kTracker.Tracker.Server.Migrations
{
    /// <inheritdoc />
    public partial class RenameFieldName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "EncryptedValue",
                schema: "public",
                table: "Credentials",
                newName: "Value");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Value",
                schema: "public",
                table: "Credentials",
                newName: "EncryptedValue");
        }
    }
}
