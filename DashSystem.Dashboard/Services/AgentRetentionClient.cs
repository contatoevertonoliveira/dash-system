using System.Net.Http.Json;
using DashSystem.Dashboard.Models;

namespace DashSystem.Dashboard.Services;

public sealed class AgentRetentionClient
{
    private readonly HttpClient _httpClient;

    public AgentRetentionClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<RetentionSnapshotResponse> GetRetentionAsync(CancellationToken cancellationToken)
    {
        var data = await _httpClient.GetFromJsonAsync<RetentionSnapshotResponse>("api/retention", cancellationToken);
        if (data is null)
        {
            throw new HttpRequestException("Resposta vazia da API /api/retention");
        }

        return data;
    }
}
