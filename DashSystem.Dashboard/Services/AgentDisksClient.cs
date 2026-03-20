using System.Net.Http.Json;
using DashSystem.Dashboard.Models;

namespace DashSystem.Dashboard.Services;

public sealed class AgentDisksClient
{
    private readonly HttpClient _httpClient;

    public AgentDisksClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<DiskPanoramaResponse>> GetDisksAsync(CancellationToken cancellationToken)
    {
        var data = await _httpClient.GetFromJsonAsync<IReadOnlyList<DiskPanoramaResponse>>("api/disks", cancellationToken);
        if (data is null)
        {
            throw new HttpRequestException("Resposta vazia da API /api/disks");
        }

        return data;
    }
}
