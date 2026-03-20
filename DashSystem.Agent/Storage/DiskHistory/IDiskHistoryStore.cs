namespace DashSystem.Agent.Storage.DiskHistory;

public interface IDiskHistoryStore
{
    IReadOnlyList<DiskHistoryPoint> GetAll();
    void Append(DiskHistoryPoint point);
}
