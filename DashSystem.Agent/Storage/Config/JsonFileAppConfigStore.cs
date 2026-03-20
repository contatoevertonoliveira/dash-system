using System.Text.Json;
using DashSystem.Agent.Models.Config;
using DashSystem.Agent.Options;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Storage.Config;

public sealed class JsonFileAppConfigStore : IAppConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly object _gate = new();
    private readonly ILogger<JsonFileAppConfigStore> _logger;
    private readonly IOptionsMonitor<AppConfigOptions> _options;
    private AppConfig _current;

    public JsonFileAppConfigStore(ILogger<JsonFileAppConfigStore> logger, IOptionsMonitor<AppConfigOptions> options)
    {
        _logger = logger;
        _options = options;
        _current = Load() ?? AppConfig.Default;
    }

    public AppConfig Get()
    {
        lock (_gate)
        {
            return _current;
        }
    }

    public AppConfig Save(AppConfig config)
    {
        lock (_gate)
        {
            _current = config;
            Persist(_current);
            return _current;
        }
    }

    private AppConfig? Load()
    {
        var path = GetFullPath(_options.CurrentValue.FilePath);
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao carregar config em {Path}", path);
            return null;
        }
    }

    private void Persist(AppConfig config)
    {
        var path = GetFullPath(_options.CurrentValue.FilePath);
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao salvar config em {Path}", path);
        }
    }

    private static string GetFullPath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
        {
            return configuredPath;
        }

        return Path.Combine(AppContext.BaseDirectory, configuredPath);
    }
}
