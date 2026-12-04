CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                                                       "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
    );

START TRANSACTION;
CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE "AspNetRoles" (
                               "Id" uuid NOT NULL,
                               "Name" character varying(256),
                               "NormalizedName" character varying(256),
                               "ConcurrencyStamp" text,
                               CONSTRAINT "PK_AspNetRoles" PRIMARY KEY ("Id")
);

CREATE TABLE "AspNetUsers" (
                               "Id" uuid NOT NULL,
                               "DisplayName" character varying(100) NOT NULL,
                               "CreatedAt" timestamp with time zone NOT NULL,
                               "UserName" character varying(256) NOT NULL,
                               "NormalizedUserName" character varying(256) NOT NULL,
                               "Email" character varying(256) NOT NULL,
                               "NormalizedEmail" character varying(256) NOT NULL,
                               "EmailConfirmed" boolean NOT NULL,
                               "PasswordHash" text,
                               "SecurityStamp" text,
                               "ConcurrencyStamp" text,
                               "PhoneNumber" text,
                               "PhoneNumberConfirmed" boolean NOT NULL,
                               "TwoFactorEnabled" boolean NOT NULL,
                               "LockoutEnd" timestamp with time zone,
                               "LockoutEnabled" boolean NOT NULL,
                               "AccessFailedCount" integer NOT NULL,
                               CONSTRAINT "PK_AspNetUsers" PRIMARY KEY ("Id"),
                               CONSTRAINT ck_asp_net_users_created_at_finite CHECK (isfinite("CreatedAt")),
                               CONSTRAINT ck_asp_net_users_display_name_not_blank CHECK (length(btrim("DisplayName")) > 0),
                               CONSTRAINT ck_asp_net_users_email_not_blank CHECK (length(btrim("Email")) > 0),
                               CONSTRAINT ck_asp_net_users_normalized_email_not_blank CHECK (length(btrim("NormalizedEmail")) > 0),
                               CONSTRAINT ck_asp_net_users_normalized_username_not_blank CHECK (length(btrim("NormalizedUserName")) > 0),
                               CONSTRAINT ck_asp_net_users_username_not_blank CHECK (length(btrim("UserName")) > 0)
);

CREATE TABLE condition_types (
                                 id uuid NOT NULL,
                                 code character varying(50) NOT NULL,
                                 name character varying(100) NOT NULL,
                                 description text,
                                 CONSTRAINT pk_condition_types PRIMARY KEY (id),
                                 CONSTRAINT ck_condition_types_code_format CHECK (code COLLATE "C" ~ '^[A-Z][A-Z0-9_]*$'),
    CONSTRAINT ck_condition_types_code_not_blank CHECK (length(btrim(code)) > 0),
    CONSTRAINT ck_condition_types_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_condition_types_name_not_blank CHECK (length(btrim(name)) > 0)
);

CREATE TABLE report_statuses (
                                 id uuid NOT NULL,
                                 code character varying(50) NOT NULL,
                                 name character varying(100) NOT NULL,
                                 description text,
                                 CONSTRAINT pk_report_statuses PRIMARY KEY (id),
                                 CONSTRAINT ck_report_statuses_code_format CHECK (code COLLATE "C" ~ '^[A-Z][A-Z0-9_]*$'),
    CONSTRAINT ck_report_statuses_code_not_blank CHECK (length(btrim(code)) > 0),
    CONSTRAINT ck_report_statuses_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_report_statuses_name_not_blank CHECK (length(btrim(name)) > 0)
);

CREATE TABLE report_types (
                              id uuid NOT NULL,
                              code character varying(50) NOT NULL,
                              name character varying(100) NOT NULL,
                              description text,
                              CONSTRAINT pk_report_types PRIMARY KEY (id),
                              CONSTRAINT ck_report_types_code_format CHECK (code COLLATE "C" ~ '^[A-Z][A-Z0-9_]*$'),
    CONSTRAINT ck_report_types_code_not_blank CHECK (length(btrim(code)) > 0),
    CONSTRAINT ck_report_types_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_report_types_name_not_blank CHECK (length(btrim(name)) > 0)
);

CREATE TABLE safety_factors (
                                id uuid NOT NULL,
                                code character varying(50) NOT NULL,
                                name character varying(100) NOT NULL,
                                description text,
                                default_weight numeric(12,6) NOT NULL,
                                is_enabled boolean NOT NULL,
                                created_at timestamp with time zone NOT NULL,
                                updated_at timestamp with time zone NOT NULL,
                                CONSTRAINT pk_safety_factors PRIMARY KEY (id),
                                CONSTRAINT ck_safety_factors_code_format CHECK (code COLLATE "C" ~ '^[A-Z][A-Z0-9_]*$'),
    CONSTRAINT ck_safety_factors_code_not_blank CHECK (length(btrim(code)) > 0),
    CONSTRAINT ck_safety_factors_default_weight_valid CHECK (default_weight <> 'NaN'::numeric AND default_weight BETWEEN 0 AND 1),
    CONSTRAINT ck_safety_factors_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_safety_factors_name_not_blank CHECK (length(btrim(name)) > 0),
    CONSTRAINT ck_safety_factors_timestamp_order CHECK (updated_at >= created_at),
    CONSTRAINT ck_safety_factors_timestamps_finite CHECK (isfinite(created_at) AND isfinite(updated_at))
);

CREATE TABLE species (
                         id uuid NOT NULL,
                         scientific_name character varying(255) NOT NULL,
                         common_name character varying(255),
                         taxonomic_group character varying(100),
                         description text,
                         created_at timestamp with time zone NOT NULL,
                         updated_at timestamp with time zone NOT NULL,
                         CONSTRAINT pk_species PRIMARY KEY (id),
                         CONSTRAINT ck_species_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_species_scientific_name_not_blank CHECK (length(btrim(scientific_name)) > 0),
    CONSTRAINT ck_species_timestamp_order CHECK (updated_at >= created_at),
    CONSTRAINT ck_species_timestamps_finite CHECK (isfinite(created_at) AND isfinite(updated_at))
);

CREATE TABLE trail_sources (
                               id uuid NOT NULL,
                               name character varying(150) NOT NULL,
                               website_url character varying(2048),
                               CONSTRAINT pk_trail_sources PRIMARY KEY (id),
                               CONSTRAINT ck_trail_sources_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_trail_sources_name_not_blank CHECK (length(btrim(name)) > 0)
);

CREATE TABLE "AspNetRoleClaims" (
                                    "Id" integer GENERATED BY DEFAULT AS IDENTITY,
                                    "RoleId" uuid NOT NULL,
                                    "ClaimType" text,
                                    "ClaimValue" text,
                                    CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY ("Id"),
                                    CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserClaims" (
                                    "Id" integer GENERATED BY DEFAULT AS IDENTITY,
                                    "UserId" uuid NOT NULL,
                                    "ClaimType" text,
                                    "ClaimValue" text,
                                    CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY ("Id"),
                                    CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserLogins" (
                                    "LoginProvider" text NOT NULL,
                                    "ProviderKey" text NOT NULL,
                                    "ProviderDisplayName" text,
                                    "UserId" uuid NOT NULL,
                                    CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
                                    CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserRoles" (
                                   "UserId" uuid NOT NULL,
                                   "RoleId" uuid NOT NULL,
                                   CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId"),
                                   CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
                                   CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserTokens" (
                                    "UserId" uuid NOT NULL,
                                    "LoginProvider" text NOT NULL,
                                    "Name" text NOT NULL,
                                    "Value" text,
                                    CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
                                    CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE trails (
                        id uuid NOT NULL,
                        trail_source_id uuid,
                        external_trail_id character varying(255),
                        name character varying(200) NOT NULL,
                        description text,
                        length_miles numeric(10,3),
                        difficulty integer NOT NULL,
                        trailhead geometry(Point,4326) NOT NULL,
                        path geometry(LineString,4326),
                        created_at timestamp with time zone NOT NULL,
                        updated_at timestamp with time zone NOT NULL,
                        CONSTRAINT pk_trails PRIMARY KEY (id),
                        CONSTRAINT ck_trails_difficulty_valid CHECK (difficulty IN (0, 1, 2, 3)),
                        CONSTRAINT ck_trails_external_source_consistency CHECK ((trail_source_id IS NULL AND external_trail_id IS NULL) OR (trail_source_id IS NOT NULL AND external_trail_id IS NOT NULL AND length(btrim(external_trail_id)) > 0)),
                        CONSTRAINT ck_trails_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_trails_length_miles_positive CHECK (length_miles IS NULL OR (length_miles > 0 AND length_miles <> 'NaN'::numeric)),
    CONSTRAINT ck_trails_name_not_blank CHECK (length(btrim(name)) > 0),
    CONSTRAINT ck_trails_path_valid CHECK (path IS NULL OR (NOT ST_IsEmpty(path) AND ST_IsValid(path) AND ST_NPoints(path) >= 2 AND ST_XMin(Box3D(path)) >= -180 AND ST_XMax(Box3D(path)) <= 180 AND ST_YMin(Box3D(path)) >= -90 AND ST_YMax(Box3D(path)) <= 90)),
    CONSTRAINT ck_trails_timestamp_order CHECK (updated_at >= created_at),
    CONSTRAINT ck_trails_timestamps_finite CHECK (isfinite(created_at) AND isfinite(updated_at)),
    CONSTRAINT ck_trails_trailhead_valid CHECK (NOT ST_IsEmpty(trailhead) AND ST_X(trailhead) BETWEEN -180 AND 180 AND ST_Y(trailhead) BETWEEN -90 AND 90),
    CONSTRAINT fk_trails_trail_sources_trail_source_id FOREIGN KEY (trail_source_id) REFERENCES trail_sources (id)
);

CREATE TABLE official_trail_notices (
                                        id uuid NOT NULL,
                                        trail_id uuid NOT NULL,
                                        published_by_id uuid NOT NULL,
                                        notice_type integer NOT NULL,
                                        title character varying(200) NOT NULL,
                                        description text NOT NULL,
                                        effective_from timestamp with time zone NOT NULL,
                                        effective_until timestamp with time zone,
                                        published_at timestamp with time zone NOT NULL,
                                        updated_at timestamp with time zone NOT NULL,
                                        withdrawn_at timestamp with time zone,
                                        CONSTRAINT pk_official_trail_notices PRIMARY KEY (id),
                                        CONSTRAINT ck_official_trail_notices_description_not_blank CHECK (length(btrim(description)) > 0),
                                        CONSTRAINT ck_official_trail_notices_effective_interval CHECK (effective_until IS NULL OR effective_until > effective_from),
                                        CONSTRAINT ck_official_trail_notices_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_official_trail_notices_notice_type_valid CHECK (notice_type IN (0, 1, 2, 3, 4)),
    CONSTRAINT ck_official_trail_notices_timestamp_order CHECK (updated_at >= published_at),
    CONSTRAINT ck_official_trail_notices_timestamps_finite CHECK (isfinite(effective_from) AND (effective_until IS NULL OR isfinite(effective_until)) AND isfinite(published_at) AND isfinite(updated_at) AND (withdrawn_at IS NULL OR isfinite(withdrawn_at))),
    CONSTRAINT ck_official_trail_notices_title_not_blank CHECK (length(btrim(title)) > 0),
    CONSTRAINT ck_official_trail_notices_withdrawal_order CHECK (withdrawn_at IS NULL OR (withdrawn_at >= published_at AND withdrawn_at <= updated_at)),
    CONSTRAINT fk_official_trail_notices_asp_net_users_published_by_id FOREIGN KEY (published_by_id) REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT fk_official_trail_notices_trails_trail_id FOREIGN KEY (trail_id) REFERENCES trails (id) ON DELETE RESTRICT
);

CREATE TABLE reports (
                         id uuid NOT NULL,
                         submitted_by_id uuid NOT NULL,
                         report_type_id uuid NOT NULL,
                         report_status_id uuid NOT NULL,
                         trail_id uuid,
                         location geometry(Point,4326) NOT NULL,
                         submitted_at timestamp with time zone NOT NULL,
                         updated_at timestamp with time zone NOT NULL,
                         visibility integer NOT NULL,
                         is_anonymous boolean NOT NULL,
                         submission_request_id uuid NOT NULL,
                         CONSTRAINT pk_reports PRIMARY KEY (id),
                         CONSTRAINT ck_reports_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_reports_location_valid CHECK (NOT ST_IsEmpty(location) AND ST_X(location) BETWEEN -180 AND 180 AND ST_Y(location) BETWEEN -90 AND 90),
    CONSTRAINT ck_reports_submission_request_id_not_empty CHECK (submission_request_id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_reports_timestamp_order CHECK (updated_at >= submitted_at),
    CONSTRAINT ck_reports_timestamps_finite CHECK (isfinite(submitted_at) AND isfinite(updated_at)),
    CONSTRAINT ck_reports_visibility_valid CHECK (visibility IN (0, 1)),
    CONSTRAINT fk_reports_asp_net_users_submitted_by_id FOREIGN KEY (submitted_by_id) REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT fk_reports_report_statuses_report_status_id FOREIGN KEY (report_status_id) REFERENCES report_statuses (id) ON DELETE RESTRICT,
    CONSTRAINT fk_reports_report_types_report_type_id FOREIGN KEY (report_type_id) REFERENCES report_types (id) ON DELETE RESTRICT,
    CONSTRAINT fk_reports_trails_trail_id FOREIGN KEY (trail_id) REFERENCES trails (id)
);

CREATE TABLE trail_safety_assessments (
                                          id uuid NOT NULL,
                                          trail_id uuid NOT NULL,
                                          score numeric(12,6) NOT NULL,
                                          algorithm_version character varying(100) NOT NULL,
                                          assessed_at timestamp with time zone NOT NULL,
                                          CONSTRAINT pk_trail_safety_assessments PRIMARY KEY (id),
                                          CONSTRAINT ck_trail_safety_assessments_algorithm_version_not_blank CHECK (length(btrim(algorithm_version)) > 0),
                                          CONSTRAINT ck_trail_safety_assessments_assessed_at_finite CHECK (isfinite(assessed_at)),
                                          CONSTRAINT ck_trail_safety_assessments_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_trail_safety_assessments_score_valid CHECK (score <> 'NaN'::numeric AND score BETWEEN 0 AND 1),
    CONSTRAINT fk_trail_safety_assessments_trails_trail_id FOREIGN KEY (trail_id) REFERENCES trails (id) ON DELETE RESTRICT
);

CREATE TABLE report_reviews (
                                id uuid NOT NULL,
                                report_id uuid NOT NULL,
                                reviewer_id uuid NOT NULL,
                                previous_status_id uuid NOT NULL,
                                new_status_id uuid NOT NULL,
                                review_sequence integer NOT NULL,
                                comments text,
                                reviewed_at timestamp with time zone NOT NULL,
                                CONSTRAINT pk_report_reviews PRIMARY KEY (id),
                                CONSTRAINT ck_report_reviews_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_report_reviews_reviewed_at_finite CHECK (isfinite(reviewed_at)),
    CONSTRAINT ck_report_reviews_sequence_positive CHECK (review_sequence > 0),
    CONSTRAINT fk_report_reviews_asp_net_users_reviewer_id FOREIGN KEY (reviewer_id) REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT fk_report_reviews_report_statuses_new_status_id FOREIGN KEY (new_status_id) REFERENCES report_statuses (id) ON DELETE RESTRICT,
    CONSTRAINT fk_report_reviews_report_statuses_previous_status_id FOREIGN KEY (previous_status_id) REFERENCES report_statuses (id) ON DELETE RESTRICT,
    CONSTRAINT fk_report_reviews_reports_report_id FOREIGN KEY (report_id) REFERENCES reports (id) ON DELETE RESTRICT
);

CREATE TABLE trail_condition_reports (
                                         report_id uuid NOT NULL,
                                         condition_type_id uuid NOT NULL,
                                         description text NOT NULL,
                                         observed_at timestamp with time zone,
                                         CONSTRAINT pk_trail_condition_reports PRIMARY KEY (report_id),
                                         CONSTRAINT ck_trail_condition_reports_description_not_blank CHECK (length(btrim(description)) > 0),
                                         CONSTRAINT ck_trail_condition_reports_observed_at_finite CHECK (observed_at IS NULL OR isfinite(observed_at)),
                                         CONSTRAINT fk_trail_condition_reports_condition_types_condition_type_id FOREIGN KEY (condition_type_id) REFERENCES condition_types (id) ON DELETE RESTRICT,
                                         CONSTRAINT fk_trail_condition_reports_reports_report_id FOREIGN KEY (report_id) REFERENCES reports (id) ON DELETE CASCADE
);

CREATE TABLE wildlife_observations (
                                       report_id uuid NOT NULL,
                                       species_id uuid,
                                       tentative_species_name character varying(255),
                                       count integer,
                                       observed_at timestamp with time zone NOT NULL,
                                       notes text,
                                       is_sensitive boolean NOT NULL,
                                       is_invasive boolean NOT NULL,
                                       CONSTRAINT pk_wildlife_observations PRIMARY KEY (report_id),
                                       CONSTRAINT ck_wildlife_observations_count_positive CHECK (count IS NULL OR count > 0),
                                       CONSTRAINT ck_wildlife_observations_observed_at_finite CHECK (isfinite(observed_at)),
                                       CONSTRAINT fk_wildlife_observations_reports_report_id FOREIGN KEY (report_id) REFERENCES reports (id) ON DELETE CASCADE,
                                       CONSTRAINT fk_wildlife_observations_species_species_id FOREIGN KEY (species_id) REFERENCES species (id)
);

CREATE TABLE trail_safety_assessment_factors (
                                                 assessment_id uuid NOT NULL,
                                                 safety_factor_id uuid NOT NULL,
                                                 factor_value numeric(12,6) NOT NULL,
                                                 weight_used numeric(12,6) NOT NULL,
                                                 contribution numeric(12,6) NOT NULL,
                                                 CONSTRAINT pk_trail_safety_assessment_factors PRIMARY KEY (assessment_id, safety_factor_id),
                                                 CONSTRAINT ck_trail_safety_assessment_factors_contribution_valid CHECK (contribution <> 'NaN'::numeric AND contribution BETWEEN 0 AND 1),
    CONSTRAINT ck_trail_safety_assessment_factors_factor_value_valid CHECK (factor_value <> 'NaN'::numeric AND factor_value BETWEEN 0 AND 1),
    CONSTRAINT ck_trail_safety_assessment_factors_weight_used_valid CHECK (weight_used <> 'NaN'::numeric AND weight_used BETWEEN 0 AND 1),
    CONSTRAINT fk_trail_safety_assessment_factors_assessments_assessment_id FOREIGN KEY (assessment_id) REFERENCES trail_safety_assessments (id) ON DELETE CASCADE,
    CONSTRAINT fk_trail_safety_assessment_factors_safety_factors_factor_id FOREIGN KEY (safety_factor_id) REFERENCES safety_factors (id) ON DELETE RESTRICT
);

CREATE TABLE observation_media (
                                   id uuid NOT NULL,
                                   observation_id uuid NOT NULL,
                                   object_key character varying(1024) NOT NULL,
                                   original_file_name character varying(255),
                                   content_type character varying(255) NOT NULL,
                                   file_size_bytes bigint NOT NULL,
                                   uploaded_at timestamp with time zone NOT NULL,
                                   CONSTRAINT pk_observation_media PRIMARY KEY (id),
                                   CONSTRAINT ck_observation_media_content_type_not_blank CHECK (length(btrim(content_type)) > 0),
                                   CONSTRAINT ck_observation_media_file_size_positive CHECK (file_size_bytes > 0),
                                   CONSTRAINT ck_observation_media_id_not_empty CHECK (id <> '00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT ck_observation_media_object_key_byte_length CHECK (octet_length(object_key) <= 1024),
    CONSTRAINT ck_observation_media_object_key_not_blank CHECK (length(btrim(object_key)) > 0),
    CONSTRAINT ck_observation_media_uploaded_at_finite CHECK (isfinite(uploaded_at)),
    CONSTRAINT fk_observation_media_wildlife_observations_observation_id FOREIGN KEY (observation_id) REFERENCES wildlife_observations (report_id) ON DELETE CASCADE
);

CREATE INDEX "IX_AspNetRoleClaims_RoleId" ON "AspNetRoleClaims" ("RoleId");

CREATE UNIQUE INDEX "RoleNameIndex" ON "AspNetRoles" ("NormalizedName");

CREATE INDEX "IX_AspNetUserClaims_UserId" ON "AspNetUserClaims" ("UserId");

CREATE INDEX "IX_AspNetUserLogins_UserId" ON "AspNetUserLogins" ("UserId");

CREATE INDEX "IX_AspNetUserRoles_RoleId" ON "AspNetUserRoles" ("RoleId");

CREATE UNIQUE INDEX "EmailIndex" ON "AspNetUsers" ("NormalizedEmail");

CREATE UNIQUE INDEX "UserNameIndex" ON "AspNetUsers" ("NormalizedUserName");

CREATE UNIQUE INDEX ux_condition_types_code ON condition_types (code);

CREATE INDEX ix_observation_media_observation_id ON observation_media (observation_id);

CREATE UNIQUE INDEX ux_observation_media_object_key ON observation_media (object_key);

CREATE INDEX ix_official_trail_notices_published_by_id ON official_trail_notices (published_by_id);

CREATE INDEX ix_official_trail_notices_trail_effective_from ON official_trail_notices (trail_id, effective_from);

CREATE INDEX ix_report_reviews_new_status_id ON report_reviews (new_status_id);

CREATE INDEX ix_report_reviews_previous_status_id ON report_reviews (previous_status_id);

CREATE INDEX ix_report_reviews_report_reviewed_at ON report_reviews (report_id, reviewed_at);

CREATE INDEX ix_report_reviews_reviewer_reviewed_at ON report_reviews (reviewer_id, reviewed_at);

CREATE UNIQUE INDEX ux_report_reviews_report_sequence ON report_reviews (report_id, review_sequence);

CREATE UNIQUE INDEX ux_report_statuses_code ON report_statuses (code);

CREATE UNIQUE INDEX ux_report_types_code ON report_types (code);

CREATE INDEX ix_reports_location_gist ON reports USING gist (location);

CREATE INDEX ix_reports_report_type_id ON reports (report_type_id);

CREATE INDEX ix_reports_status_submitted_at ON reports (report_status_id, submitted_at);

CREATE INDEX ix_reports_submitter_submitted_at ON reports (submitted_by_id, submitted_at);

CREATE INDEX ix_reports_trail_submitted_at ON reports (trail_id, submitted_at);

CREATE UNIQUE INDEX ux_reports_submitter_request ON reports (submitted_by_id, submission_request_id);

CREATE UNIQUE INDEX ux_safety_factors_code ON safety_factors (code);

CREATE UNIQUE INDEX ux_species_scientific_name ON species (scientific_name);

CREATE INDEX ix_trail_condition_reports_condition_type_id ON trail_condition_reports (condition_type_id);

CREATE INDEX ix_trail_condition_reports_observed_at ON trail_condition_reports (observed_at);

CREATE INDEX ix_trail_safety_assessment_factors_safety_factor_id ON trail_safety_assessment_factors (safety_factor_id);

CREATE INDEX ix_trail_safety_assessments_trail_assessed_at ON trail_safety_assessments (trail_id, assessed_at, id);

CREATE UNIQUE INDEX ux_trail_sources_name ON trail_sources (name);

CREATE INDEX ix_trails_name ON trails (name);

CREATE INDEX ix_trails_path_gist ON trails USING gist (path);

CREATE INDEX ix_trails_trail_source_id ON trails (trail_source_id);

CREATE INDEX ix_trails_trailhead_gist ON trails USING gist (trailhead);

CREATE UNIQUE INDEX ux_trails_source_external_id ON trails (trail_source_id, external_trail_id) WHERE trail_source_id IS NOT NULL AND external_trail_id IS NOT NULL;

CREATE INDEX ix_wildlife_observations_observed_at ON wildlife_observations (observed_at);

CREATE INDEX ix_wildlife_observations_species_observed_at ON wildlife_observations (species_id, observed_at);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261130232655_InitialSchema', '10.0.15');

COMMIT;

