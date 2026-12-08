using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ProductApp.API.Migrations
{
    /// <inheritdoc />
    public partial class UpdateLogEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Level = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    Exception = table.Column<string>(type: "text", nullable: true),
                    Properties = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReleaseNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ImageBase64 = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: true),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    EntityName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EntityId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OldValues = table.Column<string>(type: "text", nullable: true),
                    NewValues = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    RoleId = table.Column<int>(type: "integer", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "AppVersions",
                columns: new[] { "Id", "CreatedAt", "IsActive", "ReleaseNotes", "Version" },
                values: new object[] { 1, new DateTime(2025, 11, 27, 6, 23, 36, 714, DateTimeKind.Utc).AddTicks(1556), true, "Initial release with PostgreSQL integration", "1.0.1" });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CreatedAt", "Description", "ImageBase64", "ImageUrl", "Name", "Price", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(5917), "Apple MacBook Pro with M3 chip", null, "https://picsum.photos/400/300?random=1", "MacBook Pro 16\"", 2499.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(4851) },
                    { 2, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6079), "Ultra-thin laptop with Intel i7", null, "https://picsum.photos/400/300?random=2", "Dell XPS 13", 1299.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6076) },
                    { 3, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6082), "Latest iPhone with titanium design", null, "https://picsum.photos/400/300?random=3", "iPhone 15 Pro", 999.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6081) },
                    { 4, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6085), "Android flagship with AI features", null, "https://picsum.photos/400/300?random=4", "Samsung Galaxy S24", 899.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6083) },
                    { 5, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6087), "Powerful tablet for creativity", null, "https://picsum.photos/400/300?random=5", "iPad Air", 599.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6086) },
                    { 6, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6089), "Wireless earbuds with noise cancellation", null, "https://picsum.photos/400/300?random=6", "AirPods Pro", 249.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6088) },
                    { 7, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6091), "Premium noise-canceling headphones", null, "https://picsum.photos/400/300?random=7", "Sony WH-1000XM5", 399.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6090) },
                    { 8, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6093), "Hybrid gaming console", null, "https://picsum.photos/400/300?random=8", "Nintendo Switch", 299.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6092) },
                    { 9, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6096), "Advanced smartwatch with health features", null, "https://picsum.photos/400/300?random=9", "Apple Watch Series 9", 399.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6094) },
                    { 10, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6098), "Electric SUV with autopilot", null, "https://picsum.photos/400/300?random=10", "Tesla Model Y", 52999.99m, new DateTime(2025, 11, 27, 6, 23, 36, 713, DateTimeKind.Utc).AddTicks(6096) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Name",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId",
                table: "UserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppLogs");

            migrationBuilder.DropTable(
                name: "AppVersions");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
