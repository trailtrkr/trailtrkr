using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using NpgsqlTypes;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Api.Services;

/// <summary>
/// PostgreSQL + PostGIS database service aligned strictly with TrailTrkr_InitialSchema.sql.
/// </summary>
public sealed class PostgresApiDatabase(string connectionString, IMediaStore mediaStore)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly PasswordHasher<object> PasswordHasher = new();
    private static readonly object HasherUser = new();

    public static readonly Guid DemoTrailUserId = Guid.Parse("99999999-9999-9999-9999-999999999901");

    /// <summary>
    /// Creates the trail source that city trails are published under. The seed script no longer
    /// runs at startup, and adding or promoting a city trail fails without this row.
    /// </summary>
    public void EnsureCityTrailSourceSeeded()
    {
        using var conn = OpenConnection();
        using var cmd = new NpgsqlCommand("""
            INSERT INTO trail_sources (id, name, website_url)
            VALUES (@id, 'City Parks & Recreation', NULL)
            ON CONFLICT DO NOTHING;
            """, conn);
        cmd.Parameters.AddWithValue("@id", TrailSources.City);
        cmd.ExecuteNonQuery();
    }

    public void EnsureAuthUsersSeeded()
    {
        using var conn = OpenConnection();
        EnsureSeedAccount(conn, DemoTrailUserId, "explorer@trailtrkr.local", "TrailExplorer123!", TrailTrkrRoles.TrailUser);
        EnsureSeedAccount(conn, Guid.Parse("88888888-8888-8888-8888-888888888801"), "rangers@trailtrkr.local", "ParkAdmin123!", TrailTrkrRoles.Admin, TrailTrkrRoles.Reviewer);
        EnsureSeedAccount(conn, Guid.Parse("88888888-8888-8888-8888-888888888802"), "scientist@trailtrkr.local", "EcologyLab123!", TrailTrkrRoles.Scientist);
        EnsureSeedAccount(conn, Guid.Parse("88888888-8888-8888-8888-888888888803"), "city@trailtrkr.local", "CityParks123!", TrailTrkrRoles.City);
        EnsureSeedAccount(conn, Guid.Parse("88888888-8888-8888-8888-888888888811"), "maya@trailtrkr.local", "TrailExplorer123!", TrailTrkrRoles.TrailUser);
        EnsureSeedAccount(conn, Guid.Parse("88888888-8888-8888-8888-888888888812"), "alex@trailtrkr.local", "TrailExplorer123!", TrailTrkrRoles.TrailUser);
    }

    private static void EnsureSeedAccount(NpgsqlConnection conn, Guid userId, string email, string password, params string[] roles)
    {
        string? existingHash;
        using (var checkCmd = new NpgsqlCommand("""SELECT "PasswordHash" FROM "AspNetUsers" WHERE "Id" = @id LIMIT 1;""", conn))
        {
            checkCmd.Parameters.AddWithValue("@id", userId);
            using var reader = checkCmd.ExecuteReader();
            if (!reader.Read())
            {
                return;
            }

            existingHash = reader.IsDBNull(0) ? null : reader.GetString(0);
        }

        if (string.IsNullOrEmpty(existingHash))
        {
            using var upd = new NpgsqlCommand("""
                UPDATE "AspNetUsers"
                SET "PasswordHash" = @hash,
                    "SecurityStamp" = @stamp,
                    "ConcurrencyStamp" = @cstamp
                WHERE "Id" = @id;
                """, conn);
            upd.Parameters.AddWithValue("@id", userId);
            upd.Parameters.AddWithValue("@hash", PasswordHasher.HashPassword(HasherUser, password));
            upd.Parameters.AddWithValue("@stamp", Guid.NewGuid().ToString("N"));
            upd.Parameters.AddWithValue("@cstamp", Guid.NewGuid().ToString("N"));
            upd.ExecuteNonQuery();
        }

        foreach (var role in roles)
        {
            using var roleCmd = new NpgsqlCommand("""
                INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
                SELECT @uid, "Id" FROM "AspNetRoles" WHERE "NormalizedName" = @norm LIMIT 1
                ON CONFLICT ("UserId", "RoleId") DO NOTHING;
                """, conn);
            roleCmd.Parameters.AddWithValue("@uid", userId);
            roleCmd.Parameters.AddWithValue("@norm", role.ToUpperInvariant());
            roleCmd.ExecuteNonQuery();
        }
    }

    public async Task<AuthenticatedUserDto> RegisterTrailUserAsync(RegisterRequest req, CancellationToken ct)
    {
        var email = req.Email?.Trim() ?? string.Empty;
        var displayName = req.DisplayName?.Trim() ?? string.Empty;
        var password = req.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Length > 256)
            throw new ArgumentException("Enter a valid email address.");
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 100)
            throw new ArgumentException("Enter a display name (1-100 characters).");
        if (password.Length < 8)
            throw new ArgumentException("Password must be at least 8 characters.");

        var normalizedEmail = email.ToUpperInvariant();
        await using var conn = await OpenConnectionAsync(ct);

        await using (var dupCmd = new NpgsqlCommand("""
            SELECT 1 FROM "AspNetUsers"
            WHERE "NormalizedUserName" = @norm OR "NormalizedEmail" = @norm
            LIMIT 1;
            """, conn))
        {
            dupCmd.Parameters.AddWithValue("@norm", normalizedEmail);
            if (await dupCmd.ExecuteScalarAsync(ct) is not null)
                throw new InvalidOperationException("An account with that email already exists.");
        }

        var userId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var hash = PasswordHasher.HashPassword(HasherUser, password);

        await using var tx = await conn.BeginTransactionAsync(ct);
        await using (var ins = new NpgsqlCommand("""
            INSERT INTO "AspNetUsers"
                ("Id", "DisplayName", "CreatedAt", "UserName", "NormalizedUserName", "Email", "NormalizedEmail",
                 "EmailConfirmed", "PasswordHash", "SecurityStamp", "ConcurrencyStamp",
                 "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
            VALUES
                (@id, @disp, @at, @email, @norm, @email, @norm,
                 TRUE, @hash, @stamp, @cstamp,
                 FALSE, FALSE, FALSE, 0);
            """, conn, tx))
        {
            ins.Parameters.AddWithValue("@id", userId);
            ins.Parameters.AddWithValue("@disp", displayName);
            ins.Parameters.AddWithValue("@at", now);
            ins.Parameters.AddWithValue("@email", email);
            ins.Parameters.AddWithValue("@norm", normalizedEmail);
            ins.Parameters.AddWithValue("@hash", hash);
            ins.Parameters.AddWithValue("@stamp", Guid.NewGuid().ToString("N"));
            ins.Parameters.AddWithValue("@cstamp", Guid.NewGuid().ToString("N"));
            await ins.ExecuteNonQueryAsync(ct);
        }

        // Self-registration always assigns TrailUser ONLY.
        await using (var roleCmd = new NpgsqlCommand("""
            INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
            SELECT @uid, "Id" FROM "AspNetRoles" WHERE "NormalizedName" = @norm LIMIT 1;
            """, conn, tx))
        {
            roleCmd.Parameters.AddWithValue("@uid", userId);
            roleCmd.Parameters.AddWithValue("@norm", TrailTrkrRoles.TrailUser.ToUpperInvariant());
            await roleCmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        return new AuthenticatedUserDto(userId, displayName, email, email, [TrailTrkrRoles.TrailUser], now);
    }

    public async Task<AuthenticatedUserDto?> AuthenticateAsync(LoginRequest req, CancellationToken ct)
    {
        var email = req.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(req.Password))
            return null;

        var normalized = email.ToUpperInvariant();
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT "Id", "DisplayName", "UserName", "Email", "PasswordHash", "CreatedAt"
            FROM "AspNetUsers"
            WHERE "NormalizedEmail" = @norm OR "NormalizedUserName" = @norm
            LIMIT 1;
            """, conn);
        cmd.Parameters.AddWithValue("@norm", normalized);

        Guid userId;
        string displayName, userName, resolvedEmail;
        string? passwordHash;
        DateTime createdAt;

        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            if (!await r.ReadAsync(ct))
                return null;

            userId = r.GetGuid(0);
            displayName = r.GetString(1);
            userName = r.GetString(2);
            resolvedEmail = r.GetString(3);
            passwordHash = r.IsDBNull(4) ? null : r.GetString(4);
            createdAt = r.GetFieldValue<DateTime>(5);
        }

        if (string.IsNullOrEmpty(passwordHash))
            return null;

        var verify = PasswordHasher.VerifyHashedPassword(HasherUser, passwordHash, req.Password);
        if (verify == PasswordVerificationResult.Failed)
            return null;

        if (verify == PasswordVerificationResult.SuccessRehashNeeded)
        {
            await using var rehash = new NpgsqlCommand("""UPDATE "AspNetUsers" SET "PasswordHash" = @hash WHERE "Id" = @id;""", conn);
            rehash.Parameters.AddWithValue("@id", userId);
            rehash.Parameters.AddWithValue("@hash", PasswordHasher.HashPassword(HasherUser, req.Password));
            await rehash.ExecuteNonQueryAsync(ct);
        }

        var roles = await LoadUserRolesAsync(conn, userId, ct);
        return new AuthenticatedUserDto(userId, displayName, userName, resolvedEmail, roles, createdAt);
    }

    public async Task<AuthenticatedUserDto?> GetUserByIdAsync(Guid userId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT "Id", "DisplayName", "UserName", "Email", "CreatedAt"
            FROM "AspNetUsers"
            WHERE "Id" = @id
            LIMIT 1;
            """, conn);
        cmd.Parameters.AddWithValue("@id", userId);

        string displayName, userName, resolvedEmail;
        DateTime createdAt;

        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            if (!await r.ReadAsync(ct))
                return null;

            displayName = r.GetString(1);
            userName = r.GetString(2);
            resolvedEmail = r.GetString(3);
            createdAt = r.GetFieldValue<DateTime>(4);
        }

        var roles = await LoadUserRolesAsync(conn, userId, ct);
        return new AuthenticatedUserDto(userId, displayName, userName, resolvedEmail, roles, createdAt);
    }

    private static async Task<string[]> LoadUserRolesAsync(NpgsqlConnection conn, Guid userId, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT r."Name"
            FROM "AspNetUserRoles" ur
            JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
            WHERE ur."UserId" = @uid
              AND r."Name" IS NOT NULL
            ORDER BY r."Name";
            """, conn);
        cmd.Parameters.AddWithValue("@uid", userId);

        var roles = new List<string>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            roles.Add(r.GetString(0));
        return roles.ToArray();
    }

    /// <summary>Every account with its roles, for user management in the admin portal.</summary>
    public async Task<IReadOnlyList<AuthenticatedUserDto>> GetUsersAsync(CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT u."Id", u."DisplayName", COALESCE(u."UserName", ''), COALESCE(u."Email", ''), u."CreatedAt",
                   COALESCE(array_agg(r."Name"::text ORDER BY r."Name") FILTER (WHERE r."Name" IS NOT NULL), '{}'::text[])
            FROM "AspNetUsers" u
            LEFT JOIN "AspNetUserRoles" ur ON ur."UserId" = u."Id"
            LEFT JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
            GROUP BY u."Id"
            ORDER BY u."DisplayName", u."Email";
            """, conn);

        var users = new List<AuthenticatedUserDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            users.Add(new AuthenticatedUserDto(
                r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetFieldValue<string[]>(5), r.GetFieldValue<DateTime>(4)));
        }
        return users;
    }

    /// <summary>
    /// Replaces a user's roles in one transaction. Returns false if the user doesn't exist.
    /// Callers must check the role names against TrailTrkrRoles.All first.
    /// </summary>
    public async Task<bool> SetUserRolesAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Lock the user row so two admins editing the same user can't interleave.
        await using (var lockUser = new NpgsqlCommand("""SELECT 1 FROM "AspNetUsers" WHERE "Id" = @id FOR UPDATE;""", conn, tx))
        {
            lockUser.Parameters.AddWithValue("@id", userId);
            if (await lockUser.ExecuteScalarAsync(ct) is null)
                return false;
        }

        await using (var replace = new NpgsqlCommand("""
            DELETE FROM "AspNetUserRoles" WHERE "UserId" = @id;
            INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
            SELECT @id, "Id" FROM "AspNetRoles" WHERE "NormalizedName" = ANY(@names);
            """, conn, tx))
        {
            replace.Parameters.AddWithValue("@id", userId);
            replace.Parameters.AddWithValue("@names", roles.Select(role => role.ToUpperInvariant()).ToArray());
            await replace.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<TrailContractDto>> GetTrailsAsync(string? query, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        var noticeStates = await LoadActiveTrailConditionStatesAsync(conn, ct);

        await using var cmd = new NpgsqlCommand("""
            SELECT t.id, t.trail_source_id, t.external_trail_id, t.name, t.description,
                   t.length_miles, t.difficulty,
                   ST_X(t.trailhead) AS lon, ST_Y(t.trailhead) AS lat,
                   ST_AsGeoJSON(t.path) AS path_geojson,
                   t.created_at, t.updated_at,
                   ts.name, ts.website_url,
                   t.park_or_region, t.elevation_gain_feet, t.estimated_duration_minutes, t.tags
            FROM trails t
            LEFT JOIN trail_sources ts ON ts.id = t.trail_source_id
            WHERE t.trail_source_id IS NOT NULL
              AND (@q IS NULL OR t.name ILIKE @qLike OR COALESCE(t.description, '') ILIKE @qLike OR COALESCE(ts.name, '') ILIKE @qLike)
            ORDER BY t.name;
            """, conn);
        var trimmed = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        cmd.Parameters.Add("@q", NpgsqlDbType.Text).Value = (object?)trimmed ?? DBNull.Value;
        cmd.Parameters.Add("@qLike", NpgsqlDbType.Text).Value = trimmed is null ? (object)DBNull.Value : $"%{trimmed}%";

        var list = new List<TrailContractDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(ReadTrail(r, noticeStates));
        return list;
    }

    public async Task<TrailContractDto?> GetTrailAsync(Guid id, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        var noticeStates = await LoadActiveTrailConditionStatesAsync(conn, ct);

        await using var cmd = new NpgsqlCommand("""
            SELECT t.id, t.trail_source_id, t.external_trail_id, t.name, t.description,
                   t.length_miles, t.difficulty,
                   ST_X(t.trailhead) AS lon, ST_Y(t.trailhead) AS lat,
                   ST_AsGeoJSON(t.path) AS path_geojson,
                   t.created_at, t.updated_at,
                   ts.name, ts.website_url,
                   t.park_or_region, t.elevation_gain_feet, t.estimated_duration_minutes, t.tags
            FROM trails t
            LEFT JOIN trail_sources ts ON ts.id = t.trail_source_id
            WHERE t.id = @id
            LIMIT 1;
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);

        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadTrail(r, noticeStates) : null;
    }

    public async Task<IReadOnlyList<ReportTypeDto>> GetReportTypesAsync(CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT id, code, name, description FROM report_types ORDER BY code;", conn);
        var list = new List<ReportTypeDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new ReportTypeDto(r.GetGuid(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3)));
        return list;
    }

    public async Task<IReadOnlyList<ReportStatusDto>> GetReportStatusesAsync(CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT id, code, name, description FROM report_statuses ORDER BY code;", conn);
        var list = new List<ReportStatusDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new ReportStatusDto(r.GetGuid(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3)));
        return list;
    }

    public async Task<IReadOnlyList<ConditionTypeDto>> GetConditionTypesAsync(CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT id, code, name, description FROM condition_types ORDER BY name;", conn);
        var list = new List<ConditionTypeDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new ConditionTypeDto(r.GetGuid(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3)));
        return list;
    }

    public async Task<ConditionTypeDto> CreateConditionTypeAsync(ConditionTypeRequest req, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var code = req.Code.Trim().ToUpperInvariant();
        var name = req.Name.Trim();
        var desc = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();

        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO condition_types (id, code, name, description)
            VALUES (@id, @code, @name, @desc);
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.Add("@desc", NpgsqlDbType.Text).Value = (object?)desc ?? DBNull.Value;
        await cmd.ExecuteNonQueryAsync(ct);
        return new ConditionTypeDto(id, code, name, desc);
    }

    public async Task<ConditionTypeDto?> UpdateConditionTypeAsync(Guid id, ConditionTypeRequest req, CancellationToken ct)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        var name = req.Name.Trim();
        var desc = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();

        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            UPDATE condition_types
            SET code = @code, name = @name, description = @desc
            WHERE id = @id;
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.Add("@desc", NpgsqlDbType.Text).Value = (object?)desc ?? DBNull.Value;
        return await cmd.ExecuteNonQueryAsync(ct) > 0
            ? new ConditionTypeDto(id, code, name, desc)
            : null;
    }

    public async Task<(bool Found, bool InUse)> DeleteConditionTypeAsync(Guid id, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("DELETE FROM condition_types WHERE id = @id;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        try
        {
            return (await cmd.ExecuteNonQueryAsync(ct) > 0, false);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return (true, true);
        }
    }

    public async Task<IReadOnlyList<SpeciesDto>> SearchSpeciesAsync(string? query, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT id, scientific_name, common_name, taxonomic_group, description, created_at, updated_at
            FROM species
            WHERE @q IS NULL
               OR scientific_name ILIKE @qLike
               OR COALESCE(common_name, '') ILIKE @qLike
               OR COALESCE(taxonomic_group, '') ILIKE @qLike
            ORDER BY COALESCE(common_name, scientific_name)
            LIMIT 100;
            """, conn);
        var trimmed = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        cmd.Parameters.Add("@q", NpgsqlDbType.Text).Value = (object?)trimmed ?? DBNull.Value;
        cmd.Parameters.Add("@qLike", NpgsqlDbType.Text).Value = trimmed is null ? (object)DBNull.Value : $"%{trimmed}%";

        var list = new List<SpeciesDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(ReadSpecies(r, 0));
        return list;
    }

    public async Task<IReadOnlyList<SpeciesDto>> GetAllSpeciesAsync(CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT id, scientific_name, common_name, taxonomic_group, description, created_at, updated_at
            FROM species
            ORDER BY COALESCE(common_name, scientific_name), scientific_name;
            """, conn);
        var list = new List<SpeciesDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(ReadSpecies(r, 0));
        return list;
    }

    public async Task<SpeciesDto> CreateSpeciesAsync(SpeciesRequest req, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var sci = req.ScientificName.Trim();
        var common = string.IsNullOrWhiteSpace(req.CommonName) ? null : req.CommonName.Trim();
        var group = string.IsNullOrWhiteSpace(req.TaxonomicGroup) ? null : req.TaxonomicGroup.Trim();
        var desc = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();

        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO species (id, scientific_name, common_name, taxonomic_group, description, created_at, updated_at)
            VALUES (@id, @sci, @common, @grp, @desc, @now, @now);
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@sci", sci);
        cmd.Parameters.Add("@common", NpgsqlDbType.Varchar).Value = (object?)common ?? DBNull.Value;
        cmd.Parameters.Add("@grp", NpgsqlDbType.Varchar).Value = (object?)group ?? DBNull.Value;
        cmd.Parameters.Add("@desc", NpgsqlDbType.Text).Value = (object?)desc ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@now", now);
        await cmd.ExecuteNonQueryAsync(ct);
        return new SpeciesDto(id, sci, common, group, desc, now, now);
    }

    public async Task<SpeciesDto?> UpdateSpeciesAsync(Guid id, SpeciesRequest req, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var sci = req.ScientificName.Trim();
        var common = string.IsNullOrWhiteSpace(req.CommonName) ? null : req.CommonName.Trim();
        var group = string.IsNullOrWhiteSpace(req.TaxonomicGroup) ? null : req.TaxonomicGroup.Trim();
        var desc = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();

        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            UPDATE species
            SET scientific_name = @sci,
                common_name = @common,
                taxonomic_group = @grp,
                description = @desc,
                updated_at = @now
            WHERE id = @id
            RETURNING created_at;
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@sci", sci);
        cmd.Parameters.Add("@common", NpgsqlDbType.Varchar).Value = (object?)common ?? DBNull.Value;
        cmd.Parameters.Add("@grp", NpgsqlDbType.Varchar).Value = (object?)group ?? DBNull.Value;
        cmd.Parameters.Add("@desc", NpgsqlDbType.Text).Value = (object?)desc ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@now", now);

        var createdObj = await cmd.ExecuteScalarAsync(ct);
        return createdObj is DateTime createdAt
            ? new SpeciesDto(id, sci, common, group, desc, createdAt, now)
            : null;
    }

    public async Task<(bool Found, bool InUse)> DeleteSpeciesAsync(Guid id, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("DELETE FROM species WHERE id = @id;", conn);
        cmd.Parameters.AddWithValue("@id", id);
        try
        {
            return (await cmd.ExecuteNonQueryAsync(ct) > 0, false);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return (true, true);
        }
    }

    public async Task<IReadOnlyList<SafetyFactorDto>> GetSafetyFactorsAsync(CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT id, code, name, description, default_weight, is_enabled, created_at, updated_at
            FROM safety_factors
            ORDER BY default_weight DESC, code;
            """, conn);
        var list = new List<SafetyFactorDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new SafetyFactorDto(
                r.GetGuid(0),
                r.GetString(1),
                r.GetString(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.GetDecimal(4),
                r.GetBoolean(5),
                r.GetFieldValue<DateTime>(6),
                r.GetFieldValue<DateTime>(7),
                1));
        }
        return list;
    }

    public async Task<IReadOnlyList<OfficialTrailNoticeDto>> GetNoticesAsync(Guid trailId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT n.id, n.trail_id, n.published_by_id, u."DisplayName", n.notice_type, n.title, n.description,
                   n.effective_from, n.effective_until, n.published_at, n.updated_at, n.withdrawn_at
            FROM official_trail_notices n
            LEFT JOIN "AspNetUsers" u ON u."Id" = n.published_by_id
            WHERE n.trail_id = @tid
            ORDER BY n.effective_from DESC, n.id DESC;
            """, conn);
        cmd.Parameters.AddWithValue("@tid", trailId);

        var list = new List<OfficialTrailNoticeDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new OfficialTrailNoticeDto(
                r.GetGuid(0),
                r.GetGuid(1),
                r.GetGuid(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                (OfficialNoticeType)r.GetInt32(4),
                r.GetString(5),
                r.GetString(6),
                r.GetFieldValue<DateTime>(7),
                r.IsDBNull(8) ? null : r.GetFieldValue<DateTime>(8),
                r.GetFieldValue<DateTime>(9),
                r.GetFieldValue<DateTime>(10),
                r.IsDBNull(11) ? null : r.GetFieldValue<DateTime>(11),
                1));
        }
        return list;
    }

    public async Task<TrailSafetyAssessmentDto?> GetLatestSafetyAsync(Guid trailId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        Guid assessmentId;
        decimal score;
        string version;
        DateTime assessedAt;

        await using (var cmd = new NpgsqlCommand("""
            SELECT id, score, algorithm_version, assessed_at
            FROM trail_safety_assessments
            WHERE trail_id = @tid
            ORDER BY assessed_at DESC, id DESC
            LIMIT 1;
            """, conn))
        {
            cmd.Parameters.AddWithValue("@tid", trailId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct))
                return null;

            assessmentId = r.GetGuid(0);
            score = r.GetDecimal(1);
            version = r.GetString(2);
            assessedAt = r.GetFieldValue<DateTime>(3);
        }

        var factors = new List<TrailSafetyAssessmentFactorDto>();
        await using (var fcmd = new NpgsqlCommand("""
            SELECT f.safety_factor_id, sf.code, sf.name, f.factor_value, f.weight_used, f.contribution
            FROM trail_safety_assessment_factors f
            JOIN safety_factors sf ON sf.id = f.safety_factor_id
            WHERE f.assessment_id = @aid
            ORDER BY f.contribution DESC, sf.code;
            """, conn))
        {
            fcmd.Parameters.AddWithValue("@aid", assessmentId);
            await using var fr = await fcmd.ExecuteReaderAsync(ct);
            while (await fr.ReadAsync(ct))
            {
                factors.Add(new TrailSafetyAssessmentFactorDto(
                    assessmentId,
                    fr.GetGuid(0),
                    fr.GetString(1),
                    fr.GetString(2),
                    fr.GetDecimal(3),
                    fr.GetDecimal(4),
                    fr.GetDecimal(5)));
            }
        }

        return new TrailSafetyAssessmentDto(assessmentId, trailId, score, version, assessedAt, factors);
    }

    public async Task<IReadOnlyList<ReportDto>> GetReportsAsync(
        Guid? trailId, Guid? currentUserId, bool includePrivate, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT r.id, r.submitted_by_id, u."DisplayName",
                   r.report_type_id, rt.code,
                   r.report_status_id, rs.code,
                   r.trail_id, ST_Y(r.location) AS lat, ST_X(r.location) AS lon,
                   r.submitted_at, r.updated_at, r.visibility, r.is_anonymous,
                   r.submission_request_id,
                   w.species_id, w.tentative_species_name, w.count, w.observed_at, w.notes, w.is_sensitive, w.is_invasive,
                   s.id, s.scientific_name, s.common_name, s.taxonomic_group, s.description, s.created_at, s.updated_at,
                   c.condition_type_id, c.description, c.observed_at,
                   ct.code, ct.name, ct.description
            FROM reports r
            JOIN report_types rt ON rt.id = r.report_type_id
            JOIN report_statuses rs ON rs.id = r.report_status_id
            LEFT JOIN "AspNetUsers" u ON u."Id" = r.submitted_by_id
            LEFT JOIN wildlife_observations w ON w.report_id = r.id
            LEFT JOIN species s ON s.id = w.species_id
            LEFT JOIN trail_condition_reports c ON c.report_id = r.id
            LEFT JOIN condition_types ct ON ct.id = c.condition_type_id
            WHERE (@includePrivate OR r.visibility = 0 OR (@uid IS NOT NULL AND r.submitted_by_id = @uid))
              AND (@trailId IS NULL OR r.trail_id = @trailId)
            ORDER BY r.submitted_at DESC, r.id DESC
            LIMIT 100;
            """, conn);
        cmd.Parameters.Add("@uid", NpgsqlDbType.Uuid).Value = (object?)currentUserId ?? DBNull.Value;
        cmd.Parameters.Add("@trailId", NpgsqlDbType.Uuid).Value = (object?)trailId ?? DBNull.Value;
        cmd.Parameters.Add("@includePrivate", NpgsqlDbType.Boolean).Value = includePrivate;

        var rows = new List<ReportDto>();
        var idSet = new HashSet<Guid>();
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                var id = r.GetGuid(0);
                idSet.Add(id);
                var submittedById = r.GetGuid(1);
                var isAnonymous = r.GetBoolean(13);
                var typeCode = r.GetString(4);
                var isSensitive = !r.IsDBNull(20) && r.GetBoolean(20);
                var isOwner = currentUserId.HasValue && submittedById == currentUserId.Value;
                var rawLat = r.GetDouble(8);
                var rawLon = r.GetDouble(9);
                var (lat, lon) = isSensitive && !isOwner
                    ? SkewLocationByFeet(id, rawLat, rawLon, 100.0)
                    : (rawLat, rawLon);

                WildlifeObservationDto? wildlife = null;
                if (typeCode == ReportTypeCodes.WildlifeObservation && !r.IsDBNull(18))
                {
                    SpeciesDto? species = r.IsDBNull(22) ? null : ReadSpecies(r, 22);
                    wildlife = new WildlifeObservationDto(
                        id,
                        r.IsDBNull(15) ? null : r.GetGuid(15),
                        r.IsDBNull(16) ? null : r.GetString(16),
                        r.IsDBNull(17) ? null : r.GetInt32(17),
                        r.GetFieldValue<DateTime>(18),
                        r.IsDBNull(19) ? null : r.GetString(19),
                        isSensitive,
                        !r.IsDBNull(21) && r.GetBoolean(21),
                        species,
                        []);
                }

                TrailConditionReportDto? condition = null;
                if (typeCode == ReportTypeCodes.TrailCondition && !r.IsDBNull(29))
                {
                    var condTypeId = r.GetGuid(29);
                    condition = new TrailConditionReportDto(
                        id,
                        condTypeId,
                        r.GetString(30),
                        r.IsDBNull(31) ? null : r.GetFieldValue<DateTime>(31),
                        new ConditionTypeDto(condTypeId, r.GetString(32), r.GetString(33), r.IsDBNull(34) ? null : r.GetString(34)),
                        []);
                }

                rows.Add(new ReportDto(
                    id,
                    submittedById,
                    isAnonymous ? null : (r.IsDBNull(2) ? null : r.GetString(2)),
                    r.GetGuid(3),
                    typeCode,
                    r.GetGuid(5),
                    r.GetString(6),
                    r.IsDBNull(7) ? null : r.GetGuid(7),
                    new GeoPointDto(lat, lon),
                    r.GetFieldValue<DateTime>(10),
                    r.GetFieldValue<DateTime>(11),
                    (ReportVisibility)r.GetInt32(12),
                    isAnonymous,
                    r.GetGuid(14),
                    1,
                    wildlife,
                    condition,
                    []));
            }
        }

        if (idSet.Count == 0)
            return rows;

        var mediaByReport = await LoadMediaMapAsync(conn, idSet, ct);
        var reviewsByReport = await LoadReviewMapAsync(conn, idSet, ct);

        return rows.Select(row =>
        {
            var media = mediaByReport.GetValueOrDefault(row.Id) ?? [];
            var reviews = reviewsByReport.GetValueOrDefault(row.Id) ?? [];
            var version = (uint)(1 + reviews.Count);
            return row with
            {
                Version = version,
                WildlifeObservation = row.WildlifeObservation is { } w ? w with { Media = media } : null,
                Reviews = reviews
            };
        }).ToList();
    }

    public async Task<IReadOnlyList<ReportReviewDto>> GetReportReviewsAsync(Guid reportId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        var map = await LoadReviewMapAsync(conn, [reportId], ct);
        return map.GetValueOrDefault(reportId) ?? [];
    }

    public async Task<ReportSubmissionResult> CreateWildlifeAsync(
        Guid submitterId,
        CreateWildlifeObservationRequest req,
        IReadOnlyList<(byte[] Bytes, string? FileName, string ContentType)>? photos,
        CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        if (await FindExistingSubmissionAsync(conn, submitterId, req.SubmissionRequestId, ct) is { } existing)
            return existing;

        var reportId = Guid.NewGuid();
        var typeId = await GetRefIdAsync(conn, "report_types", ReportTypeCodes.WildlifeObservation, ct);
        var statusId = await GetRefIdAsync(conn, "report_statuses", ReportStatusCodes.Unreviewed, ct);
        var now = DateTime.UtcNow;
        var observedAt = req.ObservedAt == default ? now : req.ObservedAt.ToUniversalTime();
        var validCount = req.Count is > 0 ? req.Count : null;

        await using var tx = await conn.BeginTransactionAsync(ct);
        await InsertBaseReportAsync(conn, tx, reportId, submitterId, typeId, statusId, req.TrailId, req.Location, req.Visibility, req.IsAnonymous, req.SubmissionRequestId, now, ct);

        await using (var cmd = new NpgsqlCommand("""
            INSERT INTO wildlife_observations
                (report_id, species_id, tentative_species_name, count, observed_at, notes, is_sensitive, is_invasive)
            VALUES
                (@rid, @sid, @tent, @cnt, @obs, @notes, @sens, @inv);
            """, conn, tx))
        {
            cmd.Parameters.AddWithValue("@rid", reportId);
            cmd.Parameters.Add("@sid", NpgsqlDbType.Uuid).Value = (object?)req.SpeciesId ?? DBNull.Value;
            cmd.Parameters.Add("@tent", NpgsqlDbType.Varchar).Value = string.IsNullOrWhiteSpace(req.TentativeSpeciesName) ? DBNull.Value : req.TentativeSpeciesName.Trim();
            cmd.Parameters.Add("@cnt", NpgsqlDbType.Integer).Value = (object?)validCount ?? DBNull.Value;
            cmd.Parameters.AddWithValue("@obs", observedAt);
            cmd.Parameters.Add("@notes", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(req.Notes) ? DBNull.Value : req.Notes.Trim();
            cmd.Parameters.AddWithValue("@sens", req.IsSensitive);
            cmd.Parameters.AddWithValue("@inv", req.IsInvasive);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        // Photos are stored before the commit, so they are removed again if the report isn't saved.
        var savedKeys = new List<string>();
        try
        {
            if (photos is { Count: > 0 })
                await SaveMediaRowsAsync(conn, tx, submitterId, reportId, photos, now, savedKeys, ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            foreach (var key in savedKeys)
                await mediaStore.DeleteAsync(key, CancellationToken.None);
            throw;
        }
        return new ReportSubmissionResult(reportId, statusId, ReportStatusCodes.Unreviewed, 1);
    }

    public async Task<ReportSubmissionResult> CreateConditionAsync(
        Guid submitterId,
        CreateTrailConditionRequest req,
        CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        if (await FindExistingSubmissionAsync(conn, submitterId, req.SubmissionRequestId, ct) is { } existing)
            return existing;

        var reportId = Guid.NewGuid();
        var typeId = await GetRefIdAsync(conn, "report_types", ReportTypeCodes.TrailCondition, ct);
        var statusId = await GetRefIdAsync(conn, "report_statuses", ReportStatusCodes.Unreviewed, ct);
        var now = DateTime.UtcNow;

        await using var tx = await conn.BeginTransactionAsync(ct);
        await InsertBaseReportAsync(conn, tx, reportId, submitterId, typeId, statusId, req.TrailId, req.Location, req.Visibility, req.IsAnonymous, req.SubmissionRequestId, now, ct);

        await using (var cmd = new NpgsqlCommand("""
            INSERT INTO trail_condition_reports (report_id, condition_type_id, description, observed_at)
            VALUES (@rid, @ctid, @desc, @obs);
            """, conn, tx))
        {
            cmd.Parameters.AddWithValue("@rid", reportId);
            cmd.Parameters.AddWithValue("@ctid", req.ConditionTypeId);
            cmd.Parameters.AddWithValue("@desc", req.Description.Trim());
            cmd.Parameters.Add("@obs", NpgsqlDbType.TimestampTz).Value = req.ObservedAt.HasValue ? req.ObservedAt.Value.ToUniversalTime() : DBNull.Value;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        return new ReportSubmissionResult(reportId, statusId, ReportStatusCodes.Unreviewed, 1);
    }

    public async Task<(bool Found, bool Conflict, IReadOnlyList<ReportReviewDto> Reviews)> SubmitReviewDecisionAsync(
        Guid reviewerId,
        Guid observationId,
        SubmitReviewDecisionRequest decision,
        CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        Guid previousStatusId;
        string reportTypeCode;
        int currentReviewCount;
        await using (var check = new NpgsqlCommand("""
            SELECT r.report_status_id,
                   rt.code,
                   (SELECT COUNT(*)::int FROM report_reviews rv WHERE rv.report_id = r.id)
            FROM reports r
            JOIN report_types rt ON rt.id = r.report_type_id
            WHERE r.id = @id
            FOR UPDATE OF r;
            """, conn, tx))
        {
            check.Parameters.AddWithValue("@id", observationId);
            await using var r = await check.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct))
                return (false, false, []);
            previousStatusId = r.GetGuid(0);
            reportTypeCode = r.GetString(1);
            currentReviewCount = r.GetInt32(2);
        }

        var currentVersion = (uint)(1 + currentReviewCount);
        if (currentVersion != decision.ExpectedVersion)
            return (true, true, []);

        if (!await ExistsAsync(conn, tx, "report_statuses", decision.NewStatusId, ct))
            throw new ArgumentException("Unknown report_status_id.");

        var nextSeq = currentReviewCount + 1;
        var now = DateTime.UtcNow;

        if (decision.Details is { } d)
        {
            if (d.Location is { } loc && !loc.IsValid())
                throw new ArgumentException("Invalid WGS84 coordinates.");
            if (!Enum.IsDefined(d.Visibility))
                throw new ArgumentException("Unknown visibility.");
            if (d.TrailId is Guid tid && !await ExistsAsync(conn, tx, "trails", tid, ct))
                throw new ArgumentException("Unknown trail_id.");

            await using (var upd = new NpgsqlCommand("""
                UPDATE reports
                SET report_status_id = @newStatus,
                    trail_id = @tid,
                    location = CASE WHEN @lon IS NULL OR @lat IS NULL THEN location ELSE ST_SetSRID(ST_MakePoint(@lon, @lat), 4326) END,
                    visibility = @vis,
                    updated_at = @now
                WHERE id = @id;
                """, conn, tx))
            {
                upd.Parameters.AddWithValue("@newStatus", decision.NewStatusId);
                upd.Parameters.Add("@tid", NpgsqlDbType.Uuid).Value = (object?)d.TrailId ?? DBNull.Value;
                upd.Parameters.Add("@lon", NpgsqlDbType.Double).Value = d.Location is { } pt ? pt.Longitude : DBNull.Value;
                upd.Parameters.Add("@lat", NpgsqlDbType.Double).Value = d.Location is { } pt2 ? pt2.Latitude : DBNull.Value;
                upd.Parameters.AddWithValue("@vis", (int)d.Visibility);
                upd.Parameters.AddWithValue("@now", now);
                upd.Parameters.AddWithValue("@id", observationId);
                await upd.ExecuteNonQueryAsync(ct);
            }

            if (reportTypeCode == ReportTypeCodes.WildlifeObservation)
            {
                if (d.SpeciesId is Guid sid && !await ExistsAsync(conn, tx, "species", sid, ct))
                    throw new ArgumentException("Unknown species_id.");

                var validCount = d.Count is > 0 ? d.Count : null;
                DateTime? obsUtc = d.ObservedAt is { } obs
                    ? (obs.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(obs, DateTimeKind.Utc) : obs.ToUniversalTime())
                    : null;

                await using var wcmd = new NpgsqlCommand("""
                    UPDATE wildlife_observations
                    SET species_id = @sid,
                        tentative_species_name = @tent,
                        count = @cnt,
                        observed_at = COALESCE(@obs, observed_at),
                        notes = @notes,
                        is_sensitive = @sens,
                        is_invasive = @inv
                    WHERE report_id = @id;
                    """, conn, tx);
                wcmd.Parameters.AddWithValue("@id", observationId);
                wcmd.Parameters.Add("@sid", NpgsqlDbType.Uuid).Value = (object?)d.SpeciesId ?? DBNull.Value;
                wcmd.Parameters.Add("@tent", NpgsqlDbType.Varchar).Value = string.IsNullOrWhiteSpace(d.TentativeSpeciesName) ? DBNull.Value : d.TentativeSpeciesName.Trim();
                wcmd.Parameters.Add("@cnt", NpgsqlDbType.Integer).Value = (object?)validCount ?? DBNull.Value;
                wcmd.Parameters.Add("@obs", NpgsqlDbType.TimestampTz).Value = (object?)obsUtc ?? DBNull.Value;
                wcmd.Parameters.Add("@notes", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(d.Notes) ? DBNull.Value : d.Notes.Trim();
                wcmd.Parameters.AddWithValue("@sens", d.IsSensitive);
                wcmd.Parameters.AddWithValue("@inv", d.IsInvasive);
                await wcmd.ExecuteNonQueryAsync(ct);
            }
            else if (reportTypeCode == ReportTypeCodes.TrailCondition)
            {
                if (d.ConditionTypeId is not Guid ctid || !await ExistsAsync(conn, tx, "condition_types", ctid, ct))
                    throw new ArgumentException("Unknown condition_type_id.");
                if (string.IsNullOrWhiteSpace(d.ConditionDescription))
                    throw new ArgumentException("Condition description is required.");

                DateTime? obsUtc = d.ObservedAt is { } obs
                    ? (obs.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(obs, DateTimeKind.Utc) : obs.ToUniversalTime())
                    : null;

                await using var ccmd = new NpgsqlCommand("""
                    UPDATE trail_condition_reports
                    SET condition_type_id = @ctid,
                        description = @desc,
                        observed_at = @obs
                    WHERE report_id = @id;
                    """, conn, tx);
                ccmd.Parameters.AddWithValue("@id", observationId);
                ccmd.Parameters.AddWithValue("@ctid", ctid);
                ccmd.Parameters.AddWithValue("@desc", d.ConditionDescription.Trim());
                ccmd.Parameters.Add("@obs", NpgsqlDbType.TimestampTz).Value = (object?)obsUtc ?? DBNull.Value;
                await ccmd.ExecuteNonQueryAsync(ct);
            }
        }
        else
        {
            await using var upd = new NpgsqlCommand("""
                UPDATE reports
                SET report_status_id = @newStatus, updated_at = @now
                WHERE id = @id;
                """, conn, tx);
            upd.Parameters.AddWithValue("@newStatus", decision.NewStatusId);
            upd.Parameters.AddWithValue("@now", now);
            upd.Parameters.AddWithValue("@id", observationId);
            await upd.ExecuteNonQueryAsync(ct);
        }

        await using (var ins = new NpgsqlCommand("""
            INSERT INTO report_reviews
                (id, report_id, reviewer_id, previous_status_id, new_status_id, review_sequence, comments, reviewed_at)
            VALUES
                (@id, @rid, @rev, @prev, @newStatus, @seq, @comments, @at);
            """, conn, tx))
        {
            ins.Parameters.AddWithValue("@id", Guid.NewGuid());
            ins.Parameters.AddWithValue("@rid", observationId);
            ins.Parameters.AddWithValue("@rev", reviewerId);
            ins.Parameters.AddWithValue("@prev", previousStatusId);
            ins.Parameters.AddWithValue("@newStatus", decision.NewStatusId);
            ins.Parameters.AddWithValue("@seq", nextSeq);
            ins.Parameters.Add("@comments", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(decision.Comments) ? DBNull.Value : decision.Comments.Trim();
            ins.Parameters.AddWithValue("@at", now);
            await ins.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        var reviews = await LoadReviewMapAsync(conn, [observationId], ct);
        return (true, false, reviews.GetValueOrDefault(observationId) ?? []);
    }

    public async Task<(byte[] Data, string ContentType)?> GetMediaBlobAsync(Guid mediaId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT object_key, content_type FROM observation_media WHERE id = @id LIMIT 1;", conn);
        cmd.Parameters.AddWithValue("@id", mediaId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return await ReadMediaAsync(r.GetString(0), r.GetString(1), ct);
    }

    public async Task<(byte[] Data, string ContentType)?> GetMediaBlobByKeyAsync(string objectKey, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT object_key, content_type FROM observation_media WHERE object_key = @k LIMIT 1;", conn);
        cmd.Parameters.AddWithValue("@k", objectKey);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return await ReadMediaAsync(r.GetString(0), r.GetString(1), ct);
    }

    public async Task<IReadOnlyList<CustomTrailContractDto>> GetCustomTrailsAsync(Guid? callerUserId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT id, name, description, length_miles, difficulty, ST_AsGeoJSON(path), created_at, updated_at,
                   owner_user_id, is_shared, park_or_region, elevation_gain_feet, estimated_duration_minutes, tags
            FROM trails
            WHERE trail_source_id IS NULL
              AND (is_shared = TRUE OR (@uid IS NOT NULL AND owner_user_id = @uid))
            ORDER BY created_at DESC, id DESC;
            """, conn);
        cmd.Parameters.Add("@uid", NpgsqlDbType.Uuid).Value = (object?)callerUserId ?? DBNull.Value;

        var list = new List<CustomTrailContractDto>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(ReadCustomTrail(r));
        return list;
    }

    public async Task<CustomTrailContractDto?> GetCustomTrailAsync(Guid id, Guid? callerUserId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            SELECT id, name, description, length_miles, difficulty, ST_AsGeoJSON(path), created_at, updated_at,
                   owner_user_id, is_shared, park_or_region, elevation_gain_feet, estimated_duration_minutes, tags
            FROM trails
            WHERE id = @id
              AND trail_source_id IS NULL
              AND (is_shared = TRUE OR (@uid IS NOT NULL AND owner_user_id = @uid))
            LIMIT 1;
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.Add("@uid", NpgsqlDbType.Uuid).Value = (object?)callerUserId ?? DBNull.Value;

        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadCustomTrail(r) : null;
    }

    public async Task<CustomTrailContractDto> CreateCustomTrailAsync(Guid ownerUserId, SaveCustomTrailRequest req, CancellationToken ct)
    {
        var coords = NormalizeLineCoordinates(req.Coordinates);
        if (coords.Length < 2)
            throw new ArgumentException("At least two distinct valid coordinates are required.");

        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var lengthMiles = Math.Max(0.001m, Math.Round((decimal)MeasureMiles(coords), 3));
        var wkt = BuildLineStringWkt(coords);
        var head = coords[0];
        var tags = NormalizeTags(req.Tags);

        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO trails
                (id, trail_source_id, external_trail_id, owner_user_id, is_shared,
                 name, description, length_miles, difficulty, tags,
                 trailhead, path, created_at, updated_at)
            VALUES
                (@id, NULL, NULL, @ownerId, @shared,
                 @name, @desc, @len, 1, @tags,
                 ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),
                 ST_GeomFromText(@wkt, 4326),
                 @created, @updated);
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@ownerId", ownerUserId);
        cmd.Parameters.AddWithValue("@shared", req.IsShared);
        cmd.Parameters.AddWithValue("@name", req.Name.Trim());
        cmd.Parameters.Add("@desc", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(req.Description) ? DBNull.Value : req.Description.Trim();
        cmd.Parameters.AddWithValue("@len", lengthMiles);
        cmd.Parameters.Add("@tags", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = tags;
        cmd.Parameters.AddWithValue("@lon", head[0]);
        cmd.Parameters.AddWithValue("@lat", head[1]);
        cmd.Parameters.AddWithValue("@wkt", wkt);
        cmd.Parameters.AddWithValue("@created", now);
        cmd.Parameters.AddWithValue("@updated", now);
        await cmd.ExecuteNonQueryAsync(ct);

        return (await GetCustomTrailAsync(id, ownerUserId, ct))!;
    }

    public async Task<(bool Found, bool Forbidden, CustomTrailContractDto? Trail)> UpdateCustomTrailAsync(
        Guid id,
        Guid callerUserId,
        UpdateCustomTrailRequest req,
        CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        var (found, ownerId) = await GetCustomTrailOwnerAsync(conn, id, ct);
        if (!found)
            return (false, false, null);
        if (ownerId != callerUserId)
            return (true, true, null);

        var now = DateTime.UtcNow;
        var diff = req.Difficulty.HasValue ? Math.Clamp((int)req.Difficulty.Value, 0, 3) : 1;
        var tags = NormalizeTags(req.Tags);
        await using var cmd = new NpgsqlCommand("""
            UPDATE trails
            SET name = @name,
                description = @desc,
                park_or_region = @park,
                difficulty = @diff,
                elevation_gain_feet = @elev,
                estimated_duration_minutes = @dur,
                is_shared = @shared,
                tags = @tags,
                updated_at = @updated
            WHERE id = @id AND trail_source_id IS NULL AND owner_user_id = @uid;
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@uid", callerUserId);
        cmd.Parameters.AddWithValue("@name", req.Name.Trim());
        cmd.Parameters.Add("@desc", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(req.Description) ? DBNull.Value : req.Description.Trim();
        cmd.Parameters.Add("@park", NpgsqlDbType.Varchar).Value = string.IsNullOrWhiteSpace(req.ParkOrRegion) ? DBNull.Value : req.ParkOrRegion.Trim();
        cmd.Parameters.AddWithValue("@diff", diff);
        cmd.Parameters.Add("@elev", NpgsqlDbType.Integer).Value = (object?)req.ElevationGainFeet ?? DBNull.Value;
        cmd.Parameters.Add("@dur", NpgsqlDbType.Integer).Value = (object?)req.EstimatedDurationMinutes ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@shared", req.IsShared);
        cmd.Parameters.Add("@tags", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = tags;
        cmd.Parameters.AddWithValue("@updated", now);

        var rows = await cmd.ExecuteNonQueryAsync(ct);
        return rows == 0
            ? (false, false, null)
            : (true, false, await GetCustomTrailAsync(id, callerUserId, ct));
    }

    public async Task<(bool Found, bool Forbidden)> DeleteCustomTrailAsync(Guid id, Guid callerUserId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        var (found, ownerId) = await GetCustomTrailOwnerAsync(conn, id, ct);
        if (!found)
            return (false, false);
        if (ownerId != callerUserId)
            return (true, true);

        await using var cmd = new NpgsqlCommand(
            "DELETE FROM trails WHERE id = @id AND trail_source_id IS NULL AND owner_user_id = @uid;",
            conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@uid", callerUserId);
        await cmd.ExecuteNonQueryAsync(ct);
        return (true, false);
    }

    public async Task ClearCustomTrailsAsync(Guid callerUserId, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(
            "DELETE FROM trails WHERE trail_source_id IS NULL AND owner_user_id = @uid;",
            conn);
        cmd.Parameters.AddWithValue("@uid", callerUserId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Adds an official trail under the city trail source, owned by the account that added it.</summary>
    public async Task<Guid> CreateCityTrailAsync(Guid ownerUserId, CityTrailRequest req, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO trails
                (id, trail_source_id, external_trail_id, owner_user_id, name, description, park_or_region,
                 length_miles, difficulty, elevation_gain_feet, estimated_duration_minutes, tags,
                 trailhead, path, created_at, updated_at)
            VALUES
                (@id, @source, @id::text, @ownerId, @name, @desc, @park,
                 @len, @diff, @elev, @dur, @tags,
                 ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),
                 CASE WHEN @wkt IS NULL THEN NULL ELSE ST_GeomFromText(@wkt, 4326) END,
                 now(), now());
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@source", TrailSources.City);
        cmd.Parameters.AddWithValue("@ownerId", ownerUserId);
        AddCityTrailParameters(cmd, req);
        await cmd.ExecuteNonQueryAsync(ct);
        return id;
    }

    /// <summary>Updates a city trail's details; false when no city trail has this id.</summary>
    public async Task<bool> UpdateCityTrailAsync(Guid id, CityTrailRequest req, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            UPDATE trails
            SET name = @name, description = @desc, park_or_region = @park, length_miles = @len,
                difficulty = @diff, elevation_gain_feet = @elev, estimated_duration_minutes = @dur, tags = @tags,
                trailhead = ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),
                path = CASE WHEN @wkt IS NULL THEN NULL ELSE ST_GeomFromText(@wkt, 4326) END,
                updated_at = now()
            WHERE id = @id AND trail_source_id = @source;
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@source", TrailSources.City);
        AddCityTrailParameters(cmd, req);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    /// <summary>Copies a shared community trail, path included, into the catalog under the city source;
    /// the hiker keeps theirs. TrailId is null when no shared custom trail has this id.</summary>
    public async Task<(Guid? TrailId, bool AlreadyInCatalog)> PromoteCommunityTrailAsync(
        Guid customTrailId, Guid ownerUserId, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await using var conn = await OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO trails
                (id, trail_source_id, external_trail_id, owner_user_id, name, description, park_or_region,
                 length_miles, difficulty, elevation_gain_feet, estimated_duration_minutes, tags,
                 trailhead, path, created_at, updated_at)
            SELECT @id, @source, @externalId, @ownerId, name, description, park_or_region,
                   length_miles, difficulty, elevation_gain_feet, estimated_duration_minutes, tags,
                   trailhead, path, now(), now()
            FROM trails
            WHERE id = @customId AND trail_source_id IS NULL AND is_shared = TRUE;
            """, conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@source", TrailSources.City);
        cmd.Parameters.AddWithValue("@externalId", TrailSources.CommunityExternalId(customTrailId));
        cmd.Parameters.AddWithValue("@ownerId", ownerUserId);
        cmd.Parameters.AddWithValue("@customId", customTrailId);
        try
        {
            return (await cmd.ExecuteNonQueryAsync(ct) > 0 ? id : null, false);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // ux_trails_source_external_id: this community trail was promoted before.
            return (null, true);
        }
    }

    private static void AddCityTrailParameters(NpgsqlCommand cmd, CityTrailRequest req)
    {
        var coords = req.Path?.Coordinates is { Length: > 0 } raw ? NormalizeLineCoordinates(raw) : [];
        var wkt = coords.Length >= 2 ? BuildLineStringWkt(coords) : null;
        var lengthMiles = req.LengthMiles
            ?? (coords.Length >= 2 ? Math.Max(0.001m, Math.Round((decimal)MeasureMiles(coords), 3)) : (decimal?)null);

        cmd.Parameters.AddWithValue("@name", req.Name.Trim());
        cmd.Parameters.Add("@desc", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(req.Description) ? DBNull.Value : req.Description.Trim();
        cmd.Parameters.Add("@park", NpgsqlDbType.Varchar).Value = string.IsNullOrWhiteSpace(req.ParkOrRegion) ? DBNull.Value : req.ParkOrRegion.Trim();
        cmd.Parameters.Add("@len", NpgsqlDbType.Numeric).Value = (object?)lengthMiles ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@diff", (int)req.Difficulty);
        cmd.Parameters.Add("@elev", NpgsqlDbType.Integer).Value = (object?)req.ElevationGainFeet ?? DBNull.Value;
        cmd.Parameters.Add("@dur", NpgsqlDbType.Integer).Value = (object?)req.EstimatedDurationMinutes ?? DBNull.Value;
        cmd.Parameters.Add("@tags", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = NormalizeTags(req.Tags);
        cmd.Parameters.AddWithValue("@lon", req.Trailhead.Longitude);
        cmd.Parameters.AddWithValue("@lat", req.Trailhead.Latitude);
        cmd.Parameters.Add("@wkt", NpgsqlDbType.Text).Value = (object?)wkt ?? DBNull.Value;
    }

    private static async Task<(bool Found, Guid? OwnerUserId)> GetCustomTrailOwnerAsync(
        NpgsqlConnection conn,
        Guid id,
        CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT owner_user_id FROM trails WHERE id = @id AND trail_source_id IS NULL LIMIT 1;",
            conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct))
            return (false, null);

        return (true, r.IsDBNull(0) ? null : r.GetGuid(0));
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private NpgsqlConnection OpenConnection()
    {
        var conn = new NpgsqlConnection(connectionString);
        conn.Open();
        return conn;
    }

    private async Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken ct)
    {
        var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);
        return conn;
    }

    private static async Task<Dictionary<Guid, int>> LoadActiveTrailConditionStatesAsync(NpgsqlConnection conn, CancellationToken ct)
    {
        var map = new Dictionary<Guid, int>();
        await using var cmd = new NpgsqlCommand("""
            SELECT trail_id, notice_type
            FROM official_trail_notices
            WHERE withdrawn_at IS NULL
              AND effective_from <= NOW()
              AND (effective_until IS NULL OR effective_until > NOW());
            """, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var trailId = r.GetGuid(0);
            var noticeType = r.GetInt32(1);
            var state = noticeType == (int)OfficialNoticeType.Closure ? 2 : 1;
            if (!map.TryGetValue(trailId, out var prev) || state > prev)
                map[trailId] = state;
        }
        return map;
    }

    private static async Task<ReportSubmissionResult?> FindExistingSubmissionAsync(
        NpgsqlConnection conn, Guid submitterId, Guid submissionRequestId, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT r.id, r.report_status_id, rs.code,
                   (SELECT COUNT(*)::int FROM report_reviews rv WHERE rv.report_id = r.id)
            FROM reports r
            JOIN report_statuses rs ON rs.id = r.report_status_id
            WHERE r.submitted_by_id = @uid AND r.submission_request_id = @reqId
            LIMIT 1;
            """, conn);
        cmd.Parameters.AddWithValue("@uid", submitterId);
        cmd.Parameters.AddWithValue("@reqId", submissionRequestId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return new ReportSubmissionResult(r.GetGuid(0), r.GetGuid(1), r.GetString(2), (uint)(1 + r.GetInt32(3)));
    }

    private static async Task<Dictionary<Guid, List<ObservationMediaDto>>> LoadMediaMapAsync(
        NpgsqlConnection conn, HashSet<Guid> idSet, CancellationToken ct)
    {
        var map = new Dictionary<Guid, List<ObservationMediaDto>>();
        await using var cmd = new NpgsqlCommand("""
            SELECT id, observation_id, object_key, original_file_name, content_type, file_size_bytes, uploaded_at
            FROM observation_media
            WHERE observation_id = ANY(@ids)
            ORDER BY uploaded_at ASC, id ASC;
            """, conn);
        cmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid) { Value = idSet.ToArray() });

        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var obsId = r.GetGuid(1);
            if (!map.TryGetValue(obsId, out var list))
            {
                list = [];
                map[obsId] = list;
            }
            list.Add(new ObservationMediaDto(
                r.GetGuid(0),
                obsId,
                r.GetString(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.GetString(4),
                r.GetInt64(5),
                r.GetFieldValue<DateTime>(6)));
        }
        return map;
    }

    private static async Task<Dictionary<Guid, List<ReportReviewDto>>> LoadReviewMapAsync(
        NpgsqlConnection conn, HashSet<Guid> idSet, CancellationToken ct)
    {
        var map = new Dictionary<Guid, List<ReportReviewDto>>();
        await using var cmd = new NpgsqlCommand("""
            SELECT rv.id, rv.report_id, rv.reviewer_id, u."DisplayName", rv.previous_status_id, rv.new_status_id,
                   rv.review_sequence, rv.comments, rv.reviewed_at
            FROM report_reviews rv
            LEFT JOIN "AspNetUsers" u ON u."Id" = rv.reviewer_id
            WHERE rv.report_id = ANY(@ids)
            ORDER BY rv.review_sequence ASC;
            """, conn);
        cmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid) { Value = idSet.ToArray() });

        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var rid = r.GetGuid(1);
            if (!map.TryGetValue(rid, out var list))
            {
                list = [];
                map[rid] = list;
            }
            list.Add(new ReportReviewDto(
                r.GetGuid(0),
                rid,
                r.GetGuid(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.GetGuid(4),
                r.GetGuid(5),
                r.GetInt32(6),
                r.IsDBNull(7) ? null : r.GetString(7),
                r.GetFieldValue<DateTime>(8)));
        }
        return map;
    }

    private static async Task InsertBaseReportAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid id, Guid submitterId, Guid typeId, Guid statusId,
        Guid? trailId, GeoPointDto location, ReportVisibility visibility, bool isAnonymous, Guid requestId, DateTime now, CancellationToken ct)
    {
        if (trailId is Guid tid && !await ExistsAsync(conn, tx, "trails", tid, ct))
            throw new ArgumentException("Unknown trail_id.");

        await using var cmd = new NpgsqlCommand("""
            INSERT INTO reports
                (id, submitted_by_id, report_type_id, report_status_id, trail_id, location,
                 submitted_at, updated_at, visibility, is_anonymous, submission_request_id)
            VALUES
                (@id, @sub, @rt, @rs, @tid, ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),
                 @subAt, @updAt, @vis, @anon, @reqId);
            """, conn, tx);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@sub", submitterId);
        cmd.Parameters.AddWithValue("@rt", typeId);
        cmd.Parameters.AddWithValue("@rs", statusId);
        cmd.Parameters.Add("@tid", NpgsqlDbType.Uuid).Value = (object?)trailId ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@lon", location.Longitude);
        cmd.Parameters.AddWithValue("@lat", location.Latitude);
        cmd.Parameters.AddWithValue("@subAt", now);
        cmd.Parameters.AddWithValue("@updAt", now);
        cmd.Parameters.AddWithValue("@vis", (int)visibility);
        cmd.Parameters.AddWithValue("@anon", isAnonymous);
        cmd.Parameters.AddWithValue("@reqId", requestId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task SaveMediaRowsAsync(
        NpgsqlConnection conn, NpgsqlTransaction tx, Guid submitterId, Guid observationReportId,
        IReadOnlyList<(byte[] Bytes, string? FileName, string ContentType)> photos, DateTime now,
        List<string> savedKeys, CancellationToken ct)
    {
        foreach (var (bytes, fileName, contentType) in photos)
        {
            if (bytes.Length == 0) continue;
            var mediaId = Guid.NewGuid();
            var ext = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(ext) || ext.Length > 10) ext = ".jpg";
            // The user's id, not their email, so the path can't reveal who sent an anonymous report.
            var key = $"user/{submitterId:D}/report/{observationReportId:D}/{mediaId:N}{ext.ToLowerInvariant()}";
            var mime = string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType.Trim();

            await mediaStore.SaveAsync(key, bytes, mime, ct);
            savedKeys.Add(key);

            await using var mcmd = new NpgsqlCommand("""
                INSERT INTO observation_media
                    (id, observation_id, object_key, original_file_name, content_type, file_size_bytes, uploaded_at)
                VALUES
                    (@id, @oid, @key, @orig, @ct, @len, @at);
                """, conn, tx);
            mcmd.Parameters.AddWithValue("@id", mediaId);
            mcmd.Parameters.AddWithValue("@oid", observationReportId);
            mcmd.Parameters.AddWithValue("@key", key);
            mcmd.Parameters.Add("@orig", NpgsqlDbType.Varchar).Value = string.IsNullOrWhiteSpace(fileName) ? DBNull.Value : fileName.Trim();
            mcmd.Parameters.AddWithValue("@ct", mime);
            mcmd.Parameters.AddWithValue("@len", bytes.LongLength);
            mcmd.Parameters.AddWithValue("@at", now);
            await mcmd.ExecuteNonQueryAsync(ct);
        }
    }

    private async Task<(byte[] Data, string ContentType)?> ReadMediaAsync(string objectKey, string contentType, CancellationToken ct) =>
        await mediaStore.ReadAsync(objectKey, ct) is { } data ? (data, contentType) : null;

    private static async Task<Guid> GetRefIdAsync(NpgsqlConnection conn, string table, string code, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand($"SELECT id FROM {table} WHERE code = @code LIMIT 1;", conn);
        cmd.Parameters.AddWithValue("@code", code);
        return (await cmd.ExecuteScalarAsync(ct)) is Guid id
            ? id
            : throw new InvalidOperationException($"Missing reference code '{code}' in '{table}'.");
    }

    private static async Task<bool> ExistsAsync(NpgsqlConnection conn, NpgsqlTransaction? tx, string table, Guid id, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand($"SELECT 1 FROM {table} WHERE id = @id LIMIT 1;", conn, tx);
        cmd.Parameters.AddWithValue("@id", id);
        return await cmd.ExecuteScalarAsync(ct) is not null;
    }

    private static TrailContractDto ReadTrail(NpgsqlDataReader r, Dictionary<Guid, int> noticeStates)
    {
        var id = r.GetGuid(0);
        Guid? sourceId = r.IsDBNull(1) ? null : r.GetGuid(1);
        var slug = r.IsDBNull(2) ? id.ToString("D") : r.GetString(2);
        decimal? length = r.IsDBNull(5) ? null : r.GetDecimal(5);
        var coords = r.IsDBNull(9) ? [] : ParseGeoJsonLineString(r.GetString(9));
        var sourceName = r.IsDBNull(12) ? null : r.GetString(12);
        var sourceUrl = r.IsDBNull(13) ? null : r.GetString(13);
        var estimatedMins = length.HasValue ? Math.Max(15, (int)Math.Round((double)length.Value * 25.0)) : 45;
        var conditionStatus = noticeStates.GetValueOrDefault(id, 0);

        return new TrailContractDto(
            Id: id,
            TrailSourceId: sourceId,
            ExternalTrailId: r.IsDBNull(2) ? null : r.GetString(2),
            Name: r.GetString(3),
            Description: r.IsDBNull(4) ? null : r.GetString(4),
            LengthMiles: length,
            Difficulty: (TrailDifficultyLevel)Math.Clamp(r.GetInt32(6), 0, 3),
            Trailhead: new GeoPointDto(r.GetDouble(8), r.GetDouble(7)),
            Path: coords.Length >= 2 ? new GeoLineStringDto(coords) : null,
            CreatedAt: r.GetFieldValue<DateTime>(10),
            UpdatedAt: r.GetFieldValue<DateTime>(11))
        {
            Slug = slug,
            // Stored details win; the source name and a pace-based estimate fill gaps.
            ParkOrRegion = r.IsDBNull(14) ? sourceName : r.GetString(14),
            ElevationGainFeet = r.IsDBNull(15) ? 0 : r.GetInt32(15),
            EstimatedDurationMinutes = r.IsDBNull(16) ? estimatedMins : r.GetInt32(16),
            ConditionStatus = conditionStatus,
            Rating = 4.6,
            ReviewCount = 0,
            Tags = r.GetFieldValue<string[]>(17),
            IsOfficial = sourceId.HasValue,
            IsSaved = false
        };
    }

    private static CustomTrailContractDto ReadCustomTrail(NpgsqlDataReader r)
    {
        var id = r.GetGuid(0);
        var coords = r.IsDBNull(5) ? [] : ParseGeoJsonLineString(r.GetString(5));
        var created = new DateTimeOffset(DateTime.SpecifyKind(r.GetFieldValue<DateTime>(6), DateTimeKind.Utc));
        var updated = new DateTimeOffset(DateTime.SpecifyKind(r.GetFieldValue<DateTime>(7), DateTimeKind.Utc));
        var len = r.IsDBNull(3) ? 0.0 : (double)r.GetDecimal(3);
        var parkOrRegion = r.IsDBNull(10) ? "Custom Route" : r.GetString(10);
        var elevationGainFeet = r.IsDBNull(11) ? (int?)null : r.GetInt32(11);
        var estimatedDurationMinutes = r.IsDBNull(12)
            ? (len > 0 ? Math.Max(10, (int)Math.Round(len * 25.0)) : (int?)null)
            : r.GetInt32(12);
        var tags = r.IsDBNull(13) ? [] : r.GetFieldValue<string[]>(13);

        return new CustomTrailContractDto(
            Id: id,
            OwnerUserId: r.IsDBNull(8) ? Guid.Empty : r.GetGuid(8),
            Name: r.GetString(1),
            Description: r.IsDBNull(2) ? null : r.GetString(2),
            ParkOrRegion: parkOrRegion,
            LengthMiles: len,
            Difficulty: (TrailDifficultyLevel)Math.Clamp(r.GetInt32(4), 0, 3),
            ElevationGainFeet: elevationGainFeet,
            EstimatedDurationMinutes: estimatedDurationMinutes,
            IsShared: r.GetBoolean(9),
            Tags: tags,
            Coordinates: coords,
            CreatedAt: created,
            UpdatedAt: updated);
    }

    private static string[] NormalizeTags(string[]? tags)
    {
        if (tags is null || tags.Length == 0)
            return [];

        return tags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static SpeciesDto ReadSpecies(NpgsqlDataReader r, int offset) =>
        new(r.GetGuid(offset),
            r.GetString(offset + 1),
            r.IsDBNull(offset + 2) ? null : r.GetString(offset + 2),
            r.IsDBNull(offset + 3) ? null : r.GetString(offset + 3),
            r.IsDBNull(offset + 4) ? null : r.GetString(offset + 4),
            r.GetFieldValue<DateTime>(offset + 5),
            r.GetFieldValue<DateTime>(offset + 6));

    private static double[][] ParseGeoJsonLineString(string geoJson)
    {
        using var doc = JsonDocument.Parse(geoJson);
        if (!doc.RootElement.TryGetProperty("coordinates", out var coordsEl) || coordsEl.ValueKind != JsonValueKind.Array)
            return [];

        var list = new List<double[]>();
        foreach (var pt in coordsEl.EnumerateArray())
        {
            if (pt.ValueKind == JsonValueKind.Array && pt.GetArrayLength() >= 2)
                list.Add([pt[0].GetDouble(), pt[1].GetDouble()]);
        }
        return list.ToArray();
    }

    internal static double[][] NormalizeLineCoordinates(double[][] raw)
    {
        var list = new List<double[]>();
        foreach (var p in raw)
        {
            if (p is not { Length: >= 2 } || !double.IsFinite(p[0]) || !double.IsFinite(p[1]))
                continue;
            if (p[0] < -180 || p[0] > 180 || p[1] < -90 || p[1] > 90)
                continue;
            if (list.Count > 0 && Math.Abs(list[^1][0] - p[0]) < 1e-9 && Math.Abs(list[^1][1] - p[1]) < 1e-9)
                continue;
            list.Add([p[0], p[1]]);
        }
        return list.ToArray();
    }

    private static string BuildLineStringWkt(double[][] coords)
    {
        var pts = coords.Select(p => string.Create(CultureInfo.InvariantCulture, $"{p[0]} {p[1]}"));
        return $"LINESTRING({string.Join(", ", pts)})";
    }

    private static (double Latitude, double Longitude) SkewLocationByFeet(
        Guid reportId,
        double latitude,
        double longitude,
        double distanceFeet)
    {
        var distanceMeters = distanceFeet * 0.3048;
        var bytes = reportId.ToByteArray();
        var angle = (BitConverter.ToUInt32(bytes, 0) / (double)uint.MaxValue) * (2.0 * Math.PI);

        const double metersPerDegreeLat = 111_320.0;
        var dLat = (distanceMeters * Math.Cos(angle)) / metersPerDegreeLat;
        var cosLat = Math.Max(0.01, Math.Cos(latitude * Math.PI / 180.0));
        var dLon = (distanceMeters * Math.Sin(angle)) / (metersPerDegreeLat * cosLat);

        var skewedLat = Math.Clamp(latitude + dLat, -90.0, 90.0);
        var skewedLon = longitude + dLon;
        if (skewedLon > 180.0) skewedLon -= 360.0;
        if (skewedLon < -180.0) skewedLon += 360.0;

        return (skewedLat, skewedLon);
    }

    private static double MeasureMiles(double[][] coords)
    {
        double meters = 0;
        for (var i = 1; i < coords.Length; i++)
        {
            const double R = 6_371_000.0;
            var dLat = (coords[i][1] - coords[i - 1][1]) * Math.PI / 180.0;
            var dLon = (coords[i][0] - coords[i - 1][0]) * Math.PI / 180.0;
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(coords[i - 1][1] * Math.PI / 180.0) * Math.Cos(coords[i][1] * Math.PI / 180.0) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            meters += R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
        return meters / 1609.344;
    }
}
