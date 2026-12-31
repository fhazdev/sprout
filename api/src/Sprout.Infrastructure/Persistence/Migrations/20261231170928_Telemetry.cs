using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sprout.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Telemetry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telemetry_days",
                columns: table => new
                {
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    database_bytes = table.Column<long>(type: "bigint", nullable: true),
                    neon_compute_seconds = table.Column<long>(type: "bigint", nullable: true),
                    neon_storage_bytes = table.Column<long>(type: "bigint", nullable: true),
                    aws_spend = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_telemetry_days", x => x.day);
                });

            migrationBuilder.CreateTable(
                name: "telemetry_errors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    endpoint = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    exception = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    trace_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    gateway_request_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_telemetry_errors", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "telemetry_totals",
                columns: table => new
                {
                    period = table.Column<int>(type: "integer", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    count = table.Column<int>(type: "integer", nullable: false),
                    total_ms = table.Column<double>(type: "double precision", nullable: false),
                    max_ms = table.Column<double>(type: "double precision", nullable: false),
                    durations = table.Column<int[]>(type: "integer[]", nullable: false),
                    queries = table.Column<int>(type: "integer", nullable: false),
                    rows = table.Column<long>(type: "bigint", nullable: false),
                    measured_rows = table.Column<long>(type: "bigint", nullable: false),
                    scanned_rows = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_telemetry_totals", x => new { x.period, x.kind, x.starts_at, x.name, x.status, x.code });
                });

            migrationBuilder.CreateIndex(
                name: "ix_telemetry_errors_at",
                table: "telemetry_errors",
                column: "at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telemetry_days");

            migrationBuilder.DropTable(
                name: "telemetry_errors");

            migrationBuilder.DropTable(
                name: "telemetry_totals");
        }
    }
}
