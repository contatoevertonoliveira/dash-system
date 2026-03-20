namespace DashSystem.Agent.Models.Cameras;

public enum CameraStatus
{
    Online = 0,
    Offline = 1,
    Unstable = 2
}

public sealed record CameraItem(
    string Name,
    CameraStatus Status,
    DateTimeOffset? LastCommunicationUtc
);

public sealed record CamerasResponse(
    DateTimeOffset SnapshotAtUtc,
    bool IsStale,
    string Source,
    string? Error,
    IReadOnlyList<CameraItem> Cameras
);
