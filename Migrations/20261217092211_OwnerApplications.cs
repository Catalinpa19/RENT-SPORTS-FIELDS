using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportBook.Api.Migrations
{
    /// <inheritdoc />
    public partial class OwnerApplications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OwnerRequest",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerRequest",
                table: "Users");
        }
    }
}
