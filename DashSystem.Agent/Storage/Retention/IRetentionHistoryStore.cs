namespace DashSystem.Agent.Storage.Retention;

public interface IRetentionHistoryStore
{
    IReadOnlyList<RetentionHistoryPoint> GetAll();
    void Append(RetentionHistoryPoint point);
}
