using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using DashSystem.Agent.Models;

namespace DashSystem.Agent.Services;

[SupportedOSPlatform("windows")]
public sealed class WindowsMetricsCollector : IMetricsCollector
{
    private readonly ILogger<WindowsMetricsCollector> _logger;
    private readonly PerformanceCounter? _cpuTotalCounter;

    public WindowsMetricsCollector(ILogger<WindowsMetricsCollector> logger)
    {
        _logger = logger;

        try
        {
            _cpuTotalCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao inicializar PerformanceCounter de CPU");
        }
    }

    public async Task<MachineMetrics> CollectAsync(CancellationToken cancellationToken)
    {
        var collectedAt = DateTimeOffset.UtcNow;
        var hostname = Environment.MachineName;
        var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);

        var cpuUsagePercent = await GetCpuUsagePercentAsync(cancellationToken);
        var memory = GetMemoryMetrics();
        var disks = GetDiskMetrics();
        var network = GetNetworkMetrics();

        return new MachineMetrics(
            collectedAt,
            hostname,
            uptime,
            new CpuMetrics(cpuUsagePercent),
            memory,
            disks,
            network
        );
    }

    private async Task<double> GetCpuUsagePercentAsync(CancellationToken cancellationToken)
    {
        if (_cpuTotalCounter is null)
        {
            return 0;
        }

        try
        {
            _cpuTotalCounter.NextValue();
            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
            var value = _cpuTotalCounter.NextValue();
            return Math.Clamp(Math.Round(value, 2), 0, 100);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao coletar uso de CPU");
            return 0;
        }
    }

    private static MemoryMetrics GetMemoryMetrics()
    {
        var status = new MEMORYSTATUSEX
        {
            dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>()
        };

        if (!GlobalMemoryStatusEx(ref status))
        {
            return new MemoryMetrics(0, 0, 0, 0);
        }

        var total = status.ullTotalPhys;
        var available = status.ullAvailPhys;
        var used = total > available ? total - available : 0;
        var usedPercent = total == 0 ? 0 : Math.Round((double)used / total * 100, 2);

        return new MemoryMetrics(total, available, used, usedPercent);
    }

    private static IReadOnlyList<DiskMetrics> GetDiskMetrics()
    {
        var drives = DriveInfo
            .GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d =>
            {
                var total = d.TotalSize;
                var free = d.TotalFreeSpace;
                var used = total > free ? total - free : 0;
                var usedPercent = total == 0 ? 0 : Math.Round((double)used / total * 100, 2);

                return new DiskMetrics(
                    d.Name,
                    d.VolumeLabel,
                    d.DriveFormat,
                    total,
                    free,
                    used,
                    usedPercent
                );
            })
            .ToArray();

        return drives;
    }

    private static NetworkMetrics GetNetworkMetrics()
    {
        long sent = 0;
        long received = 0;

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            var stats = nic.GetIPv4Statistics();
            sent += stats.BytesSent;
            received += stats.BytesReceived;
        }

        return new NetworkMetrics(sent, received);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }
}
