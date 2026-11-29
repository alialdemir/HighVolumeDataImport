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
            migrationBuilder.AddColumn<string>(
                name: "display_email",
                table: "customers",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "display_national_id",
                table: "customers",
                type: "character varying(11)",
                maxLength: 11,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "display_phone",
                table: "customers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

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
            migrationBuilder.DropColumn(
                name: "display_email",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "display_national_id",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "display_phone",
                table: "customers");
        }
    }
}
