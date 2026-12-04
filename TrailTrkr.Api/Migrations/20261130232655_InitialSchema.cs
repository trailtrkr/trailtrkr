using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TrailTrkr.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.CheckConstraint("ck_asp_net_users_created_at_finite", "isfinite(\"CreatedAt\")");
                    table.CheckConstraint("ck_asp_net_users_display_name_not_blank", "length(btrim(\"DisplayName\")) > 0");
                    table.CheckConstraint("ck_asp_net_users_email_not_blank", "length(btrim(\"Email\")) > 0");
                    table.CheckConstraint("ck_asp_net_users_normalized_email_not_blank", "length(btrim(\"NormalizedEmail\")) > 0");
                    table.CheckConstraint("ck_asp_net_users_normalized_username_not_blank", "length(btrim(\"NormalizedUserName\")) > 0");
                    table.CheckConstraint("ck_asp_net_users_username_not_blank", "length(btrim(\"UserName\")) > 0");
                });

            migrationBuilder.CreateTable(
                name: "condition_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_condition_types", x => x.id);
                    table.CheckConstraint("ck_condition_types_code_format", "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");
                    table.CheckConstraint("ck_condition_types_code_not_blank", "length(btrim(code)) > 0");
                    table.CheckConstraint("ck_condition_types_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_condition_types_name_not_blank", "length(btrim(name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "report_statuses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_report_statuses", x => x.id);
                    table.CheckConstraint("ck_report_statuses_code_format", "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");
                    table.CheckConstraint("ck_report_statuses_code_not_blank", "length(btrim(code)) > 0");
                    table.CheckConstraint("ck_report_statuses_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_report_statuses_name_not_blank", "length(btrim(name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "report_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_report_types", x => x.id);
                    table.CheckConstraint("ck_report_types_code_format", "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");
                    table.CheckConstraint("ck_report_types_code_not_blank", "length(btrim(code)) > 0");
                    table.CheckConstraint("ck_report_types_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_report_types_name_not_blank", "length(btrim(name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "safety_factors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    default_weight = table.Column<decimal>(type: "numeric(12,6)", precision: 12, scale: 6, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_safety_factors", x => x.id);
                    table.CheckConstraint("ck_safety_factors_code_format", "code COLLATE \"C\" ~ '^[A-Z][A-Z0-9_]*$'");
                    table.CheckConstraint("ck_safety_factors_code_not_blank", "length(btrim(code)) > 0");
                    table.CheckConstraint("ck_safety_factors_default_weight_valid", "default_weight <> 'NaN'::numeric AND default_weight BETWEEN 0 AND 1");
                    table.CheckConstraint("ck_safety_factors_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_safety_factors_name_not_blank", "length(btrim(name)) > 0");
                    table.CheckConstraint("ck_safety_factors_timestamp_order", "updated_at >= created_at");
                    table.CheckConstraint("ck_safety_factors_timestamps_finite", "isfinite(created_at) AND isfinite(updated_at)");
                });

            migrationBuilder.CreateTable(
                name: "species",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    scientific_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    common_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    taxonomic_group = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_species", x => x.id);
                    table.CheckConstraint("ck_species_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_species_scientific_name_not_blank", "length(btrim(scientific_name)) > 0");
                    table.CheckConstraint("ck_species_timestamp_order", "updated_at >= created_at");
                    table.CheckConstraint("ck_species_timestamps_finite", "isfinite(created_at) AND isfinite(updated_at)");
                });

            migrationBuilder.CreateTable(
                name: "trail_sources",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    website_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trail_sources", x => x.id);
                    table.CheckConstraint("ck_trail_sources_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_trail_sources_name_not_blank", "length(btrim(name)) > 0");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "trails",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trail_source_id = table.Column<Guid>(type: "uuid", nullable: true),
                    external_trail_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    length_miles = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: true),
                    difficulty = table.Column<int>(type: "integer", nullable: false),
                    trailhead = table.Column<Point>(type: "geometry(Point,4326)", nullable: false),
                    path = table.Column<LineString>(type: "geometry(LineString,4326)", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trails", x => x.id);
                    table.CheckConstraint("ck_trails_difficulty_valid", "difficulty IN (0, 1, 2, 3)");
                    table.CheckConstraint("ck_trails_external_source_consistency", "(trail_source_id IS NULL AND external_trail_id IS NULL) OR (trail_source_id IS NOT NULL AND external_trail_id IS NOT NULL AND length(btrim(external_trail_id)) > 0)");
                    table.CheckConstraint("ck_trails_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_trails_length_miles_positive", "length_miles IS NULL OR (length_miles > 0 AND length_miles <> 'NaN'::numeric)");
                    table.CheckConstraint("ck_trails_name_not_blank", "length(btrim(name)) > 0");
                    table.CheckConstraint("ck_trails_path_valid", "path IS NULL OR (NOT ST_IsEmpty(path) AND ST_IsValid(path) AND ST_NPoints(path) >= 2 AND ST_XMin(Box3D(path)) >= -180 AND ST_XMax(Box3D(path)) <= 180 AND ST_YMin(Box3D(path)) >= -90 AND ST_YMax(Box3D(path)) <= 90)");
                    table.CheckConstraint("ck_trails_timestamp_order", "updated_at >= created_at");
                    table.CheckConstraint("ck_trails_timestamps_finite", "isfinite(created_at) AND isfinite(updated_at)");
                    table.CheckConstraint("ck_trails_trailhead_valid", "NOT ST_IsEmpty(trailhead) AND ST_X(trailhead) BETWEEN -180 AND 180 AND ST_Y(trailhead) BETWEEN -90 AND 90");
                    table.ForeignKey(
                        name: "fk_trails_trail_sources_trail_source_id",
                        column: x => x.trail_source_id,
                        principalTable: "trail_sources",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "official_trail_notices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trail_id = table.Column<Guid>(type: "uuid", nullable: false),
                    published_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    notice_type = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    effective_from = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    effective_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    published_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    withdrawn_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_official_trail_notices", x => x.id);
                    table.CheckConstraint("ck_official_trail_notices_description_not_blank", "length(btrim(description)) > 0");
                    table.CheckConstraint("ck_official_trail_notices_effective_interval", "effective_until IS NULL OR effective_until > effective_from");
                    table.CheckConstraint("ck_official_trail_notices_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_official_trail_notices_notice_type_valid", "notice_type IN (0, 1, 2, 3, 4)");
                    table.CheckConstraint("ck_official_trail_notices_timestamp_order", "updated_at >= published_at");
                    table.CheckConstraint("ck_official_trail_notices_timestamps_finite", "isfinite(effective_from) AND (effective_until IS NULL OR isfinite(effective_until)) AND isfinite(published_at) AND isfinite(updated_at) AND (withdrawn_at IS NULL OR isfinite(withdrawn_at))");
                    table.CheckConstraint("ck_official_trail_notices_title_not_blank", "length(btrim(title)) > 0");
                    table.CheckConstraint("ck_official_trail_notices_withdrawal_order", "withdrawn_at IS NULL OR (withdrawn_at >= published_at AND withdrawn_at <= updated_at)");
                    table.ForeignKey(
                        name: "fk_official_trail_notices_asp_net_users_published_by_id",
                        column: x => x.published_by_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_official_trail_notices_trails_trail_id",
                        column: x => x.trail_id,
                        principalTable: "trails",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    submitted_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_status_id = table.Column<Guid>(type: "uuid", nullable: false),
                    trail_id = table.Column<Guid>(type: "uuid", nullable: true),
                    location = table.Column<Point>(type: "geometry(Point,4326)", nullable: false),
                    submitted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    visibility = table.Column<int>(type: "integer", nullable: false),
                    is_anonymous = table.Column<bool>(type: "boolean", nullable: false),
                    submission_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reports", x => x.id);
                    table.CheckConstraint("ck_reports_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_reports_location_valid", "NOT ST_IsEmpty(location) AND ST_X(location) BETWEEN -180 AND 180 AND ST_Y(location) BETWEEN -90 AND 90");
                    table.CheckConstraint("ck_reports_submission_request_id_not_empty", "submission_request_id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_reports_timestamp_order", "updated_at >= submitted_at");
                    table.CheckConstraint("ck_reports_timestamps_finite", "isfinite(submitted_at) AND isfinite(updated_at)");
                    table.CheckConstraint("ck_reports_visibility_valid", "visibility IN (0, 1)");
                    table.ForeignKey(
                        name: "fk_reports_asp_net_users_submitted_by_id",
                        column: x => x.submitted_by_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reports_report_statuses_report_status_id",
                        column: x => x.report_status_id,
                        principalTable: "report_statuses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reports_report_types_report_type_id",
                        column: x => x.report_type_id,
                        principalTable: "report_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reports_trails_trail_id",
                        column: x => x.trail_id,
                        principalTable: "trails",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "trail_safety_assessments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trail_id = table.Column<Guid>(type: "uuid", nullable: false),
                    score = table.Column<decimal>(type: "numeric(12,6)", precision: 12, scale: 6, nullable: false),
                    algorithm_version = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    assessed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trail_safety_assessments", x => x.id);
                    table.CheckConstraint("ck_trail_safety_assessments_algorithm_version_not_blank", "length(btrim(algorithm_version)) > 0");
                    table.CheckConstraint("ck_trail_safety_assessments_assessed_at_finite", "isfinite(assessed_at)");
                    table.CheckConstraint("ck_trail_safety_assessments_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_trail_safety_assessments_score_valid", "score <> 'NaN'::numeric AND score BETWEEN 0 AND 1");
                    table.ForeignKey(
                        name: "fk_trail_safety_assessments_trails_trail_id",
                        column: x => x.trail_id,
                        principalTable: "trails",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "report_reviews",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reviewer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_status_id = table.Column<Guid>(type: "uuid", nullable: false),
                    new_status_id = table.Column<Guid>(type: "uuid", nullable: false),
                    review_sequence = table.Column<int>(type: "integer", nullable: false),
                    comments = table.Column<string>(type: "text", nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_report_reviews", x => x.id);
                    table.CheckConstraint("ck_report_reviews_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_report_reviews_reviewed_at_finite", "isfinite(reviewed_at)");
                    table.CheckConstraint("ck_report_reviews_sequence_positive", "review_sequence > 0");
                    table.ForeignKey(
                        name: "fk_report_reviews_asp_net_users_reviewer_id",
                        column: x => x.reviewer_id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_report_reviews_report_statuses_new_status_id",
                        column: x => x.new_status_id,
                        principalTable: "report_statuses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_report_reviews_report_statuses_previous_status_id",
                        column: x => x.previous_status_id,
                        principalTable: "report_statuses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_report_reviews_reports_report_id",
                        column: x => x.report_id,
                        principalTable: "reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "trail_condition_reports",
                columns: table => new
                {
                    report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    condition_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    observed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trail_condition_reports", x => x.report_id);
                    table.CheckConstraint("ck_trail_condition_reports_description_not_blank", "length(btrim(description)) > 0");
                    table.CheckConstraint("ck_trail_condition_reports_observed_at_finite", "observed_at IS NULL OR isfinite(observed_at)");
                    table.ForeignKey(
                        name: "fk_trail_condition_reports_condition_types_condition_type_id",
                        column: x => x.condition_type_id,
                        principalTable: "condition_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_trail_condition_reports_reports_report_id",
                        column: x => x.report_id,
                        principalTable: "reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "wildlife_observations",
                columns: table => new
                {
                    report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    species_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tentative_species_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    count = table.Column<int>(type: "integer", nullable: true),
                    observed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    is_sensitive = table.Column<bool>(type: "boolean", nullable: false),
                    is_invasive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wildlife_observations", x => x.report_id);
                    table.CheckConstraint("ck_wildlife_observations_count_positive", "count IS NULL OR count > 0");
                    table.CheckConstraint("ck_wildlife_observations_observed_at_finite", "isfinite(observed_at)");
                    table.ForeignKey(
                        name: "fk_wildlife_observations_reports_report_id",
                        column: x => x.report_id,
                        principalTable: "reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_wildlife_observations_species_species_id",
                        column: x => x.species_id,
                        principalTable: "species",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "trail_safety_assessment_factors",
                columns: table => new
                {
                    assessment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    safety_factor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    factor_value = table.Column<decimal>(type: "numeric(12,6)", precision: 12, scale: 6, nullable: false),
                    weight_used = table.Column<decimal>(type: "numeric(12,6)", precision: 12, scale: 6, nullable: false),
                    contribution = table.Column<decimal>(type: "numeric(12,6)", precision: 12, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trail_safety_assessment_factors", x => new { x.assessment_id, x.safety_factor_id });
                    table.CheckConstraint("ck_trail_safety_assessment_factors_contribution_valid", "contribution <> 'NaN'::numeric AND contribution BETWEEN 0 AND 1");
                    table.CheckConstraint("ck_trail_safety_assessment_factors_factor_value_valid", "factor_value <> 'NaN'::numeric AND factor_value BETWEEN 0 AND 1");
                    table.CheckConstraint("ck_trail_safety_assessment_factors_weight_used_valid", "weight_used <> 'NaN'::numeric AND weight_used BETWEEN 0 AND 1");
                    table.ForeignKey(
                        name: "fk_trail_safety_assessment_factors_assessments_assessment_id",
                        column: x => x.assessment_id,
                        principalTable: "trail_safety_assessments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_trail_safety_assessment_factors_safety_factors_factor_id",
                        column: x => x.safety_factor_id,
                        principalTable: "safety_factors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "observation_media",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    observation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    object_key = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    content_type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_observation_media", x => x.id);
                    table.CheckConstraint("ck_observation_media_content_type_not_blank", "length(btrim(content_type)) > 0");
                    table.CheckConstraint("ck_observation_media_file_size_positive", "file_size_bytes > 0");
                    table.CheckConstraint("ck_observation_media_id_not_empty", "id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_observation_media_object_key_byte_length", "octet_length(object_key) <= 1024");
                    table.CheckConstraint("ck_observation_media_object_key_not_blank", "length(btrim(object_key)) > 0");
                    table.CheckConstraint("ck_observation_media_uploaded_at_finite", "isfinite(uploaded_at)");
                    table.ForeignKey(
                        name: "fk_observation_media_wildlife_observations_observation_id",
                        column: x => x.observation_id,
                        principalTable: "wildlife_observations",
                        principalColumn: "report_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_condition_types_code",
                table: "condition_types",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_observation_media_observation_id",
                table: "observation_media",
                column: "observation_id");

            migrationBuilder.CreateIndex(
                name: "ux_observation_media_object_key",
                table: "observation_media",
                column: "object_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_official_trail_notices_published_by_id",
                table: "official_trail_notices",
                column: "published_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_official_trail_notices_trail_effective_from",
                table: "official_trail_notices",
                columns: new[] { "trail_id", "effective_from" });

            migrationBuilder.CreateIndex(
                name: "ix_report_reviews_new_status_id",
                table: "report_reviews",
                column: "new_status_id");

            migrationBuilder.CreateIndex(
                name: "ix_report_reviews_previous_status_id",
                table: "report_reviews",
                column: "previous_status_id");

            migrationBuilder.CreateIndex(
                name: "ix_report_reviews_report_reviewed_at",
                table: "report_reviews",
                columns: new[] { "report_id", "reviewed_at" });

            migrationBuilder.CreateIndex(
                name: "ix_report_reviews_reviewer_reviewed_at",
                table: "report_reviews",
                columns: new[] { "reviewer_id", "reviewed_at" });

            migrationBuilder.CreateIndex(
                name: "ux_report_reviews_report_sequence",
                table: "report_reviews",
                columns: new[] { "report_id", "review_sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_report_statuses_code",
                table: "report_statuses",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_report_types_code",
                table: "report_types",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reports_location_gist",
                table: "reports",
                column: "location")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "ix_reports_report_type_id",
                table: "reports",
                column: "report_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_reports_status_submitted_at",
                table: "reports",
                columns: new[] { "report_status_id", "submitted_at" });

            migrationBuilder.CreateIndex(
                name: "ix_reports_submitter_submitted_at",
                table: "reports",
                columns: new[] { "submitted_by_id", "submitted_at" });

            migrationBuilder.CreateIndex(
                name: "ix_reports_trail_submitted_at",
                table: "reports",
                columns: new[] { "trail_id", "submitted_at" });

            migrationBuilder.CreateIndex(
                name: "ux_reports_submitter_request",
                table: "reports",
                columns: new[] { "submitted_by_id", "submission_request_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_safety_factors_code",
                table: "safety_factors",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_species_scientific_name",
                table: "species",
                column: "scientific_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trail_condition_reports_condition_type_id",
                table: "trail_condition_reports",
                column: "condition_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_trail_condition_reports_observed_at",
                table: "trail_condition_reports",
                column: "observed_at");

            migrationBuilder.CreateIndex(
                name: "ix_trail_safety_assessment_factors_safety_factor_id",
                table: "trail_safety_assessment_factors",
                column: "safety_factor_id");

            migrationBuilder.CreateIndex(
                name: "ix_trail_safety_assessments_trail_assessed_at",
                table: "trail_safety_assessments",
                columns: new[] { "trail_id", "assessed_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ux_trail_sources_name",
                table: "trail_sources",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trails_name",
                table: "trails",
                column: "name");

            migrationBuilder.CreateIndex(
                name: "ix_trails_path_gist",
                table: "trails",
                column: "path")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "ix_trails_trail_source_id",
                table: "trails",
                column: "trail_source_id");

            migrationBuilder.CreateIndex(
                name: "ix_trails_trailhead_gist",
                table: "trails",
                column: "trailhead")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "ux_trails_source_external_id",
                table: "trails",
                columns: new[] { "trail_source_id", "external_trail_id" },
                unique: true,
                filter: "trail_source_id IS NOT NULL AND external_trail_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_wildlife_observations_observed_at",
                table: "wildlife_observations",
                column: "observed_at");

            migrationBuilder.CreateIndex(
                name: "ix_wildlife_observations_species_observed_at",
                table: "wildlife_observations",
                columns: new[] { "species_id", "observed_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "observation_media");

            migrationBuilder.DropTable(
                name: "official_trail_notices");

            migrationBuilder.DropTable(
                name: "report_reviews");

            migrationBuilder.DropTable(
                name: "trail_condition_reports");

            migrationBuilder.DropTable(
                name: "trail_safety_assessment_factors");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "wildlife_observations");

            migrationBuilder.DropTable(
                name: "condition_types");

            migrationBuilder.DropTable(
                name: "trail_safety_assessments");

            migrationBuilder.DropTable(
                name: "safety_factors");

            migrationBuilder.DropTable(
                name: "reports");

            migrationBuilder.DropTable(
                name: "species");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "report_statuses");

            migrationBuilder.DropTable(
                name: "report_types");

            migrationBuilder.DropTable(
                name: "trails");

            migrationBuilder.DropTable(
                name: "trail_sources");
        }
    }
}
