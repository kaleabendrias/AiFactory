using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiFactory.Modules.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "projects");

            migrationBuilder.CreateTable(
                name: "product_work_items",
                schema: "projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_work_items", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_product_work_items_CreatedAtUtc",
                schema: "projects",
                table: "product_work_items",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_product_work_items_Status",
                schema: "projects",
                table: "product_work_items",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_work_items",
                schema: "projects");
        }
    }
}
