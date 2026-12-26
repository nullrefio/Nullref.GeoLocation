using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Nullref.Geolocation.DataStorage.Migrations.Migrations;

[DbContext(typeof(GeoLocationDataContext))]
[Migration("20261029193631_DataAugmentation")]
public partial class DataAugmentation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_zip_name",
            table: "zip");

        migrationBuilder.DropIndex(
            name: "ix_state_abbr",
            table: "state");

        migrationBuilder.AlterDatabase(
            collation: "ci_collation",
            oldCollation: "ci_collation")
            .Annotation("Npgsql:CollationDefinition:ci_collation", "en-u-ks-primary,en-u-ks-primary,icu,False")
            .Annotation("Npgsql:PostgresExtension:postgis", ",,")
            .OldAnnotation("Npgsql:CollationDefinition:ci_collation", "en-u-ks-primary,en-u-ks-primary,icu,False");

        migrationBuilder.AddColumn<string>(
            name: "alternate_city",
            table: "zip",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "cbsa_code",
            table: "zip",
            type: "character varying(5)",
            maxLength: 5,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<int>(
            name: "congress",
            table: "zip",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "congressional_district",
            table: "zip",
            type: "character varying(10)",
            maxLength: 10,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "county_fips",
            table: "zip",
            type: "character varying(5)",
            maxLength: 5,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<double>(
            name: "density_per_sq_mi",
            table: "zip",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "elevation_ft",
            table: "zip",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<Point>(
            name: "geom",
            table: "zip",
            type: "geometry (Point, 4326)",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "is_residential",
            table: "zip",
            type: "boolean",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "land_area_sq_mi",
            table: "zip",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "observes_dst",
            table: "zip",
            type: "boolean",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "parent_zcta",
            table: "zip",
            type: "character varying(5)",
            maxLength: 5,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<int>(
            name: "population2020",
            table: "zip",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "population_moe",
            table: "zip",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "population_year",
            table: "zip",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "time_zone",
            table: "zip",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "usps_city",
            table: "zip",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<int>(
            name: "utc_offset_std",
            table: "zip",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "water_area_sq_mi",
            table: "zip",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "zcta",
            table: "zip",
            type: "character varying(5)",
            maxLength: 5,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "capital_city",
            table: "state",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "fips",
            table: "state",
            type: "character varying(2)",
            maxLength: 2,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<double>(
            name: "land_area_sq_mi",
            table: "state",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "population",
            table: "state",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "population_year",
            table: "state",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<List<string>>(
            name: "time_zones",
            table: "state",
            type: "text[]",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "cbsa_code",
            table: "city",
            type: "character varying(5)",
            maxLength: 5,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "county_fips",
            table: "city",
            type: "character varying(5)",
            maxLength: 5,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<double>(
            name: "density_per_sq_mi",
            table: "city",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "description",
            table: "city",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<double>(
            name: "elevation_ft",
            table: "city",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "is_county_seat",
            table: "city",
            type: "boolean",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "land_area_sq_mi",
            table: "city",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "latitude",
            table: "city",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<double>(
            name: "longitude",
            table: "city",
            type: "double precision",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "place_geoid",
            table: "city",
            type: "character varying(10)",
            maxLength: 10,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "place_type",
            table: "city",
            type: "character varying(30)",
            maxLength: 30,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "population_source",
            table: "city",
            type: "character varying(30)",
            maxLength: 30,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<int>(
            name: "population_year",
            table: "city",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "postal_area_population",
            table: "city",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "time_zone",
            table: "city",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "website",
            table: "city",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "wikidata_id",
            table: "city",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.AddColumn<string>(
            name: "wikipedia_url",
            table: "city",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true,
            collation: "ci_collation");

        migrationBuilder.CreateTable(
            name: "cbsa",
            columns: table => new
            {
                cbsa_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                code = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, collation: "ci_collation"),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true, collation: "ci_collation"),
                csa_code = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true, collation: "ci_collation"),
                csa_title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci_collation"),
                population = table.Column<int>(type: "integer", nullable: true),
                population_year = table.Column<int>(type: "integer", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_cbsa", x => x.cbsa_id);
            });

        migrationBuilder.CreateTable(
            name: "county",
            columns: table => new
            {
                county_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                fips = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, collation: "ci_collation"),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                state = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                population = table.Column<int>(type: "integer", nullable: true),
                population_year = table.Column<int>(type: "integer", nullable: true),
                land_area_sq_mi = table.Column<double>(type: "double precision", nullable: true),
                water_area_sq_mi = table.Column<double>(type: "double precision", nullable: true),
                latitude = table.Column<double>(type: "double precision", nullable: true),
                longitude = table.Column<double>(type: "double precision", nullable: true),
                cbsa_code = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true, collation: "ci_collation"),
                nri_risk_rating = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true, collation: "ci_collation"),
                nri_risk_score = table.Column<double>(type: "double precision", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_county", x => x.county_id);
            });

        migrationBuilder.CreateTable(
            name: "county_hazard",
            columns: table => new
            {
                county_hazard_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                county_fips = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, collation: "ci_collation"),
                hazard = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                risk_rating = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true, collation: "ci_collation"),
                risk_score = table.Column<double>(type: "double precision", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_county_hazard", x => x.county_hazard_id);
            });

        migrationBuilder.CreateTable(
            name: "county_profile",
            columns: table => new
            {
                county_profile_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                county_fips = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, collation: "ci_collation"),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                survey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, collation: "ci_collation"),
                median_age = table.Column<double>(type: "double precision", nullable: true),
                median_household_income = table.Column<int>(type: "integer", nullable: true),
                median_household_income_moe = table.Column<int>(type: "integer", nullable: true),
                per_capita_income = table.Column<int>(type: "integer", nullable: true),
                median_home_value = table.Column<int>(type: "integer", nullable: true),
                median_gross_rent = table.Column<int>(type: "integer", nullable: true),
                households = table.Column<int>(type: "integer", nullable: true),
                housing_units = table.Column<int>(type: "integer", nullable: true),
                owner_occupied_pct = table.Column<double>(type: "double precision", nullable: true),
                bachelors_or_higher_pct = table.Column<double>(type: "double precision", nullable: true),
                poverty_pct = table.Column<double>(type: "double precision", nullable: true),
                unemployment_pct = table.Column<double>(type: "double precision", nullable: true),
                population_moe = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_county_profile", x => x.county_profile_id);
            });

        migrationBuilder.CreateTable(
            name: "dataset_version",
            columns: table => new
            {
                dataset_version_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                dataset = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                version_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                source_vintages = table.Column<string>(type: "text", nullable: true, collation: "ci_collation"),
                row_count = table.Column<int>(type: "integer", nullable: false),
                loaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_dataset_version", x => x.dataset_version_id);
            });

        migrationBuilder.CreateTable(
            name: "place_profile",
            columns: table => new
            {
                place_profile_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                place_geoid = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, collation: "ci_collation"),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                survey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, collation: "ci_collation"),
                median_age = table.Column<double>(type: "double precision", nullable: true),
                median_household_income = table.Column<int>(type: "integer", nullable: true),
                median_household_income_moe = table.Column<int>(type: "integer", nullable: true),
                per_capita_income = table.Column<int>(type: "integer", nullable: true),
                median_home_value = table.Column<int>(type: "integer", nullable: true),
                median_gross_rent = table.Column<int>(type: "integer", nullable: true),
                households = table.Column<int>(type: "integer", nullable: true),
                housing_units = table.Column<int>(type: "integer", nullable: true),
                owner_occupied_pct = table.Column<double>(type: "double precision", nullable: true),
                bachelors_or_higher_pct = table.Column<double>(type: "double precision", nullable: true),
                poverty_pct = table.Column<double>(type: "double precision", nullable: true),
                unemployment_pct = table.Column<double>(type: "double precision", nullable: true),
                population_moe = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_place_profile", x => x.place_profile_id);
            });

        migrationBuilder.CreateTable(
            name: "state_profile",
            columns: table => new
            {
                state_profile_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                state_abbr = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false, collation: "ci_collation"),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                survey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, collation: "ci_collation"),
                median_age = table.Column<double>(type: "double precision", nullable: true),
                median_household_income = table.Column<int>(type: "integer", nullable: true),
                median_household_income_moe = table.Column<int>(type: "integer", nullable: true),
                per_capita_income = table.Column<int>(type: "integer", nullable: true),
                median_home_value = table.Column<int>(type: "integer", nullable: true),
                median_gross_rent = table.Column<int>(type: "integer", nullable: true),
                households = table.Column<int>(type: "integer", nullable: true),
                housing_units = table.Column<int>(type: "integer", nullable: true),
                owner_occupied_pct = table.Column<double>(type: "double precision", nullable: true),
                bachelors_or_higher_pct = table.Column<double>(type: "double precision", nullable: true),
                poverty_pct = table.Column<double>(type: "double precision", nullable: true),
                unemployment_pct = table.Column<double>(type: "double precision", nullable: true),
                population_moe = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_state_profile", x => x.state_profile_id);
            });

        migrationBuilder.CreateTable(
            name: "zcta_boundary",
            columns: table => new
            {
                zcta_boundary_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                zcta = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, collation: "ci_collation"),
                geom = table.Column<MultiPolygon>(type: "geometry (MultiPolygon, 4326)", nullable: false),
                geom_simplified = table.Column<MultiPolygon>(type: "geometry (MultiPolygon, 4326)", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_zcta_boundary", x => x.zcta_boundary_id);
            });

        migrationBuilder.CreateTable(
            name: "zcta_profile",
            columns: table => new
            {
                zcta_profile_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                zcta = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, collation: "ci_collation"),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                survey = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, collation: "ci_collation"),
                median_age = table.Column<double>(type: "double precision", nullable: true),
                median_household_income = table.Column<int>(type: "integer", nullable: true),
                median_household_income_moe = table.Column<int>(type: "integer", nullable: true),
                per_capita_income = table.Column<int>(type: "integer", nullable: true),
                median_home_value = table.Column<int>(type: "integer", nullable: true),
                median_gross_rent = table.Column<int>(type: "integer", nullable: true),
                households = table.Column<int>(type: "integer", nullable: true),
                housing_units = table.Column<int>(type: "integer", nullable: true),
                owner_occupied_pct = table.Column<double>(type: "double precision", nullable: true),
                bachelors_or_higher_pct = table.Column<double>(type: "double precision", nullable: true),
                poverty_pct = table.Column<double>(type: "double precision", nullable: true),
                unemployment_pct = table.Column<double>(type: "double precision", nullable: true),
                population_moe = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_zcta_profile", x => x.zcta_profile_id);
            });

        migrationBuilder.CreateTable(
            name: "zip_congressional_district",
            columns: table => new
            {
                zip_congressional_district_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                zip = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, collation: "ci_collation"),
                district = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, collation: "ci_collation"),
                congress = table.Column<int>(type: "integer", nullable: false),
                res_ratio = table.Column<double>(type: "double precision", nullable: false),
                tot_ratio = table.Column<double>(type: "double precision", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_zip_congressional_district", x => x.zip_congressional_district_id);
            });

        migrationBuilder.CreateTable(
            name: "zip_county",
            columns: table => new
            {
                zip_county_id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                zip = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, collation: "ci_collation"),
                county_fips = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false, collation: "ci_collation"),
                res_ratio = table.Column<double>(type: "double precision", nullable: false),
                bus_ratio = table.Column<double>(type: "double precision", nullable: false),
                oth_ratio = table.Column<double>(type: "double precision", nullable: false),
                tot_ratio = table.Column<double>(type: "double precision", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                created_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                modified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                modified_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_zip_county", x => x.zip_county_id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_zip_cbsa_code",
            table: "zip",
            column: "cbsa_code");

        migrationBuilder.CreateIndex(
            name: "ix_zip_county_fips",
            table: "zip",
            column: "county_fips");

        migrationBuilder.CreateIndex(
            name: "ix_zip_geom",
            table: "zip",
            column: "geom")
            .Annotation("Npgsql:IndexMethod", "gist");

        migrationBuilder.CreateIndex(
            name: "ix_zip_name",
            table: "zip",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_zip_parent_zcta",
            table: "zip",
            column: "parent_zcta");

        migrationBuilder.CreateIndex(
            name: "ix_zip_zcta",
            table: "zip",
            column: "zcta");

        migrationBuilder.CreateIndex(
            name: "ix_state_abbr",
            table: "state",
            column: "abbr",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_city_county_fips",
            table: "city",
            column: "county_fips");

        migrationBuilder.CreateIndex(
            name: "ix_city_name_state",
            table: "city",
            columns: new[] { "name", "state" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_cbsa_code",
            table: "cbsa",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_county_cbsa_code",
            table: "county",
            column: "cbsa_code");

        migrationBuilder.CreateIndex(
            name: "ix_county_fips",
            table: "county",
            column: "fips",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_county_state",
            table: "county",
            column: "state");

        migrationBuilder.CreateIndex(
            name: "ix_county_hazard_county_fips_hazard",
            table: "county_hazard",
            columns: new[] { "county_fips", "hazard" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_county_profile_county_fips",
            table: "county_profile",
            column: "county_fips",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_dataset_version_dataset",
            table: "dataset_version",
            column: "dataset",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_place_profile_place_geoid",
            table: "place_profile",
            column: "place_geoid",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_state_profile_state_abbr",
            table: "state_profile",
            column: "state_abbr",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_zcta_boundary_geom",
            table: "zcta_boundary",
            column: "geom")
            .Annotation("Npgsql:IndexMethod", "gist");

        migrationBuilder.CreateIndex(
            name: "ix_zcta_boundary_zcta",
            table: "zcta_boundary",
            column: "zcta",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_zcta_profile_zcta",
            table: "zcta_profile",
            column: "zcta",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_zip_congressional_district_district",
            table: "zip_congressional_district",
            column: "district");

        migrationBuilder.CreateIndex(
            name: "ix_zip_congressional_district_zip_district_congress",
            table: "zip_congressional_district",
            columns: new[] { "zip", "district", "congress" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_zip_county_county_fips",
            table: "zip_county",
            column: "county_fips");

        migrationBuilder.CreateIndex(
            name: "ix_zip_county_zip_county_fips",
            table: "zip_county",
            columns: new[] { "zip", "county_fips" },
            unique: true);
    }
}
