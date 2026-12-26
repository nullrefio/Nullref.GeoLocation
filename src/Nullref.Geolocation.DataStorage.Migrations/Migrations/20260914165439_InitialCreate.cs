using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Nullref.Geolocation.DataStorage.Migrations.Migrations;

[DbContext(typeof(GeoLocationDataContext))]
[Migration("20260914165439_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:CollationDefinition:ci_collation", "en-u-ks-primary,en-u-ks-primary,icu,False");

        migrationBuilder.CreateTable(
            name: "city",
            columns: table => new
            {
                city_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                population = table.Column<int>(type: "integer", nullable: true),
                state = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_city", x => x.city_id);
            });

        migrationBuilder.CreateTable(
            name: "state",
            columns: table => new
            {
                state_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                abbr = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false, collation: "ci_collation"),
                description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, collation: "ci_collation"),
                name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false, collation: "ci_collation"),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_state", x => x.state_id);
            });

        migrationBuilder.CreateTable(
            name: "zip",
            columns: table => new
            {
                zip_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                city = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                latitude = table.Column<double>(type: "double precision", nullable: true),
                longitude = table.Column<double>(type: "double precision", nullable: true),
                name = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, collation: "ci_collation"),
                population = table.Column<int>(type: "integer", nullable: true),
                state = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_zip", x => x.zip_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_city_name",
            table: "city",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "ix_city_state",
            table: "city",
            column: "state");

        migrationBuilder.CreateIndex(
            name: "ix_state_abbr",
            table: "state",
            column: "abbr");

        migrationBuilder.CreateIndex(
            name: "ix_state_name",
            table: "state",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "ix_zip_city",
            table: "zip",
            column: "city");

        migrationBuilder.CreateIndex(
            name: "ix_zip_name",
            table: "zip",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "ix_zip_population",
            table: "zip",
            column: "population");

        migrationBuilder.CreateIndex(
            name: "ix_zip_state",
            table: "zip",
            column: "state");
    }
}
