using Microsoft.Extensions.Configuration;

namespace GenusPulse.Infrastructure.Persistence;

public sealed record DatabaseProfileOption(
    string Id,
    string ProjectName,
    string TargetEnvironment,
    bool IsConfigured);

public sealed class DatabaseProfileCatalog
{
    private readonly IConfiguration _configuration;
    private readonly bool _isDevelopment;
    private readonly Dictionary<string, DatabaseProfileDefinition> _profiles;

    public DatabaseProfileCatalog(IConfiguration configuration, bool isDevelopment)
    {
        _configuration = configuration;
        _isDevelopment = isDevelopment;
        _profiles = configuration
            .GetSection("DatabaseProfiles:Profiles")
            .GetChildren()
            .Select(ReadProfile)
            .ToDictionary(profile => profile.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<DatabaseProfileOption> GetProfiles() =>
        _profiles.Values
            .Where(IsVisible)
            .OrderBy(profile => profile.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(profile => profile.TargetEnvironment, StringComparer.OrdinalIgnoreCase)
            .Select(profile => new DatabaseProfileOption(
                profile.Id,
                profile.ProjectName,
                profile.TargetEnvironment,
                TryGetConnectionString(profile.Id, "Default", out _)))
            .ToList();

    public string? GetDefaultProfileId()
    {
        if (!_isDevelopment)
            return null;

        var configuredId = _configuration["DatabaseProfiles:DefaultDevelopmentProfileId"];
        return configuredId is not null &&
               TryGetProfile(configuredId, out var profile) &&
               IsVisible(profile) &&
               TryGetConnectionString(profile.Id, "Default", out _)
            ? profile.Id
            : null;
    }

    public bool TryGetProfile(string profileId, out DatabaseProfileDefinition profile)
    {
        if (_profiles.TryGetValue(profileId, out var found) && IsVisible(found))
        {
            profile = found;
            return true;
        }

        profile = null!;
        return false;
    }

    public bool TryGetConnectionString(string profileId, string connectionKind, out string? connectionString)
    {
        connectionString = null;
        if (!TryGetProfile(profileId, out var profile))
            return false;

        if (!profile.ConnectionStringNames.TryGetValue(connectionKind, out var connectionStringName))
            return false;

        connectionString = _configuration.GetConnectionString(connectionStringName);
        return !string.IsNullOrWhiteSpace(connectionString);
    }

    public string GetConnectionString(string profileId, string connectionKind)
    {
        if (TryGetConnectionString(profileId, connectionKind, out var connectionString))
            return connectionString!;

        throw new InvalidOperationException(
            $"The '{connectionKind}' connection is not configured for database profile '{profileId}'.");
    }

    private bool IsVisible(DatabaseProfileDefinition profile) =>
        !profile.IsLocal || _isDevelopment;

    private static DatabaseProfileDefinition ReadProfile(IConfigurationSection section)
    {
        var id = Required(section["Id"], "Id", section.Path);
        var projectName = Required(section["ProjectName"], "ProjectName", section.Path);
        var targetEnvironment = Required(section["TargetEnvironment"], "TargetEnvironment", section.Path);
        var connectionNames = section.GetSection("ConnectionStringNames");
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Default"] = Required(connectionNames["Default"], "ConnectionStringNames:Default", section.Path),
            ["Consumer"] = Required(connectionNames["Consumer"], "ConnectionStringNames:Consumer", section.Path),
            ["MDMS"] = Required(connectionNames["MDMS"], "ConnectionStringNames:MDMS", section.Path)
        };

        return new DatabaseProfileDefinition(
            id,
            projectName,
            targetEnvironment,
            string.Equals(section["IsLocal"], "true", StringComparison.OrdinalIgnoreCase),
            names);
    }

    private static string Required(string? value, string propertyName, string sectionPath) =>
        !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new InvalidOperationException(
                $"Database profile configuration '{sectionPath}:{propertyName}' is required.");
}

public sealed record DatabaseProfileDefinition(
    string Id,
    string ProjectName,
    string TargetEnvironment,
    bool IsLocal,
    IReadOnlyDictionary<string, string> ConnectionStringNames);

public sealed class DatabaseProfileContext
{
    public const string ClaimType = "database_profile";

    public string? ProfileId { get; private set; }

    public void Select(string profileId) => ProfileId = profileId;
}

public sealed class DatabaseConnectionFactory(
    DatabaseProfileCatalog profileCatalog,
    DatabaseProfileContext profileContext)
{
    public Npgsql.NpgsqlConnection Create(string connectionKind)
    {
        var profileId = profileContext.ProfileId
            ?? throw new InvalidOperationException("No database profile is selected for this request.");

        return CreateForProfile(profileId, connectionKind);
    }

    public Npgsql.NpgsqlConnection CreateForProfile(string profileId, string connectionKind) =>
        new(profileCatalog.GetConnectionString(profileId, connectionKind));
}
