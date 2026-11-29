using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HighVolumeDataImport.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddImportStatistics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "import_statistics",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    total_imports = table.Column<int>(type: "integer", nullable: false),
                    completed_imports = table.Column<int>(type: "integer", nullable: false),
                    active_imports = table.Column<int>(type: "integer", nullable: false),
                    partially_completed_imports = table.Column<int>(type: "integer", nullable: false),
                    failed_imports = table.Column<int>(type: "integer", nullable: false),
                    cancelled_imports = table.Column<int>(type: "integer", nullable: false),
                    total_records = table.Column<long>(type: "bigint", nullable: false),
                    processed_records = table.Column<long>(type: "bigint", nullable: false),
                    successful_records = table.Column<long>(type: "bigint", nullable: false),
                    failed_records = table.Column<long>(type: "bigint", nullable: false),
                    duplicate_records = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_statistics", x => x.user_id);
                });

            // Databases created before this table existed need a one-time backfill.
            // After this, deltas are applied by ImportStatisticsWriter on every import event.
            migrationBuilder.Sql("""
                INSERT INTO import_statistics (
                    user_id, updated_at, total_imports, completed_imports, active_imports,
                    partially_completed_imports, failed_imports, cancelled_imports,
                    total_records, processed_records, successful_records, failed_records, duplicate_records)
                SELECT
                    'local-user', now(),
                    COUNT(*)::int,
                    COUNT(*) FILTER (WHERE status = 2)::int,
                    COUNT(*) FILTER (WHERE status IN (0, 1))::int,
                    COUNT(*) FILTER (WHERE status = 3)::int,
                    COUNT(*) FILTER (WHERE status = 4)::int,
                    COUNT(*) FILTER (WHERE status = 5)::int,
                    COALESCE(SUM(total_records), 0),
                    COALESCE(SUM(processed_records), 0),
                    COALESCE(SUM(successful_records), 0),
                    COALESCE(SUM(failed_records), 0),
                    COALESCE(SUM(duplicate_records), 0)
                FROM import_jobs
                ON CONFLICT (user_id) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "import_statistics");
        }
    }
}
