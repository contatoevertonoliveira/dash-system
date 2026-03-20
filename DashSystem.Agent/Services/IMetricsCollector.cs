using DashSystem.Agent.Models;

namespace DashSystem.Agent.Services;

public interface IMetricsCollector
{
    Task<MachineMetrics> CollectAsync(CancellationToken cancellationToken);
}
