using System.Net.Http.Json;
using DashSystem.Dashboard.Models;

namespace DashSystem.Dashboard.Services;

public sealed class AgentRetentionDrivesClient
{
    private readonly HttpClient _httpClient;

    public AgentRetentionDrivesClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<RetentionDrivesResponse> GetRetentionDrivesAsync(CancellationToken cancellationToken)
    {
        var data = await _httpClient.GetFromJsonAsync<RetentionDrivesResponse>("api/retention/drives", cancellationToken);
        if (data is null)
        {
            throw new HttpRequestException("Resposta vazia da API /api/retention/drives");
        }

        return data;
    }
}
