using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HighVolumeDataImport.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerDisplayColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IF NOT EXISTS keeps this migration replayable when a previous run added the
            // columns but did not record the migration in __EFMigrationsHistory.
            migrationBuilder.Sql("""
                ALTER TABLE customers ADD COLUMN IF NOT EXISTS display_email character varying(300) NOT NULL DEFAULT '';
                ALTER TABLE customers ADD COLUMN IF NOT EXISTS display_national_id character varying(11) NOT NULL DEFAULT '';
                ALTER TABLE customers ADD COLUMN IF NOT EXISTS display_phone character varying(20) NULL;
                """);

            // Existing rows were written before display values were persisted, so derive them once.
            migrationBuilder.Sql("""
                UPDATE customers
                SET display_national_id =
                    CASE
                        WHEN national_id IS NULL OR length(national_id) < 4 THEN '••••••••••'
                        ELSE substring(national_id from 1 for 3) || '••••••' || right(national_id, 2)
                    END;

                UPDATE customers
                SET display_email =
                    CASE
                        WHEN email IS NULL OR position('@' in email) <= 1 THEN '***'
                        ELSE left(email, least(2, position('@' in email) - 1))
                             || '***' || substring(email from position('@' in email))
                    END;

                UPDATE customers
                SET display_phone =
                    CASE
                        WHEN phone IS NULL OR btrim(phone) = '' THEN NULL
                        WHEN length(btrim(phone)) <= 5 THEN repeat('•', length(btrim(phone)))
                        ELSE left(btrim(phone), 3)
                             || repeat('•', length(btrim(phone)) - 5)
                             || right(btrim(phone), 2)
                    END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE customers DROP COLUMN IF EXISTS display_email;
                ALTER TABLE customers DROP COLUMN IF EXISTS display_national_id;
                ALTER TABLE customers DROP COLUMN IF EXISTS display_phone;
                """);
        }
    }
}
