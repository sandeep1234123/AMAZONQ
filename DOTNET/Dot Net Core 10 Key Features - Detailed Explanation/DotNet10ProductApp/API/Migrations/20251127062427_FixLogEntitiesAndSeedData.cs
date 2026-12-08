using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProductApp.API.Migrations
{
    /// <inheritdoc />
    public partial class FixLogEntitiesAndSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.UpdateData(
                table: "AppVersions",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc));

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(3163) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4462) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4465) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4467) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 11, 27, 6, 24, 26, 434, DateTimeKind.Utc).AddTicks(4469) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AppVersions",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 11, 27, 6, 23, 36, 714, DateTimeKind.Utc).AddTicks(1556));

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(5917), new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(4851) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6079), new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6076) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6082), new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6081) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6085), new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6083) });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6087), new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6086) });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CreatedAt", "Description", "ImageBase64", "ImageUrl", "Name", "Price", "UpdatedAt" },
                values: new object[,]
                {
                    { 6, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6089), "Wireless earbuds with noise cancellation", null, "https://picsum.photos/400/300?random=6", "AirPods Pro", 249.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6088) },
                    { 7, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6091), "Premium noise-canceling headphones", null, "https://picsum.photos/400/300?random=7", "Sony WH-1000XM5", 399.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6090) },
                    { 8, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6093), "Hybrid gaming console", null, "https://picsum.photos/400/300?random=8", "Nintendo Switch", 299.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6092) },
                    { 9, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6096), "Advanced smartwatch with health features", null, "https://picsum.photos/400/300?random=9", "Apple Watch Series 9", 399.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6094) },
                    { 10, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6098), "Electric SUV with autopilot", null, "https://picsum.photos/400/300?random=10", "Tesla Model Y", 52999.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6096) }
                });
        }
    }
}
