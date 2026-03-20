using System.Net.Http.Json;
using DashSystem.Dashboard.Models;

namespace DashSystem.Dashboard.Services;

public sealed class AgentCamerasClient
{
    private readonly HttpClient _httpClient;

    public AgentCamerasClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<CamerasResponse> GetCamerasAsync(CancellationToken cancellationToken)
    {
        var data = await _httpClient.GetFromJsonAsync<CamerasResponse>("api/cameras", cancellationToken);
        if (data is null)
        {
            throw new HttpRequestException("Resposta vazia da API /api/cameras");
        }

        return data;
    }
}
