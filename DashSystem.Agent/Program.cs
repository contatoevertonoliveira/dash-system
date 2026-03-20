using DashSystem.Agent.Background;
using DashSystem.Agent.Middleware;
using DashSystem.Agent.Options;
using DashSystem.Agent.Services;
using DashSystem.Agent.Services.Cameras;
using DashSystem.Agent.Services.Disk;
using DashSystem.Agent.Services.Retention;
using DashSystem.Agent.Storage;
using DashSystem.Agent.Storage.Cameras;
using DashSystem.Agent.Storage.Config;
using DashSystem.Agent.Storage.DiskHistory;
using DashSystem.Agent.Storage.Retention;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<ApiKeyOptions>(builder.Configuration.GetSection(ApiKeyOptions.SectionName));
builder.Services.Configure<MetricsOptions>(builder.Configuration.GetSection(MetricsOptions.SectionName));
builder.Services.Configure<HistoryOptions>(builder.Configuration.GetSection(HistoryOptions.SectionName));
builder.Services.Configure<DiskCftvOptions>(builder.Configuration.GetSection(DiskCftvOptions.SectionName));
builder.Services.Configure<AppConfigOptions>(builder.Configuration.GetSection(AppConfigOptions.SectionName));
builder.Services.Configure<RetentionOptions>(builder.Configuration.GetSection(RetentionOptions.SectionName));

builder.Services.AddSingleton<IMetricsStore, InMemoryMetricsStore>();
builder.Services.AddSingleton<IDiskHistoryStore, JsonLinesDiskHistoryStore>();
builder.Services.AddSingleton<IDiskCftvAnalyzer, DiskCftvAnalyzer>();
builder.Services.AddSingleton<IAppConfigStore, JsonFileAppConfigStore>();
builder.Services.AddSingleton<ICameraSnapshotStore, InMemoryCameraSnapshotStore>();
builder.Services.AddSingleton<CameraSnapshotService>();
builder.Services.AddSingleton<IRetentionHistoryStore, JsonLinesRetentionHistoryStore>();
builder.Services.AddSingleton<RetentionSnapshotService>();
builder.Services.AddSingleton<IMetricsCollector>(sp =>
{
    if (!OperatingSystem.IsWindows())
    {
        throw new PlatformNotSupportedException("O Agent foi projetado para rodar como serviço Windows.");
    }

    return new WindowsMetricsCollector(sp.GetRequiredService<ILogger<WindowsMetricsCollector>>());
});
builder.Services.AddHostedService<MetricsRefreshBackgroundService>();
builder.Services.AddHostedService<CamerasRefreshBackgroundService>();
builder.Services.AddHostedService<RetentionRefreshBackgroundService>();

builder.Services.AddTransient<ApiKeyMiddleware>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ApiKeyMiddleware>();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();

app.Run();
