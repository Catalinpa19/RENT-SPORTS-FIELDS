using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportBook.Api.Migrations
{
    /// <inheritdoc />
    public partial class BookingPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AmountBani",
                table: "Bookings",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CheckoutId",
                table: "Bookings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaidAt",
                table: "Bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CheckoutId",
                table: "Bookings",
                column: "CheckoutId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_CheckoutId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "AmountBani",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CheckoutId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PaidAt",
                table: "Bookings");
        }
    }
}
