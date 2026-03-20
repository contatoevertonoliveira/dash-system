using DashSystem.Agent.Models.Config;

namespace DashSystem.Agent.Storage.Config;

public interface IAppConfigStore
{
    AppConfig Get();
    AppConfig Save(AppConfig config);
}
