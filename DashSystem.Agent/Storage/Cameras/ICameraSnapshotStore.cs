using DashSystem.Agent.Models.Cameras;

namespace DashSystem.Agent.Storage.Cameras;

public interface ICameraSnapshotStore
{
    CamerasResponse? GetLatest();
    void SetLatest(CamerasResponse snapshot);
}
