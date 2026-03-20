namespace DashSystem.Agent.Options;

public sealed class DiskCftvOptions
{
    public const string SectionName = "DiskCftv";

    public string DriveLetter { get; set; } = "D";
    public double CriticalFreePercent { get; set; } = 6;
    public double WarningFreePercent { get; set; } = 10;
    public int TrendWindowHours { get; set; } = 6;
}
