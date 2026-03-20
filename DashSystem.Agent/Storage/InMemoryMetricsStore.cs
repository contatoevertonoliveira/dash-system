using DashSystem.Agent.Models;

namespace DashSystem.Agent.Storage;

public sealed class InMemoryMetricsStore : IMetricsStore
{
    private readonly object _gate = new();
    private MachineMetrics? _latest;

    public MachineMetrics? GetLatest()
    {
        lock (_gate)
        {
            return _latest;
        }
    }

    public void SetLatest(MachineMetrics metrics)
    {
        lock (_gate)
        {
            _latest = metrics;
        }
    }
}
