using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoFarmer.Migrations;

/// <inheritdoc />
public partial class _20261202115147_InitialAgroSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                password_hash = table.Column<string>(type: "text", nullable: false),
                full_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                telegram_chat_id = table.Column<long>(type: "bigint", nullable: true),
                telegram_pairing_code = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                active_telegram_project_id = table.Column<Guid>(type: "uuid", nullable: true),
                google_email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                google_access_token = table.Column<string>(type: "text", nullable: true),
                google_refresh_token = table.Column<string>(type: "text", nullable: true),
                google_token_expiry = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                google_calendar_id = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "farm_projects",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                crop_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                planted_date = table.Column<DateOnly>(type: "date", nullable: false),
                land_notes = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_farm_projects", x => x.id);
                table.ForeignKey(
                    name: "FK_farm_projects_users_user_id",
                    column: x => x.user_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "scan_logs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                scan_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                source_channel = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                gcs_image_url = table.Column<string>(type: "text", nullable: false),
                extracted_metrics = table.Column<string>(type: "jsonb", nullable: true),
                problem_column = table.Column<string>(type: "text", nullable: false),
                solution_column = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_scan_logs", x => x.id);
                table.ForeignKey(
                    name: "FK_scan_logs_farm_projects_project_id",
                    column: x => x.project_id,
                    principalTable: "farm_projects",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "maintenance_schedules",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                source_scan_id = table.Column<Guid>(type: "uuid", nullable: true),
                category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                description = table.Column<string>(type: "text", nullable: true),
                scheduled_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                google_event_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                is_completed = table.Column<bool>(type: "boolean", nullable: false),
                completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_maintenance_schedules", x => x.id);
                table.ForeignKey(
                    name: "FK_maintenance_schedules_farm_projects_project_id",
                    column: x => x.project_id,
                    principalTable: "farm_projects",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_maintenance_schedules_scan_logs_source_scan_id",
                    column: x => x.source_scan_id,
                    principalTable: "scan_logs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_farm_projects_user_id",
            table: "farm_projects",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "IX_maintenance_schedules_project_id_scheduled_date",
            table: "maintenance_schedules",
            columns: new[] { "project_id", "scheduled_date" });

        migrationBuilder.CreateIndex(
            name: "IX_maintenance_schedules_source_scan_id",
            table: "maintenance_schedules",
            column: "source_scan_id");

        migrationBuilder.CreateIndex(
            name: "IX_scan_logs_project_id_created_at",
            table: "scan_logs",
            columns: new[] { "project_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "IX_users_email",
            table: "users",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_users_telegram_chat_id",
            table: "users",
            column: "telegram_chat_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_users_telegram_pairing_code",
            table: "users",
            column: "telegram_pairing_code",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "maintenance_schedules");

        migrationBuilder.DropTable(
            name: "scan_logs");

        migrationBuilder.DropTable(
            name: "farm_projects");

        migrationBuilder.DropTable(
            name: "users");
    }
}
