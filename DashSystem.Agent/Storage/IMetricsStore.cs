using DashSystem.Agent.Models;

namespace DashSystem.Agent.Storage;

public interface IMetricsStore
{
    MachineMetrics? GetLatest();
    void SetLatest(MachineMetrics metrics);
}
