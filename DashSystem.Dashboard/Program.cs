using DashSystem.Dashboard.Components;
using DashSystem.Dashboard.Options;
using DashSystem.Dashboard.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<AgentApiOptions>(builder.Configuration.GetSection(AgentApiOptions.SectionName));
builder.Services.AddHttpClient<AgentMetricsClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<AgentApiOptions>>().CurrentValue;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient<AgentDiskClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<AgentApiOptions>>().CurrentValue;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient<AgentDisksClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<AgentApiOptions>>().CurrentValue;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient<AgentCamerasClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<AgentApiOptions>>().CurrentValue;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient<AgentConfigClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<AgentApiOptions>>().CurrentValue;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient<AgentRetentionClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<AgentApiOptions>>().CurrentValue;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddHttpClient<AgentRetentionDrivesClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptionsMonitor<AgentApiOptions>>().CurrentValue;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(20);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
