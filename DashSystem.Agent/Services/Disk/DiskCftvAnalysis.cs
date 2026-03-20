using DashSystem.Agent.Storage.DiskHistory;

namespace DashSystem.Agent.Services.Disk;

public sealed record DiskCftvAnalysis(
    DiskAlertLevel AlertLevel,
    double RecoveryRateGbPerHour,
    DiskTrend Trend,
    TimeSpan Window
);

public interface IDiskCftvAnalyzer
{
    DiskCftvAnalysis Analyze(DiskHistoryPoint current, IReadOnlyList<DiskHistoryPoint> historyWindow);
}
