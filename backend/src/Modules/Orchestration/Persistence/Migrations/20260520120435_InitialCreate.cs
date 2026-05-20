using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiFactory.Modules.Orchestration.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "orchestration");

            migrationBuilder.CreateTable(
                name: "app_ideas",
                schema: "orchestration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GeneralIdea = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_app_ideas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "delivery_phases",
                schema: "orchestration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppIdeaId = table.Column<Guid>(type: "uuid", nullable: false),
                    PhaseNumber = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PmPlan = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CoderBuildSummary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CoderBuildPassed = table.Column<bool>(type: "boolean", nullable: false),
                    QaScore = table.Column<int>(type: "integer", nullable: true),
                    QaFindings = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    NeedsFixBy = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_delivery_phases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "phase_transition_logs",
                schema: "orchestration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PhaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    OldStatus = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    NewStatus = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ChangedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phase_transition_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "workflow_command_receipts",
                schema: "orchestration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Operation = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    ResponseJson = table.Column<string>(type: "character varying(64000)", maxLength: 64000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_command_receipts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_delivery_phases_AppIdeaId_PhaseNumber",
                schema: "orchestration",
                table: "delivery_phases",
                columns: new[] { "AppIdeaId", "PhaseNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_delivery_phases_Status",
                schema: "orchestration",
                table: "delivery_phases",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_phase_transition_logs_ChangedAtUtc",
                schema: "orchestration",
                table: "phase_transition_logs",
                column: "ChangedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_phase_transition_logs_PhaseId",
                schema: "orchestration",
                table: "phase_transition_logs",
                column: "PhaseId");

            migrationBuilder.CreateIndex(
                name: "IX_workflow_command_receipts_IdempotencyKey_Operation",
                schema: "orchestration",
                table: "workflow_command_receipts",
                columns: new[] { "IdempotencyKey", "Operation" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "app_ideas",
                schema: "orchestration");

            migrationBuilder.DropTable(
                name: "delivery_phases",
                schema: "orchestration");

            migrationBuilder.DropTable(
                name: "phase_transition_logs",
                schema: "orchestration");

            migrationBuilder.DropTable(
                name: "workflow_command_receipts",
                schema: "orchestration");
        }
    }
}
