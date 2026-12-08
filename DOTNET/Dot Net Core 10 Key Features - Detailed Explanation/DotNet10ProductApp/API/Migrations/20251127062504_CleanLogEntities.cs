using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProductApp.API.Migrations
{
    /// <inheritdoc />
    public partial class CleanLogEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AppVersions",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AppVersions",
                columns: new[] { "Id", "CreatedAt", "IsActive", "ReleaseNotes", "Version" },
                values: new object[] { 1, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "Initial release with PostgreSQL integration", "1.0.1" });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CreatedAt", "Description", "ImageBase64", "ImageUrl", "Name", "Price", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Apple MacBook Pro with M3 chip", null, "https://picsum.photos/400/300?random=1", "MacBook Pro 16\"", 2499.99m, new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(3163) },
                    { 2, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Ultra-thin laptop with Intel i7", null, "https://picsum.photos/400/300?random=2", "Dell XPS 13", 1299.99m, new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4462) },
                    { 3, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Latest iPhone with titanium design", null, "https://picsum.photos/400/300?random=3", "iPhone 15 Pro", 999.99m, new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4465) },
                    { 4, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Android flagship with AI features", null, "https://picsum.photos/400/300?random=4", "Samsung Galaxy S24", 899.99m, new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4467) },
                    { 5, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Powerful tablet for creativity", null, "https://picsum.photos/400/300?random=5", "iPad Air", 599.99m, new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4469) }
                });
        }
    }
}
