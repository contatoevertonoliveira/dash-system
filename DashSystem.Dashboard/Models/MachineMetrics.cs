namespace DashSystem.Dashboard.Models;

public sealed record MachineMetrics(
    DateTimeOffset CollectedAtUtc,
    string Hostname,
    TimeSpan Uptime,
    CpuMetrics Cpu,
    MemoryMetrics Memory,
    IReadOnlyList<DiskMetrics> Disks,
    NetworkMetrics Network
);

public sealed record CpuMetrics(
    double UsagePercent
);

public sealed record MemoryMetrics(
    ulong TotalBytes,
    ulong AvailableBytes,
    ulong UsedBytes,
    double UsedPercent
);

public sealed record DiskMetrics(
    string Name,
    string? VolumeLabel,
    string DriveFormat,
    long TotalBytes,
    long FreeBytes,
    long UsedBytes,
    double UsedPercent
);

public sealed record NetworkMetrics(
    long BytesSent,
    long BytesReceived
);
