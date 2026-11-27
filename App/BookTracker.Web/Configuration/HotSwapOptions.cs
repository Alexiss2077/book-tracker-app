using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace BookTracker.Web.Configuration;

/// <summary>
/// Opciones de configuración Multi-SGBD cargadas desde hotswap_config.json mediante IOptionsMonitor.
/// Compatible con FBD/scripts/hotswap/hotswap_config.json.
/// </summary>
public sealed class HotSwapOptions
{
    public const string PostgresEngine = "postgresql";
    public const string SqlServerEngine = "sqlserver";

    [JsonPropertyName("project")]
    public string Project { get; set; } = "Book Tracker";

    [JsonPropertyName("schema_version")]
    public string SchemaVersion { get; set; } = "2.4.0";

    [JsonPropertyName("tables_count")]
    [ConfigurationKeyName("tables_count")]
    public int TablesCount { get; set; } = 100;

    [JsonPropertyName("active_engine")]
    [ConfigurationKeyName("active_engine")]
    public string ActiveProvider { get; set; } = PostgresEngine;

    [JsonPropertyName("failover_policy")]
    [ConfigurationKeyName("failover_policy")]
    public FailoverPolicyOptions FailoverPolicy { get; set; } = new();

    [JsonPropertyName("engines")]
    public Dictionary<string, EngineMetadataOptions> Engines { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string NormalizedActiveProvider => NormalizeEngineName(ActiveProvider);

    public static string NormalizeEngineName(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
        {
            return string.Empty;
        }

        return provider.Trim().ToLowerInvariant() switch
        {
            "postgres" or "postgresql" or "npgsql" => PostgresEngine,
            "sqlserver" or "mssql" => SqlServerEngine,
            _ => provider.Trim().ToLowerInvariant()
        };
    }
}

public sealed class FailoverPolicyOptions
{
    [JsonPropertyName("auto_fallback")]
    [ConfigurationKeyName("auto_fallback")]
    public bool AutoFallback { get; set; } = false;

    [JsonPropertyName("require_parity_check")]
    [ConfigurationKeyName("require_parity_check")]
    public bool RequireParityCheck { get; set; } = true;

    [JsonPropertyName("soft_delete_only")]
    [ConfigurationKeyName("soft_delete_only")]
    public bool SoftDeleteOnly { get; set; } = true;
}

public sealed class EngineMetadataOptions
{
    [JsonPropertyName("display_name")]
    [ConfigurationKeyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("driver")]
    public string Driver { get; set; } = string.Empty;

    [JsonPropertyName("host")]
    public string Host { get; set; } = string.Empty;

    [JsonPropertyName("port")]
    public int Port { get; set; }

    [JsonPropertyName("database")]
    public string Database { get; set; } = string.Empty;

    [JsonPropertyName("schema")]
    public string Schema { get; set; } = string.Empty;
}
