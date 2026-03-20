using DashSystem.Agent.Services.Cameras;

namespace DashSystem.Agent.Background;

public sealed class CamerasRefreshBackgroundService : BackgroundService
{
    private readonly ILogger<CamerasRefreshBackgroundService> _logger;
    private readonly CameraSnapshotService _service;

    public CamerasRefreshBackgroundService(
        ILogger<CamerasRefreshBackgroundService> logger,
        CameraSnapshotService service)
    {
        _logger = logger;
        _service = service;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RefreshOnceAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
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
            _logger.LogError(ex, "Falha no refresh de câmeras");
        }
    }
}
