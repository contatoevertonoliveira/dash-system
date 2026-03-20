using DashSystem.Agent.Options;
using DashSystem.Agent.Services;
using DashSystem.Agent.Storage.DiskHistory;
using DashSystem.Agent.Storage;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Background;

public sealed class MetricsRefreshBackgroundService : BackgroundService
{
    private readonly ILogger<MetricsRefreshBackgroundService> _logger;
    private readonly IMetricsCollector _collector;
    private readonly IMetricsStore _store;
    private readonly IOptionsMonitor<MetricsOptions> _options;
    private readonly IOptionsMonitor<DiskCftvOptions> _diskOptions;
    private readonly IDiskHistoryStore _diskHistory;

    public MetricsRefreshBackgroundService(
        ILogger<MetricsRefreshBackgroundService> logger,
        IMetricsCollector collector,
        IMetricsStore store,
        IOptionsMonitor<MetricsOptions> options,
        IOptionsMonitor<DiskCftvOptions> diskOptions,
        IDiskHistoryStore diskHistory)
    {
        _logger = logger;
        _collector = collector;
        _store = store;
        _options = options;
        _diskOptions = diskOptions;
        _diskHistory = diskHistory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RefreshOnceAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var interval = _options.CurrentValue.RefreshInterval;
            if (interval < TimeSpan.FromMinutes(1))
            {
                interval = TimeSpan.FromMinutes(1);
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await RefreshOnceAsync(stoppingToken);
        }
    }

    private async Task RefreshOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Iniciando coleta de métricas");

            var metrics = await _collector.CollectAsync(cancellationToken);
            _store.SetLatest(metrics);
            AppendDiskHistory(metrics);

            _logger.LogInformation(
                "Métricas atualizadas: Hostname={Hostname} CollectedAtUtc={CollectedAtUtc}",
                metrics.Hostname,
                metrics.CollectedAtUtc
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao atualizar métricas");
        }
    }

    private void AppendDiskHistory(Models.MachineMetrics metrics)
    {
        foreach (var disk in metrics.Disks)
        {
            _diskHistory.Append(new DiskHistoryPoint(metrics.CollectedAtUtc, disk.Name, disk.TotalBytes, disk.FreeBytes));
        }
    }
}
