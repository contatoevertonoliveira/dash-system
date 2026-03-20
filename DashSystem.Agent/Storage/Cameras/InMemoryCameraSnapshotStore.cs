using DashSystem.Agent.Models.Cameras;

namespace DashSystem.Agent.Storage.Cameras;

public sealed class InMemoryCameraSnapshotStore : ICameraSnapshotStore
{
    private readonly object _gate = new();
    private CamerasResponse? _latest;

    public CamerasResponse? GetLatest()
    {
        lock (_gate)
        {
            return _latest;
        }
    }

    public void SetLatest(CamerasResponse snapshot)
    {
        lock (_gate)
        {
            _latest = snapshot;
        }
    }
}
