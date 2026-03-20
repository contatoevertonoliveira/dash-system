using DashSystem.Agent.Options;
using DashSystem.Agent.Services.Retention;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Background;

public sealed class RetentionRefreshBackgroundService : BackgroundService
{
    private readonly ILogger<RetentionRefreshBackgroundService> _logger;
    private readonly RetentionSnapshotService _service;
    private readonly IOptionsMonitor<RetentionOptions> _options;

    public RetentionRefreshBackgroundService(
        ILogger<RetentionRefreshBackgroundService> logger,
        RetentionSnapshotService service,
        IOptionsMonitor<RetentionOptions> options)
    {
        _logger = logger;
        _service = service;
        _options = options;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RefreshOnceAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var interval = _options.CurrentValue.RefreshInterval;
            if (interval < TimeSpan.FromMinutes(5))
            {
                interval = TimeSpan.FromMinutes(5);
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
            await _service.RefreshAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha no refresh de retenção");
        }
    }
}
