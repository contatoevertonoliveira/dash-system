using System.Net.Http.Json;
using DashSystem.Dashboard.Models;

namespace DashSystem.Dashboard.Services;

public sealed class AgentMetricsClient
{
    private readonly HttpClient _httpClient;

    public AgentMetricsClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<MachineMetrics> GetMetricsAsync(CancellationToken cancellationToken)
    {
        var metrics = await _httpClient.GetFromJsonAsync<MachineMetrics>("api/metrics", cancellationToken);
        if (metrics is null)
        {
            throw new HttpRequestException("Resposta vazia da API /api/metrics");
        }

        return metrics;
    }
}
