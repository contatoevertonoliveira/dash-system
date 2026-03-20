using System.Net.Http.Json;
using DashSystem.Dashboard.Models;

namespace DashSystem.Dashboard.Services;

public sealed class AgentConfigClient
{
    private readonly HttpClient _httpClient;

    public AgentConfigClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AppConfig> GetConfigAsync(CancellationToken cancellationToken)
    {
        var data = await _httpClient.GetFromJsonAsync<AppConfig>("api/config", cancellationToken);
        if (data is null)
        {
            throw new HttpRequestException("Resposta vazia da API /api/config");
        }

        return data;
    }

    public async Task<AppConfig> SaveConfigAsync(AppConfig config, CancellationToken cancellationToken)
    {
        using var resp = await _httpClient.PutAsJsonAsync("api/config", config, cancellationToken);
        resp.EnsureSuccessStatusCode();

        var saved = await resp.Content.ReadFromJsonAsync<AppConfig>(cancellationToken: cancellationToken);
        if (saved is null)
        {
            throw new HttpRequestException("Resposta vazia ao salvar /api/config");
        }

        return saved;
    }
}
