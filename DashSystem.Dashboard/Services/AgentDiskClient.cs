using System.Net.Http.Json;
using DashSystem.Dashboard.Models;

namespace DashSystem.Dashboard.Services;

public sealed class AgentDiskClient
{
    private readonly HttpClient _httpClient;

    public AgentDiskClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DiskStatusResponse> GetDiskAsync(CancellationToken cancellationToken)
    {
        var data = await _httpClient.GetFromJsonAsync<DiskStatusResponse>("api/disk", cancellationToken);
        if (data is null)
        {
            throw new HttpRequestException("Resposta vazia da API /api/disk");
        }

        return data;
    }
}
